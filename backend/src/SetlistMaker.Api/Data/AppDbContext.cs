using Microsoft.EntityFrameworkCore;
using SetlistMaker.Api.Models;

namespace SetlistMaker.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Song> Songs => Set<Song>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<Setlist> Setlists => Set<Setlist>();
    public DbSet<SetlistItem> SetlistItems => Set<SetlistItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Song>(entity =>
        {
            entity.ToTable("songs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(e => e.TimeText).HasColumnName("time_text").HasMaxLength(20).IsRequired();
            entity.Property(e => e.AudioRequest).HasColumnName("audio_request").HasColumnType("text").HasDefaultValue("").IsRequired();
            entity.Property(e => e.LightingRequest).HasColumnName("lighting_request").HasColumnType("text").HasDefaultValue("").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").IsRequired();
            entity.HasIndex(e => e.Title).HasDatabaseName("ix_songs_title");
        });

        modelBuilder.Entity<AppSetting>(entity =>
        {
            entity.ToTable("app_settings");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(e => e.DefaultArtistName).HasColumnName("default_artist_name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.DefaultMemberCount).HasColumnName("default_member_count").HasMaxLength(50).IsRequired();
            entity.Property(e => e.DefaultMicCount).HasColumnName("default_mic_count").HasMaxLength(50).IsRequired();
            entity.Property(e => e.DefaultNotes).HasColumnName("default_notes").HasColumnType("text").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").IsRequired();
        });

        modelBuilder.Entity<Setlist>(entity =>
        {
            entity.ToTable("setlists");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(e => e.EventName).HasColumnName("event_name").HasMaxLength(300).IsRequired();
            entity.Property(e => e.Venue).HasColumnName("venue").HasMaxLength(200).IsRequired();
            entity.Property(e => e.EventDate).HasColumnName("event_date").IsRequired();
            entity.Property(e => e.PerformanceDuration).HasColumnName("performance_duration").HasMaxLength(50).IsRequired();
            entity.Property(e => e.ArtistName).HasColumnName("artist_name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.MemberCount).HasColumnName("member_count").HasMaxLength(50).IsRequired();
            entity.Property(e => e.MicCount).HasColumnName("mic_count").HasMaxLength(50).IsRequired();
            entity.Property(e => e.Notes).HasColumnName("notes").HasColumnType("text").HasDefaultValue("").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").IsRequired();
            entity.HasIndex(e => e.EventDate).HasDatabaseName("ix_setlists_event_date");
        });

        modelBuilder.Entity<SetlistItem>(entity =>
        {
            entity.ToTable("setlist_items");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(e => e.SetlistId).HasColumnName("setlist_id").IsRequired();
            entity.Property(e => e.SortOrder).HasColumnName("sort_order").IsRequired();
            entity.Property(e => e.SongId).HasColumnName("song_id").IsRequired(false);
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(e => e.TimeText).HasColumnName("time_text").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Track).HasColumnName("track").HasMaxLength(50).HasDefaultValue("1").IsRequired();
            entity.Property(e => e.TriggerType).HasColumnName("trigger_type").HasMaxLength(50).IsRequired();
            entity.Property(e => e.AudioRequest).HasColumnName("audio_request").HasColumnType("text").HasDefaultValue("").IsRequired();
            entity.Property(e => e.LightingRequest).HasColumnName("lighting_request").HasColumnType("text").HasDefaultValue("").IsRequired();

            entity.HasIndex(e => new { e.SetlistId, e.SortOrder }).HasDatabaseName("ix_setlist_items_setlist_sort");

            entity.HasOne(e => e.Setlist)
                .WithMany(s => s.Items)
                .HasForeignKey(e => e.SetlistId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Song)
                .WithMany(s => s.SetlistItems)
                .HasForeignKey(e => e.SongId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
