using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class Initial_Create : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DiscordGuilds",
            columns: table => new
            {
                Id = table.Column<ulong>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DiscordGuilds", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "DiscordUsers",
            columns: table => new
            {
                Id = table.Column<ulong>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                LastSeen = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DiscordUsers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "GuildBirthdayFormatOptions",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                FormatString = table.Column<string>(type: "TEXT", nullable: false),
                FormatOptionType = table.Column<int>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildBirthdayFormatOptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_GuildBirthdayFormatOptions_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildBirthdaySettings",
            columns: table => new
            {
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                BirthdayChannelId = table.Column<ulong>(type: "INTEGER", nullable: false),
                BirthdayTempRoleId = table.Column<ulong>(type: "INTEGER", nullable: true),
                EnablePosting = table.Column<bool>(type: "INTEGER", nullable: false),
                DailyPostingTime = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                LastDayPosted = table.Column<DateOnly>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildBirthdaySettings", x => x.GuildId);
                table.ForeignKey(
                    name: "FK_GuildBirthdaySettings_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildBirthdaySidebarColorOptions",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Color = table.Column<string>(type: "TEXT", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildBirthdaySidebarColorOptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_GuildBirthdaySidebarColorOptions_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildReactionRoleMessages",
            columns: table => new
            {
                ChannelId = table.Column<ulong>(type: "INTEGER", nullable: false),
                MessageId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildReactionRoleMessages", x => new { x.ChannelId, x.MessageId, x.GuildId });
                table.ForeignKey(
                    name: "FK_GuildReactionRoleMessages_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildSettings",
            columns: table => new
            {
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                ServerTimeOffset = table.Column<TimeSpan>(type: "TEXT", nullable: false),
                LoggingEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                LoggingChannelId = table.Column<ulong>(type: "INTEGER", nullable: true),
                AccumulatedLogMessages = table.Column<string>(type: "TEXT", nullable: false),
                LoggingIntervalHours = table.Column<int>(type: "INTEGER", nullable: false),
                LastLoggingTime = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildSettings", x => x.GuildId);
                table.ForeignKey(
                    name: "FK_GuildSettings_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildEmojis",
            columns: table => new
            {
                EmoteId = table.Column<ulong>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                EmoteType = table.Column<int>(type: "INTEGER", nullable: false),
                EmoteString = table.Column<string>(type: "TEXT", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                UploaderId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildEmojis", x => x.EmoteId);
                table.ForeignKey(
                    name: "FK_GuildEmojis_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GuildEmojis_DiscordUsers_UploaderId",
                    column: x => x.UploaderId,
                    principalTable: "DiscordUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildImages",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                AuthorUrl = table.Column<string>(type: "TEXT", nullable: false),
                Author = table.Column<string>(type: "TEXT", nullable: false),
                ImageUrl = table.Column<string>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                UploaderId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildImages", x => x.Id);
                table.ForeignKey(
                    name: "FK_GuildImages_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GuildImages_DiscordUsers_UploaderId",
                    column: x => x.UploaderId,
                    principalTable: "DiscordUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildServicePresences",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                DiscordUserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                ServicePresence = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildServicePresences", x => x.Id);
                table.ForeignKey(
                    name: "FK_GuildServicePresences_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GuildServicePresences_DiscordUsers_DiscordUserId",
                    column: x => x.DiscordUserId,
                    principalTable: "DiscordUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildUserBirthdays",
            columns: table => new
            {
                UserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                Day = table.Column<int>(type: "INTEGER", nullable: false),
                Month = table.Column<int>(type: "INTEGER", nullable: false),
                WasMissingLastPostAttempt = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildUserBirthdays", x => new { x.UserId, x.GuildId });
                table.ForeignKey(
                    name: "FK_GuildUserBirthdays_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_GuildUserBirthdays_DiscordUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "DiscordUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "GuildReactionRoleMessageEmote",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                EmoteString = table.Column<string>(type: "TEXT", nullable: false),
                RoleId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildReactionRoleMessageChannelId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildReactionRoleMessageMessageId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildReactionRoleMessageGuildId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GuildReactionRoleMessageEmote", x => x.Id);
                table.ForeignKey(
                    name: "FK_GuildReactionRoleMessageEmote_GuildReactionRoleMessages_GuildReactionRoleMessageChannelId_GuildReactionRoleMessageMessageId_GuildReactionRoleMessageGuildId",
                    columns: x => new { x.GuildReactionRoleMessageChannelId, x.GuildReactionRoleMessageMessageId, x.GuildReactionRoleMessageGuildId },
                    principalTable: "GuildReactionRoleMessages",
                    principalColumns: new[] { "ChannelId", "MessageId", "GuildId" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_GuildBirthdayFormatOptions_GuildId",
            table: "GuildBirthdayFormatOptions",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildBirthdaySidebarColorOptions_GuildId",
            table: "GuildBirthdaySidebarColorOptions",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildEmojis_GuildId",
            table: "GuildEmojis",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildEmojis_UploaderId",
            table: "GuildEmojis",
            column: "UploaderId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildImages_GuildId",
            table: "GuildImages",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildImages_UploaderId",
            table: "GuildImages",
            column: "UploaderId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildReactionRoleMessageEmote_GuildReactionRoleMessageChannelId_GuildReactionRoleMessageMessageId_GuildReactionRoleMessageGuildId",
            table: "GuildReactionRoleMessageEmote",
            columns: new[] { "GuildReactionRoleMessageChannelId", "GuildReactionRoleMessageMessageId", "GuildReactionRoleMessageGuildId" });

        migrationBuilder.CreateIndex(
            name: "IX_GuildReactionRoleMessages_GuildId",
            table: "GuildReactionRoleMessages",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildServicePresences_DiscordUserId",
            table: "GuildServicePresences",
            column: "DiscordUserId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildServicePresences_GuildId",
            table: "GuildServicePresences",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildUserBirthdays_GuildId",
            table: "GuildUserBirthdays",
            column: "GuildId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "GuildBirthdayFormatOptions");

        migrationBuilder.DropTable(
            name: "GuildBirthdaySettings");

        migrationBuilder.DropTable(
            name: "GuildBirthdaySidebarColorOptions");

        migrationBuilder.DropTable(
            name: "GuildEmojis");

        migrationBuilder.DropTable(
            name: "GuildImages");

        migrationBuilder.DropTable(
            name: "GuildReactionRoleMessageEmote");

        migrationBuilder.DropTable(
            name: "GuildServicePresences");

        migrationBuilder.DropTable(
            name: "GuildSettings");

        migrationBuilder.DropTable(
            name: "GuildUserBirthdays");

        migrationBuilder.DropTable(
            name: "GuildReactionRoleMessages");

        migrationBuilder.DropTable(
            name: "DiscordUsers");

        migrationBuilder.DropTable(
            name: "DiscordGuilds");
    }
}
