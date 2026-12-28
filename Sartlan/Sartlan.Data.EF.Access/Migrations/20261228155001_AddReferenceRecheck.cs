using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sartlan.Data.EF.Access.Migrations
{
    /// <inheritdoc />
    public partial class AddReferenceRecheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "TranslationRuns",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "ReferenceChecked",
                table: "TextEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "TranslationRuns");

            migrationBuilder.DropColumn(
                name: "ReferenceChecked",
                table: "TextEntries");
        }
    }
}
