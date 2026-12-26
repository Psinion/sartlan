using System.Text.RegularExpressions;

namespace Sartlan.Application.Validation;

// One entry of the Translationese Watchlist: a fixed turn of Russian — канцелярит or a calque —
// that Translation Checks flag wherever a Translation shows it. The Note is the fix an Editing Pass
// is told, the one thing a bare quotation cannot carry.
//
// The Pattern is a regex over normalized text (lower case, words separated by single spaces, ё read
// as е); it is pinned to whole words by the check, so it is written without word boundaries and
// without ё.
public sealed record WatchedConstruction(string Code, string Pattern, string Note)
{
    // Compiled once, with the whole-word frame the normalized text needs.
    public Regex Regex { get; } = new(
        @"(?<=^|\s)(?:" + Pattern + @")(?=\s|$)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
}

// The app-wide registry of Watched Constructions. It belongs to no Project: these are habits of
// Russian, not of a book or a Model, so one list serves every Chain. It grows only by a person's
// decision — a construction seen repeatedly across Projects — and a construction that stops firing
// is deleted; the entries are findings' statistics in the stored Verdicts.
//
// It lives in code, not in the database, and never reaches a prompt: a check reads it, an editor is
// told only the few constructions this Translation actually shows. A few dozen entries is the whole
// class — the list must stay around MaxEntries, not grow without end.
public static class TranslationeseWatchlist
{
    // The registry is meant to converge on a couple of dozen entries; anything near this cap has
    // stopped being a construction and become a phrase collection.
    public const int MaxEntries = 100;

    public static IReadOnlyList<WatchedConstruction> All { get; } =
    [
        new("stands_for",
            @"представля[а-я]* собой",
            "заменить простым глаголом: «представлял собой угрозу» — «угрожал»"),

        new("is_a",
            @"явля(?:ется|ются|емся|ешься|етесь|лся|лась|лось|лись|ясь)",
            "убрать или заменить простым сказуемым: «является другом» — «друг»"),

        new("carries_out",
            @"осуществля[а-я]*",
            "заменить простым глаголом: «осуществляет контроль» — «контролирует»"),

        new("brings_to_life",
            @"воплот[а-я]*|воплощ[а-я]*",
            "заменить простым глаголом: «воплотить замысел» — «осуществить замысел»"),

        new("arouses_a_feeling",
            @"вызыва[а-я]* чувство",
            "назвать чувство прямо: «вызывал чувство уважения» — «внушал уважение»"),

        new("takes_place",
            @"(?:имеет|имеют|имело|имели) место",
            "назвать событие глаголом: «имел место сбой» — «произошёл сбой»"),

        new("from_the_side_of",
            @"со стороны",
            "назвать действующее лицо: «критика со стороны начальства» — «начальство критиковало»"),

        new("within_the_framework_of",
            @"в рамках",
            "заменить простым обстоятельством: «в рамках встречи» — «на встрече»"),

        new("on_the_rights_of",
            @"на правах",
            "заменить наречием: «на правах друга» — «по-дружески»"),

        new("at_the_present_moment",
            @"в настоящее время|на данный момент|в данный момент",
            "сказать «сейчас» или «теперь»"),

        new("it_is_worth_noting",
            @"(?:следует|стоит|необходимо|важно) отмет[а-я]*",
            "убрать и сказать прямо"),

        new("in_the_sphere_of",
            @"в сфере",
            "заменить существительным: «в сфере образования» — «в образовании»"),

        new("was_done_by",
            @"(?:был|была|было|были) (?:сделан[а-я]*|создан[а-я]*|построен[а-я]*|организован[а-я]*|запущен[а-я]*|утвержден[а-я]*|разработан[а-я]*)",
            "построить активную фразу: «был построен дом» — «построили дом»"),

        new("made_me_feel",
            @"застави[а-я]* (?:меня|тебя|его|е[её]|нас|вас|их) почувствова[а-я]*",
            "сказать своим лицом: «это заставило его почувствовать» — «он почувствовал»"),

        new("could_not_but",
            @"не мо[а-я]* не",
            "сказать прямо: «не мог не заметить» — «замечал»"),

        new("in_the_presence_of",
            @"при наличии",
            "сказать «если есть»"),

        new("of_a_certain_kind",
            @"(?:такого|особого) рода",
            "заменить прилагательным: «ошибки такого рода» — «такие ошибки»")
    ];
}
