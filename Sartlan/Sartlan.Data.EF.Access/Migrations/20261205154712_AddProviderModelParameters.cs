using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sartlan.Data.EF.Access.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderModelParameters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // CoboldCpp no longer exists as a provider kind, and a row carrying its Type cannot
            // be read back. If it was the current one, llama.cpp takes over.
            migrationBuilder.Sql("""
                DELETE FROM "Providers" WHERE "Type" NOT IN (0, 1);
                UPDATE "Providers" SET "IsCurrent" = 1
                    WHERE "Type" = 0
                      AND NOT EXISTS (SELECT 1 FROM "Providers" WHERE "IsCurrent" = 1);
                """);

            migrationBuilder.AddColumn<int>(
                name: "ContextTailBudgetChars",
                table: "Providers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 4000);

            migrationBuilder.AddColumn<int>(
                name: "MaxTokens",
                table: "Providers",
                type: "INTEGER",
                nullable: true,
                defaultValue: 3072);

            migrationBuilder.AddColumn<double>(
                name: "MinP",
                table: "Providers",
                type: "REAL",
                nullable: true,
                defaultValue: 0.050000000000000003);

            migrationBuilder.AddColumn<double>(
                name: "RepeatPenalty",
                table: "Providers",
                type: "REAL",
                nullable: true,
                defaultValue: 1.1000000000000001);

            migrationBuilder.AddColumn<double>(
                name: "Temperature",
                table: "Providers",
                type: "REAL",
                nullable: true,
                defaultValue: 0.59999999999999998);

            migrationBuilder.AddColumn<bool>(
                name: "Thinking",
                table: "Providers",
                type: "INTEGER",
                nullable: true,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TopK",
                table: "Providers",
                type: "INTEGER",
                nullable: true,
                defaultValue: 64);

            migrationBuilder.AddColumn<double>(
                name: "TopP",
                table: "Providers",
                type: "REAL",
                nullable: true,
                defaultValue: 0.90000000000000002);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContextTailBudgetChars",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "MaxTokens",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "MinP",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "RepeatPenalty",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "Temperature",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "Thinking",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "TopK",
                table: "Providers");

            migrationBuilder.DropColumn(
                name: "TopP",
                table: "Providers");
        }
    }
}
