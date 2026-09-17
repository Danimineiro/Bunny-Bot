using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class UserLogs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "GuildChannels",
            columns: table => new
            {
                Id = table.Column<ulong>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ChannelType = table.Column<int>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildChannels", x => x.Id);
                table.ForeignKey(
                    name: "FK_GuildChannels_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildMessages",
            columns: table => new
            {
                Id = table.Column<ulong>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ChannelId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_GuildMessages_GuildChannels_ChannelId",
                    column: x => x.ChannelId,
                    principalTable: "GuildChannels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildUserInformations",
            columns: table => new
            {
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                UserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                UserLogChannelId = table.Column<ulong>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildUserInformations", x => new { x.GuildId, x.UserId });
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
                table.ForeignKey(
                    name: "FK_GuildUserInformations_GuildChannels_UserLogChannelId",
                    column: x => x.UserLogChannelId,
                    principalTable: "GuildChannels",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "GuildUserRestrictionLogEntries",
            columns: table => new
            {
                MessageId = table.Column<ulong>(type: "INTEGER", nullable: false),
                CurrentDisplayName = table.Column<string>(type: "TEXT", nullable: false),
                Restriction = table.Column<int>(type: "INTEGER", nullable: false),
                TimeStamp = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                UserId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildUserRestrictionLogEntries", x => x.MessageId);
                table.ForeignKey(
                    name: "FK_GuildUserRestrictionLogEntries_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GuildUserRestrictionLogEntries_DiscordUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "DiscordUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GuildUserRestrictionLogEntries_GuildMessages_MessageId",
                    column: x => x.MessageId,
                    principalTable: "GuildMessages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_GuildChannels_GuildId",
            table: "GuildChannels",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildMessages_ChannelId",
            table: "GuildMessages",
            column: "ChannelId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildUserInformations_UserId",
            table: "GuildUserInformations",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildUserInformations_UserLogChannelId",
            table: "GuildUserInformations",
            column: "UserLogChannelId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildUserRestrictionLogEntries_GuildId",
            table: "GuildUserRestrictionLogEntries",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildUserRestrictionLogEntries_UserId",
            table: "GuildUserRestrictionLogEntries",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GuildUserInformations");

        migrationBuilder.DropTable(
            name: "GuildUserRestrictionLogEntries");

        migrationBuilder.DropTable(
            name: "GuildMessages");

        migrationBuilder.DropTable(
            name: "GuildChannels");
    }
}
