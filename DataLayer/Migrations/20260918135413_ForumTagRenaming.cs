using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class ForumTagRenaming : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "RemovalType",
            table: "AutoRemovalForumTags",
            newName: "TagRestriction");

        migrationBuilder.RenameTable(
            name: "AutoRemovalForumTags",
            newName: "GuildForumTags");

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameTable(
            name: "GuildForumTags",
            newName: "AutoRemovalForumTags");

        migrationBuilder.RenameColumn(
            name: "TagRestriction",
            table: "AutoRemovalForumTags",
            newName: "RemovalType");
    }
}
