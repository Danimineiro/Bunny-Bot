using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataLayer.Migrations;

/// <inheritdoc />
public partial class NewRoleDependencyTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RoleDependencies",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                Snowflake = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                DependencyType = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RoleDependencies", x => x.Id);
                table.ForeignKey(
                    name: "FK_RoleDependencies_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RoleWithDependencies",
            columns: table => new
            {
                Id = table.Column<string>(type: "TEXT", nullable: false),
                RoleId = table.Column<ulong>(type: "INTEGER", nullable: false),
                GuildId = table.Column<ulong>(type: "INTEGER", nullable: false),
                RoleDependencyId = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RoleWithDependencies", x => x.Id);
                table.ForeignKey(
                    name: "FK_RoleWithDependencies_DiscordGuilds_GuildId",
                    column: x => x.GuildId,
                    principalTable: "DiscordGuilds",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_RoleWithDependencies_RoleDependencies_RoleDependencyId",
                    column: x => x.RoleDependencyId,
                    principalTable: "RoleDependencies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RoleDependencies_GuildId",
            table: "RoleDependencies",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_RoleWithDependencies_GuildId",
            table: "RoleWithDependencies",
            column: "GuildId");

        migrationBuilder.CreateIndex(
            name: "IX_RoleWithDependencies_RoleDependencyId",
            table: "RoleWithDependencies",
            column: "RoleDependencyId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RoleWithDependencies");

        migrationBuilder.DropTable(
            name: "RoleDependencies");
    }
}
