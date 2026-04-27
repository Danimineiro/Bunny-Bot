using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations
{
    /// <inheritdoc />
    public partial class AutoRemovalSettingsLoggingType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<ulong>(
                name: "AutoRemoveLoggingChannel",
                table: "AutoRemovalSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0ul);

            migrationBuilder.AddColumn<int>(
                name: "LoggingType",
                table: "AutoRemovalSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AutoRemovalForumTags",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                    ForumTagId = table.Column<ulong>(type: "INTEGER", nullable: false),
                    RemovalType = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutoRemovalForumTags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutoRemovalForumTags_DiscordGuilds_GuildId",
                        column: x => x.GuildId,
                        principalTable: "DiscordGuilds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AutoRemovalForumTags_GuildId",
                table: "AutoRemovalForumTags",
                column: "GuildId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AutoRemovalForumTags");

            migrationBuilder.DropColumn(
                name: "AutoRemoveLoggingChannel",
                table: "AutoRemovalSettings");

            migrationBuilder.DropColumn(
                name: "LoggingType",
                table: "AutoRemovalSettings");
        }
    }
}
