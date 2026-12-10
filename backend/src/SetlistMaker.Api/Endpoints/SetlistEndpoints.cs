using Microsoft.EntityFrameworkCore;
using SetlistMaker.Api.Data;
using SetlistMaker.Api.Dtos;
using SetlistMaker.Api.Models;
using SetlistMaker.Api.Services;

namespace SetlistMaker.Api.Endpoints;

public static class SetlistEndpoints
{
    public static RouteGroupBuilder MapSetlistEndpoints(this RouteGroupBuilder group)
    {
        var setlists = group.MapGroup("/setlists");

        setlists.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
        {
            var list = await db.Setlists
                .AsNoTracking()
                .OrderByDescending(s => s.EventDate)
                .ThenByDescending(s => s.UpdatedAt)
                .Select(s => new SetlistSummaryResponse(
                    s.Id,
                    s.EventName,
                    s.Venue,
                    s.EventDate,
                    s.PerformanceDuration,
                    s.ArtistName,
                    s.Items.Count,
                    s.UpdatedAt))
                .ToListAsync(ct);

            return Results.Ok(list);
        });

        setlists.MapGet("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var setlist = await db.Setlists
                .AsNoTracking()
                .Include(s => s.Items.OrderBy(i => i.SortOrder))
                .FirstOrDefaultAsync(s => s.Id == id, ct);

            return setlist is null ? Results.NotFound() : Results.Ok(ToDetailResponse(setlist));
        });

        setlists.MapPost("/", async (SetlistUpsertRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var errors = ValidateSetlistRequest(req, out var normalizedItems);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var validSongIds = await FetchValidSongIdsAsync(db, normalizedItems, ct);
            var now = DateTimeOffset.UtcNow;

            var setlist = new Setlist
            {
                EventName = req.EventName.Trim(),
                Venue = req.Venue.Trim(),
                EventDate = req.EventDate,
                PerformanceDuration = req.PerformanceDuration.Trim(),
                ArtistName = req.ArtistName.Trim(),
                MemberCount = req.MemberCount.Trim(),
                MicCount = req.MicCount.Trim(),
                Notes = (req.Notes ?? string.Empty).Trim(),
                CreatedAt = now,
                UpdatedAt = now,
                Items = SetlistDomainHelper.BuildSetlistItems(normalizedItems, validSongIds)
            };

            db.Setlists.Add(setlist);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/setlists/{setlist.Id}", ToDetailResponse(setlist));
        });

        setlists.MapPut("/{id:int}", async (int id, SetlistUpsertRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var errors = ValidateSetlistRequest(req, out var normalizedItems);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var setlist = await db.Setlists
                .FirstOrDefaultAsync(s => s.Id == id, ct);

            if (setlist is null)
            {
                return Results.NotFound();
            }

            var validSongIds = await FetchValidSongIdsAsync(db, normalizedItems, ct);
            var existingItems = await db.SetlistItems
                .Where(i => i.SetlistId == id)
                .ToListAsync(ct);

            db.SetlistItems.RemoveRange(existingItems);

            setlist.EventName = req.EventName.Trim();
            setlist.Venue = req.Venue.Trim();
            setlist.EventDate = req.EventDate;
            setlist.PerformanceDuration = req.PerformanceDuration.Trim();
            setlist.ArtistName = req.ArtistName.Trim();
            setlist.MemberCount = req.MemberCount.Trim();
            setlist.MicCount = req.MicCount.Trim();
            setlist.Notes = (req.Notes ?? string.Empty).Trim();
            setlist.UpdatedAt = DateTimeOffset.UtcNow;

            var rebuiltItems = SetlistDomainHelper.BuildSetlistItems(normalizedItems, validSongIds);
            foreach (var item in rebuiltItems)
            {
                item.SetlistId = id;
            }
            await db.SetlistItems.AddRangeAsync(rebuiltItems, ct);

            await db.SaveChangesAsync(ct);
            setlist.Items = rebuiltItems;
            return Results.Ok(ToDetailResponse(setlist));
        });

        setlists.MapDelete("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var setlist = await db.Setlists.FirstOrDefaultAsync(s => s.Id == id, ct);
            if (setlist is null)
            {
                return Results.NotFound();
            }

            db.Setlists.Remove(setlist);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        setlists.MapPost("/{id:int}/duplicate", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var source = await db.Setlists
                .AsNoTracking()
                .Include(s => s.Items.OrderBy(i => i.SortOrder))
                .FirstOrDefaultAsync(s => s.Id == id, ct);

            if (source is null)
            {
                return Results.NotFound();
            }

            var now = DateTimeOffset.UtcNow;
            var copy = new Setlist
            {
                EventName = $"{source.EventName} (複製)",
                Venue = source.Venue,
                EventDate = source.EventDate,
                PerformanceDuration = source.PerformanceDuration,
                ArtistName = source.ArtistName,
                MemberCount = source.MemberCount,
                MicCount = source.MicCount,
                Notes = source.Notes,
                CreatedAt = now,
                UpdatedAt = now,
                Items = source.Items.Select(i => new SetlistItem
                {
                    SortOrder = i.SortOrder,
                    SongId = i.SongId,
                    Title = i.Title,
                    TimeText = i.TimeText,
                    Track = i.Track,
                    TriggerType = i.TriggerType,
                    AudioRequest = i.AudioRequest,
                    LightingRequest = i.LightingRequest
                }).ToList()
            };

            db.Setlists.Add(copy);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/setlists/{copy.Id}", ToDetailResponse(copy));
        });

        return group;
    }

    private static Dictionary<string, string[]> ValidateSetlistRequest(
        SetlistUpsertRequest req,
        out List<SetlistItemRequest> normalizedItems)
    {
        var errors = ValidationHelper.ValidateObject(req);
        normalizedItems = new List<SetlistItemRequest>();

        if (req.Items is null || req.Items.Count == 0)
        {
            errors[nameof(req.Items)] = new[] { "セトリには1曲以上追加してください．" };
            return errors;
        }

        for (var i = 0; i < req.Items.Count; i++)
        {
            var item = req.Items[i];
            var itemErrors = ValidationHelper.ValidateObject(item);
            foreach (var kv in itemErrors)
            {
                errors[$"items[{i}].{kv.Key}"] = kv.Value;
            }

            if (!SetlistDomainHelper.TryNormalizeTimeText(item.TimeText, out var normalizedTime, out var timeError))
            {
                errors[$"items[{i}].timeText"] = new[] { timeError };
            }
            else
            {
                normalizedItems.Add(item with { TimeText = normalizedTime });
            }
        }

        return errors;
    }

    private static async Task<HashSet<int>> FetchValidSongIdsAsync(
        AppDbContext db,
        IEnumerable<SetlistItemRequest> items,
        CancellationToken ct)
    {
        var requestedIds = items
            .Where(i => i.SongId.HasValue)
            .Select(i => i.SongId!.Value)
            .Distinct()
            .ToList();

        if (requestedIds.Count == 0)
        {
            return new HashSet<int>();
        }

        var foundIds = await db.Songs
            .AsNoTracking()
            .Where(s => requestedIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync(ct);

        return foundIds.ToHashSet();
    }

    private static SetlistDetailResponse ToDetailResponse(Setlist setlist) => new(
        setlist.Id,
        setlist.EventName,
        setlist.Venue,
        setlist.EventDate,
        setlist.PerformanceDuration,
        setlist.ArtistName,
        setlist.MemberCount,
        setlist.MicCount,
        setlist.Notes,
        setlist.CreatedAt,
        setlist.UpdatedAt,
        setlist.Items
            .OrderBy(i => i.SortOrder)
            .Select(i => new SetlistItemResponse(
                i.Id,
                i.SortOrder,
                i.SongId,
                i.Title,
                i.TimeText,
                i.Track,
                i.TriggerType,
                i.AudioRequest,
                i.LightingRequest))
            .ToList());
}
