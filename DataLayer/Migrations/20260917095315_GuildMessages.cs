using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations
{
    /// <inheritdoc />
    public partial class GuildMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<ulong>(
                name: "MessageId",
                table: "GuildUserRestrictionLogEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0ul);

            migrationBuilder.CreateTable(
                name: "GuildMessage",
                columns: table => new
                {
                    Id = table.Column<ulong>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ChannelId = table.Column<ulong>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuildMessage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuildMessage_GuildChannels_ChannelId",
                        column: x => x.ChannelId,
                        principalTable: "GuildChannels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GuildUserRestrictionLogEntries_MessageId",
                table: "GuildUserRestrictionLogEntries",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_GuildMessage_ChannelId",
                table: "GuildMessage",
                column: "ChannelId");

            migrationBuilder.AddForeignKey(
                name: "FK_GuildUserRestrictionLogEntries_GuildMessage_MessageId",
                table: "GuildUserRestrictionLogEntries",
                column: "MessageId",
                principalTable: "GuildMessage",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GuildUserRestrictionLogEntries_GuildMessage_MessageId",
                table: "GuildUserRestrictionLogEntries");

            migrationBuilder.DropTable(
                name: "GuildMessage");

            migrationBuilder.DropIndex(
                name: "IX_GuildUserRestrictionLogEntries_MessageId",
                table: "GuildUserRestrictionLogEntries");

            migrationBuilder.DropColumn(
                name: "MessageId",
                table: "GuildUserRestrictionLogEntries");
        }
    }
}
