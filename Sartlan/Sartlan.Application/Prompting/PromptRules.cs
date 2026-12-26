namespace Sartlan.Application.Prompting;

// The standing instructions every request repeats, kept in one place so a request that shows the
// Glossary or the Context Tail says the same thing about it as every other request.
public static class PromptRules
{
    public const string Glossary =
        "Переводи термины из <glossary> только так, как указано в нём.";

    public const string ContextTail =
        "<context_previous> — это конец уже переведённого фрагмента, который стоит прямо перед "
        + "текущим. Не переводи его, не пересказывай и не продолжай. Используй его только для того, "
        + "чтобы в переводе совпали род, имена, время, обращение и стиль.";

    // Reasoning tokens are paid for out of the same window and the same seconds as the Translation,
    // and an essay in there fixes nothing this link needs.
    public const string Thinking =
        "Размышляй коротко: не пиши черновиков и рассуждений ни о чём. Решай только спорное — "
        + "термин, имя, род, согласование — одной строкой на место, и сразу переводя.";
}
