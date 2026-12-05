using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sartlan.Data.EF.Access.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectSwitchedOffChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SwitchedOffChecks",
                table: "Projects",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SwitchedOffChecks",
                table: "Projects");
        }
    }
}
