using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class BirthdayRoleId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<ulong>(
            name: "BirthdayTempRoleId",
            table: "GuildBirthdaySettings",
            type: "INTEGER",
            nullable: true,
            defaultValue: null);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BirthdayTempRoleId",
            table: "GuildBirthdaySettings");
    }
}
