using Microsoft.EntityFrameworkCore;
using SetlistMaker.Api.Models;

namespace SetlistMaker.Api.Data;

/// <summary>
/// 起動時のマイグレーション適用および初期設定レコードの投入を行います．
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (db.Database.IsRelational())
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        if (!await db.AppSettings.AnyAsync(s => s.Id == AppSetting.SingletonId, cancellationToken))
        {
            db.AppSettings.Add(new AppSetting
            {
                Id = AppSetting.SingletonId,
                DefaultArtistName = "ゆあどーる",
                DefaultMemberCount = "4人",
                DefaultMicCount = "4本",
                DefaultNotes = "ゆあどーるです！\n本日はよろしくお願いいたします！",
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
