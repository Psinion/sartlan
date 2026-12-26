using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sartlan.Data.EF.Access.Migrations
{
    /// <inheritdoc />
    public partial class AddTranslationeseEntries : Migration
    {
        // The seed of the Translationese Watchlist: classic канцелярит turns from Russian style
        // guides, not one book's pet phrases. A person prunes and grows the rows from here; the
        // page shows how often each one fires. Kind 0 is Phrase, 1 is Regex.
        private static object[] Seed(string id, string pattern, int kind, string note)
            => [long.Parse(id), pattern, kind, note, true, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null];

        private static object[,] SeedTable(params object[][] rows)
        {
            var values = new object[rows.Length, 7];

            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < 7; column++)
                {
                    values[row, column] = rows[row][column];
                }
            }

            return values;
        }

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TranslationeseEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Pattern = table.Column<string>(type: "TEXT", nullable: false),
                    Kind = table.Column<int>(type: "INTEGER", nullable: false),
                    Note = table.Column<string>(type: "TEXT", nullable: false),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TranslationeseEntries", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "TranslationeseEntries",
                columns: ["Id", "Pattern", "Kind", "Note", "IsEnabled", "CreatedAt", "UpdatedAt"],
                values: SeedTable(
                    Seed("1", "представля* собой", 0, "заменить простым глаголом: «представлял собой угрозу» — «угрожал»"),
                    Seed("2", "явля*", 0, "убрать или заменить простым сказуемым: «является другом» — «друг»"),
                    Seed("3", "осуществля*", 0, "заменить простым глаголом: «осуществляет контроль» — «контролирует»"),
                    Seed("4", @"воплот[а-я]*|воплощ[а-я]*", 1, "заменить простым глаголом: «воплотить замысел» — «осуществить замысел»"),
                    Seed("5", "вызыва* чувство", 0, "назвать чувство прямо: «вызывал чувство уважения» — «внушал уважение»"),
                    Seed("6", "име* место", 0, "назвать событие глаголом: «имел место сбой» — «произошёл сбой»"),
                    Seed("7", "со стороны", 0, "назвать действующее лицо: «критика со стороны начальства» — «начальство критиковало»"),
                    Seed("8", "в рамках", 0, "заменить простым обстоятельством: «в рамках встречи» — «на встрече»"),
                    Seed("9", "на правах", 0, "заменить наречием: «на правах друга» — «по-дружески»"),
                    Seed("10", @"в настоящее время|на данный момент|в данный момент", 1, "сказать «сейчас» или «теперь»"),
                    Seed("11", @"(?:следует|стоит|необходимо|важно) отмет[а-я]*", 1, "убрать и сказать прямо"),
                    Seed("12", "в сфере", 0, "заменить существительным: «в сфере образования» — «в образовании»"),
                    Seed("13", @"(?:был|была|было|были) (?:сделан[а-я]*|создан[а-я]*|построен[а-я]*|организован[а-я]*|запущен[а-я]*|утвержден[а-я]*|разработан[а-я]*)", 1, "построить активную фразу: «был построен дом» — «построили дом»"),
                    Seed("14", @"застави[а-я]* (?:меня|тебя|его|е[её]|нас|вас|их) почувствова[а-я]*", 1, "сказать своим лицом: «это заставило его почувствовать» — «он почувствовал»"),
                    Seed("15", "не мо* не", 0, "сказать прямо: «не мог не заметить» — «замечал»"),
                    Seed("16", "при наличии", 0, "сказать «если есть»"),
                    Seed("17", @"(?:такого|особого) рода", 1, "заменить прилагательным: «ошибки такого рода» — «такие ошибки»"))
                );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TranslationeseEntries");
        }
    }
}
