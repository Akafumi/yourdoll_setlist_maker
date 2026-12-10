using Microsoft.EntityFrameworkCore;
using SetlistMaker.Api.Data;
using SetlistMaker.Api.Dtos;
using SetlistMaker.Api.Models;
using SetlistMaker.Api.Services;

namespace SetlistMaker.Api.Endpoints;

public static class SongEndpoints
{
    public static RouteGroupBuilder MapSongEndpoints(this RouteGroupBuilder group)
    {
        var songs = group.MapGroup("/songs");

        songs.MapGet("/", async (string? q, AppDbContext db, CancellationToken ct) =>
        {
            var query = db.Songs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim().ToLower();
                query = query.Where(s =>
                    s.Title.ToLower().Contains(keyword) ||
                    s.AudioRequest.ToLower().Contains(keyword) ||
                    s.LightingRequest.ToLower().Contains(keyword));
            }

            var items = await query
                .OrderBy(s => s.Title)
                .ThenBy(s => s.Id)
                .Select(s => new SongResponse(
                    s.Id,
                    s.Title,
                    s.TimeText,
                    s.AudioRequest,
                    s.LightingRequest,
                    s.CreatedAt,
                    s.UpdatedAt))
                .ToListAsync(ct);

            return Results.Ok(items);
        });

        songs.MapGet("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var song = await db.Songs.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
            return song is null ? Results.NotFound() : Results.Ok(ToResponse(song));
        });

        songs.MapPost("/", async (SongUpsertRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var errors = ValidateSongRequest(req, out var normalizedTime);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var now = DateTimeOffset.UtcNow;
            var song = new Song
            {
                Title = req.Title.Trim(),
                TimeText = normalizedTime,
                AudioRequest = (req.AudioRequest ?? string.Empty).Trim(),
                LightingRequest = (req.LightingRequest ?? string.Empty).Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };

            db.Songs.Add(song);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/songs/{song.Id}", ToResponse(song));
        });

        songs.MapPut("/{id:int}", async (int id, SongUpsertRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var errors = ValidateSongRequest(req, out var normalizedTime);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var song = await db.Songs.FirstOrDefaultAsync(s => s.Id == id, ct);
            if (song is null)
            {
                return Results.NotFound();
            }

            song.Title = req.Title.Trim();
            song.TimeText = normalizedTime;
            song.AudioRequest = (req.AudioRequest ?? string.Empty).Trim();
            song.LightingRequest = (req.LightingRequest ?? string.Empty).Trim();
            song.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(song));
        });

        songs.MapDelete("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var song = await db.Songs.FirstOrDefaultAsync(s => s.Id == id, ct);
            if (song is null)
            {
                return Results.NotFound();
            }

            // 既に保存済みのセトリ明細のスナップショットを保持するため SongId を null にする
            var linkedItems = await db.SetlistItems.Where(i => i.SongId == id).ToListAsync(ct);
            foreach (var item in linkedItems)
            {
                item.SongId = null;
            }

            db.Songs.Remove(song);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        return group;
    }

    private static Dictionary<string, string[]> ValidateSongRequest(SongUpsertRequest req, out string normalizedTime)
    {
        var errors = ValidationHelper.ValidateObject(req);
        if (!SetlistDomainHelper.TryNormalizeTimeText(req.TimeText, out normalizedTime, out var timeError))
        {
            errors[nameof(req.TimeText)] = new[] { timeError };
        }

        return errors;
    }

    private static SongResponse ToResponse(Song song) => new(
        song.Id,
        song.Title,
        song.TimeText,
        song.AudioRequest,
        song.LightingRequest,
        song.CreatedAt,
        song.UpdatedAt);
}
