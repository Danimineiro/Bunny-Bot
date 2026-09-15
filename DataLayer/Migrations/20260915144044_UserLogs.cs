using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations
{
    /// <inheritdoc />
    public partial class UserLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GuildUserInformations",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                    UserId = table.Column<ulong>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuildUserInformations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuildUserInformations_DiscordGuilds_GuildId",
                        column: x => x.GuildId,
                        principalTable: "DiscordGuilds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GuildUserInformations_DiscordUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "DiscordUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GuildUserRestrictionLogEntry",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    CurrentDisplayName = table.Column<string>(type: "TEXT", nullable: false),
                    Restriction = table.Column<int>(type: "INTEGER", nullable: false),
                    TimeStamp = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                    UserId = table.Column<ulong>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuildUserRestrictionLogEntry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuildUserRestrictionLogEntry_DiscordGuilds_GuildId",
                        column: x => x.GuildId,
                        principalTable: "DiscordGuilds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GuildUserRestrictionLogEntry_DiscordUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "DiscordUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GuildUserInformations_GuildId",
                table: "GuildUserInformations",
                column: "GuildId");

            migrationBuilder.CreateIndex(
                name: "IX_GuildUserInformations_UserId",
                table: "GuildUserInformations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_GuildUserRestrictionLogEntry_GuildId",
                table: "GuildUserRestrictionLogEntry",
                column: "GuildId");

            migrationBuilder.CreateIndex(
                name: "IX_GuildUserRestrictionLogEntry_UserId",
                table: "GuildUserRestrictionLogEntry",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GuildUserInformations");

            migrationBuilder.DropTable(
                name: "GuildUserRestrictionLogEntry");
        }
    }
}
