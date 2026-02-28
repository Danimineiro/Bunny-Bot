using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations
{
    /// <inheritdoc />
    public partial class AutoRemovalUpgrade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AutoRemoveType",
                table: "AutoRemovalSettings");

            migrationBuilder.RenameColumn(
                name: "TargetRoleId",
                table: "AutoRemovalSettings",
                newName: "AutoRemovalEnabled");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AutoRemovalEnabled",
                table: "AutoRemovalSettings",
                newName: "TargetRoleId");

            migrationBuilder.AddColumn<int>(
                name: "AutoRemoveType",
                table: "AutoRemovalSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }
    }
}
