using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations
{
    /// <inheritdoc />
    public partial class AutoRemovalUpgrade2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AutoRemovalSettings_DiscordGuilds_GuildId",
                table: "AutoRemovalSettings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AutoRemovalSettings",
                table: "AutoRemovalSettings");

            migrationBuilder.DropIndex(
                name: "IX_AutoRemovalSettings_GuildId",
                table: "AutoRemovalSettings");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "AutoRemovalSettings");

            migrationBuilder.AlterColumn<ulong>(
                name: "GuildId",
                table: "AutoRemovalSettings",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(ulong),
                oldType: "INTEGER")
                .Annotation("Sqlite:Autoincrement", true);

            migrationBuilder.AddColumn<ulong>(
                name: "GuildId1",
                table: "AutoRemovalSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0ul);

            migrationBuilder.AddPrimaryKey(
                name: "PK_AutoRemovalSettings",
                table: "AutoRemovalSettings",
                column: "GuildId");

            migrationBuilder.CreateIndex(
                name: "IX_AutoRemovalSettings_GuildId1",
                table: "AutoRemovalSettings",
                column: "GuildId1");

            migrationBuilder.AddForeignKey(
                name: "FK_AutoRemovalSettings_DiscordGuilds_GuildId1",
                table: "AutoRemovalSettings",
                column: "GuildId1",
                principalTable: "DiscordGuilds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AutoRemovalSettings_DiscordGuilds_GuildId1",
                table: "AutoRemovalSettings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AutoRemovalSettings",
                table: "AutoRemovalSettings");

            migrationBuilder.DropIndex(
                name: "IX_AutoRemovalSettings_GuildId1",
                table: "AutoRemovalSettings");

            migrationBuilder.DropColumn(
                name: "GuildId1",
                table: "AutoRemovalSettings");

            migrationBuilder.AlterColumn<ulong>(
                name: "GuildId",
                table: "AutoRemovalSettings",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(ulong),
                oldType: "INTEGER")
                .OldAnnotation("Sqlite:Autoincrement", true);

            migrationBuilder.AddColumn<string>(
                name: "Id",
                table: "AutoRemovalSettings",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AutoRemovalSettings",
                table: "AutoRemovalSettings",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_AutoRemovalSettings_GuildId",
                table: "AutoRemovalSettings",
                column: "GuildId");

            migrationBuilder.AddForeignKey(
                name: "FK_AutoRemovalSettings_DiscordGuilds_GuildId",
                table: "AutoRemovalSettings",
                column: "GuildId",
                principalTable: "DiscordGuilds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
