using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class GuildChannels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<ulong>(
            name: "UserLogChannelId",
            table: "GuildUserInformations",
            type: "INTEGER",
            nullable: true);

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

        migrationBuilder.CreateIndex(
            name: "IX_GuildUserInformations_UserLogChannelId",
            table: "GuildUserInformations",
            column: "UserLogChannelId");

        migrationBuilder.CreateIndex(
            name: "IX_GuildChannels_GuildId",
            table: "GuildChannels",
            column: "GuildId");

        migrationBuilder.AddForeignKey(
            name: "FK_GuildUserInformations_GuildChannels_UserLogChannelId",
            table: "GuildUserInformations",
            column: "UserLogChannelId",
            principalTable: "GuildChannels",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_GuildUserInformations_GuildChannels_UserLogChannelId",
            table: "GuildUserInformations");

        migrationBuilder.DropTable(
            name: "GuildChannels");

        migrationBuilder.DropIndex(
            name: "IX_GuildUserInformations_UserLogChannelId",
            table: "GuildUserInformations");

        migrationBuilder.DropColumn(
            name: "UserLogChannelId",
            table: "GuildUserInformations");
    }
}
