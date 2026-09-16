using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations
{
    /// <inheritdoc />
    public partial class RenameTable_GuildUserRestrictionLogEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GuildUserRestrictionLogEntry_DiscordGuilds_GuildId",
                table: "GuildUserRestrictionLogEntry");

            migrationBuilder.DropForeignKey(
                name: "FK_GuildUserRestrictionLogEntry_DiscordUsers_UserId",
                table: "GuildUserRestrictionLogEntry");

            migrationBuilder.DropPrimaryKey(
                name: "PK_GuildUserRestrictionLogEntry",
                table: "GuildUserRestrictionLogEntry");

            migrationBuilder.RenameTable(
                name: "GuildUserRestrictionLogEntry",
                newName: "GuildUserRestrictionLogEntries");

            migrationBuilder.RenameIndex(
                name: "IX_GuildUserRestrictionLogEntry_UserId",
                table: "GuildUserRestrictionLogEntries",
                newName: "IX_GuildUserRestrictionLogEntries_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_GuildUserRestrictionLogEntry_GuildId",
                table: "GuildUserRestrictionLogEntries",
                newName: "IX_GuildUserRestrictionLogEntries_GuildId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_GuildUserRestrictionLogEntries",
                table: "GuildUserRestrictionLogEntries",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_GuildUserRestrictionLogEntries_DiscordGuilds_GuildId",
                table: "GuildUserRestrictionLogEntries",
                column: "GuildId",
                principalTable: "DiscordGuilds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GuildUserRestrictionLogEntries_DiscordUsers_UserId",
                table: "GuildUserRestrictionLogEntries",
                column: "UserId",
                principalTable: "DiscordUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GuildUserRestrictionLogEntries_DiscordGuilds_GuildId",
                table: "GuildUserRestrictionLogEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_GuildUserRestrictionLogEntries_DiscordUsers_UserId",
                table: "GuildUserRestrictionLogEntries");

            migrationBuilder.DropPrimaryKey(
                name: "PK_GuildUserRestrictionLogEntries",
                table: "GuildUserRestrictionLogEntries");

            migrationBuilder.RenameTable(
                name: "GuildUserRestrictionLogEntries",
                newName: "GuildUserRestrictionLogEntry");

            migrationBuilder.RenameIndex(
                name: "IX_GuildUserRestrictionLogEntries_UserId",
                table: "GuildUserRestrictionLogEntry",
                newName: "IX_GuildUserRestrictionLogEntry_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_GuildUserRestrictionLogEntries_GuildId",
                table: "GuildUserRestrictionLogEntry",
                newName: "IX_GuildUserRestrictionLogEntry_GuildId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_GuildUserRestrictionLogEntry",
                table: "GuildUserRestrictionLogEntry",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_GuildUserRestrictionLogEntry_DiscordGuilds_GuildId",
                table: "GuildUserRestrictionLogEntry",
                column: "GuildId",
                principalTable: "DiscordGuilds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GuildUserRestrictionLogEntry_DiscordUsers_UserId",
                table: "GuildUserRestrictionLogEntry",
                column: "UserId",
                principalTable: "DiscordUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
