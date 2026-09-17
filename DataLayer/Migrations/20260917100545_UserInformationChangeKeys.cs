using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class UserInformationChangeKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_GuildUserInformations",
            table: "GuildUserInformations");

        migrationBuilder.DropIndex(
            name: "IX_GuildUserInformations_GuildId",
            table: "GuildUserInformations");

        migrationBuilder.DropColumn(
            name: "Id",
            table: "GuildUserInformations");

        migrationBuilder.AddPrimaryKey(
            name: "PK_GuildUserInformations",
            table: "GuildUserInformations",
            columns: new[] { "GuildId", "UserId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_GuildUserInformations",
            table: "GuildUserInformations");

        migrationBuilder.AddColumn<string>(
            name: "Id",
            table: "GuildUserInformations",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddPrimaryKey(
            name: "PK_GuildUserInformations",
            table: "GuildUserInformations",
            column: "Id");

        migrationBuilder.CreateIndex(
            name: "IX_GuildUserInformations_GuildId",
            table: "GuildUserInformations",
            column: "GuildId");
    }
}
