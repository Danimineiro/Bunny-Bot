using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class ReplaceAutoRemoveType : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE AutoRemovalForumTags Set RemovalType = RemovalType + 1 Where RemovalType <> 0;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE AutoRemovalForumTags Set RemovalType = RemovalType - 1 Where RemovalType <> 0;");
    }
}
