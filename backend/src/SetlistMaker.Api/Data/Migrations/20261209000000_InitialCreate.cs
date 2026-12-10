using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SetlistMaker.Api.Data.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "app_settings",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                default_artist_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                default_member_count = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                default_mic_count = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                default_notes = table.Column<string>(type: "text", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_app_settings", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "setlists",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                event_name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                venue = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                event_date = table.Column<DateOnly>(type: "date", nullable: false),
                performance_duration = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                artist_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                member_count = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                mic_count = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                notes = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_setlists", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "songs",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                time_text = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                audio_request = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                lighting_request = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_songs", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "setlist_items",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                setlist_id = table.Column<int>(type: "integer", nullable: false),
                sort_order = table.Column<int>(type: "integer", nullable: false),
                song_id = table.Column<int>(type: "integer", nullable: true),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                time_text = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                track = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "1"),
                trigger_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                audio_request = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                lighting_request = table.Column<string>(type: "text", nullable: false, defaultValue: "")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_setlist_items", x => x.id);
                table.ForeignKey(
                    name: "FK_setlist_items_setlists_setlist_id",
                    column: x => x.setlist_id,
                    principalTable: "setlists",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_setlist_items_songs_song_id",
                    column: x => x.song_id,
                    principalTable: "songs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "ix_setlist_items_setlist_sort",
            table: "setlist_items",
            columns: new[] { "setlist_id", "sort_order" });

        migrationBuilder.CreateIndex(
            name: "ix_setlists_event_date",
            table: "setlists",
            column: "event_date");

        migrationBuilder.CreateIndex(
            name: "ix_songs_title",
            table: "songs",
            column: "title");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "app_settings");

        migrationBuilder.DropTable(
            name: "setlist_items");

        migrationBuilder.DropTable(
            name: "setlists");

        migrationBuilder.DropTable(
            name: "songs");
    }
}
