using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sartlan.Data.EF.Access.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectSynopsis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Synopsis",
                table: "Projects",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SynopsisPrompt",
                table: "Projects",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Synopsis",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "SynopsisPrompt",
                table: "Projects");
        }
    }
}
