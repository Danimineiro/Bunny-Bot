using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class AuditLogProcessing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DiscordAuditLogs",
            columns: table => new
            {
                Id = table.Column<ulong>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                Action = table.Column<int>(type: "INTEGER", nullable: false),
                UserId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DiscordAuditLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_DiscordAuditLogs_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_DiscordAuditLogs_DiscordUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "DiscordUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MessageDeletedAuditLogDatas",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                MessageCount = table.Column<int>(type: "INTEGER", nullable: false),
                ChannelId = table.Column<ulong>(type: "INTEGER", nullable: false),
                LoggingProcessedForMessageCount = table.Column<int>(type: "INTEGER", nullable: false),
                TargetId = table.Column<ulong>(type: "INTEGER", nullable: false),
                AuditLogId = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MessageDeletedAuditLogDatas", x => x.Id);
                table.ForeignKey(
                    name: "FK_MessageDeletedAuditLogDatas_DiscordAuditLogs_AuditLogId",
                    column: x => x.AuditLogId,
                    principalTable: "DiscordAuditLogs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_MessageDeletedAuditLogDatas_DiscordUsers_TargetId",
                    column: x => x.TargetId,
                    principalTable: "DiscordUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DiscordAuditLogs_GuildId",
            table: "DiscordAuditLogs",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_DiscordAuditLogs_UserId",
            table: "DiscordAuditLogs",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_MessageDeletedAuditLogDatas_AuditLogId",
            table: "MessageDeletedAuditLogDatas",
            column: "AuditLogId");

        migrationBuilder.CreateIndex(
            name: "IX_MessageDeletedAuditLogDatas_TargetId",
            table: "MessageDeletedAuditLogDatas",
            column: "TargetId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MessageDeletedAuditLogDatas");

        migrationBuilder.DropTable(
            name: "DiscordAuditLogs");
    }
}
