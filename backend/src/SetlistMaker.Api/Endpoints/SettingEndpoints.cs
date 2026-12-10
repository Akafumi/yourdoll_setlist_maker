using Microsoft.EntityFrameworkCore;
using SetlistMaker.Api.Data;
using SetlistMaker.Api.Dtos;
using SetlistMaker.Api.Models;
using SetlistMaker.Api.Services;

namespace SetlistMaker.Api.Endpoints;

public static class SettingEndpoints
{
    public static RouteGroupBuilder MapSettingEndpoints(this RouteGroupBuilder group)
    {
        var settings = group.MapGroup("/settings");

        settings.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
        {
            var setting = await GetOrCreateSettingAsync(db, ct);
            return Results.Ok(ToResponse(setting));
        });

        settings.MapPut("/", async (AppSettingUpdateRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var errors = ValidationHelper.ValidateObject(req);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var setting = await GetOrCreateSettingAsync(db, ct);
            setting.DefaultArtistName = req.DefaultArtistName.Trim();
            setting.DefaultMemberCount = req.DefaultMemberCount.Trim();
            setting.DefaultMicCount = req.DefaultMicCount.Trim();
            setting.DefaultNotes = (req.DefaultNotes ?? string.Empty).Trim();
            setting.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(ct);
            return Results.Ok(ToResponse(setting));
        });

        return group;
    }

    private static async Task<AppSetting> GetOrCreateSettingAsync(AppDbContext db, CancellationToken ct)
    {
        var setting = await db.AppSettings.FirstOrDefaultAsync(s => s.Id == AppSetting.SingletonId, ct);
        if (setting is not null)
        {
            return setting;
        }

        setting = new AppSetting
        {
            Id = AppSetting.SingletonId,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.AppSettings.Add(setting);
        await db.SaveChangesAsync(ct);
        return setting;
    }

    private static AppSettingResponse ToResponse(AppSetting setting) => new(
        setting.DefaultArtistName,
        setting.DefaultMemberCount,
        setting.DefaultMicCount,
        setting.DefaultNotes,
        setting.UpdatedAt);
}
