using Sartlan.Application.Data.Providers;
using Sartlan.Application.Prompting;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Tests.Prompting;

public class TranslationPromptTests
{
    private static Project NewProject(string? systemPrompt = null, string? glossary = null)
        => new() { Title = "Тест", SystemPrompt = systemPrompt, Glossary = glossary };

    private static ChainLink Link(string original, string? translate)
        => new() { ProjectId = 1, OrderIndex = 0, Original = original, Translate = translate };

    private static string ContentOf(IReadOnlyList<LlmMessage> messages, string role)
        => messages.Single(message => message.Role == role).Content;

    [Fact]
    public void Asks_for_the_source_text_in_its_own_tag()
    {
        var messages = TranslationPrompt.Build(NewProject(), null, "Переведи меня.", 4000);

        var user = ContentOf(messages, "user");

        Assert.EndsWith("<source_text>\nПереведи меня.\n</source_text>", user);
        Assert.DoesNotContain("<context_previous>", user);
    }

    [Fact]
    public void Puts_the_instructions_and_the_glossary_into_the_system_message()
    {
        var messages = TranslationPrompt.Build(
            NewProject("Переводи вольно.", "сигма = сигма"),
            null,
            "Сигма прошла.",
            4000);

        var system = ContentOf(messages, "system");

        Assert.StartsWith("Переводи вольно.", system);
        Assert.Contains("<glossary>\nсигма = сигма\n</glossary>", system);
    }

    [Fact]
    public void Carries_only_the_terms_this_link_mentions()
    {
        var system = ContentOf(
            TranslationPrompt.Build(
                NewProject(null, "сигма = сигма\nкварк = кварк"),
                null,
                "Только сигма, ничего больше.",
                4000),
            "system");

        Assert.Contains("сигма = сигма", system);
        Assert.DoesNotContain("кварк", system);
    }

    [Fact]
    public void Leaves_the_glossary_out_when_this_link_needs_none_of_it()
    {
        var system = ContentOf(
            TranslationPrompt.Build(NewProject("Переводи вольно.", "сигма = сигма"), null, "Текст.", 4000),
            "system");

        Assert.DoesNotContain("<glossary>", system);
    }

    [Fact]
    public void Warns_about_the_context_only_when_there_is_context()
    {
        var withTail = TranslationPrompt.Build(NewProject(), Link("Прошлое.", "Прежнее."), "Дальше.", 4000);
        var withoutTail = TranslationPrompt.Build(NewProject(), null, "Дальше.", 4000);

        Assert.Contains(
            "<previous_translation>\nПрежнее.\n</previous_translation>",
            ContentOf(withTail, "user"));

        Assert.DoesNotContain("<context_previous>", ContentOf(withoutTail, "user"));
        Assert.DoesNotContain("<context_previous>", ContentOf(withoutTail, "system"));
        Assert.Contains("<context_previous>", ContentOf(withTail, "system"));
    }

    [Fact]
    public void Teaches_every_translating_request_to_think_short()
    {
        // Reasoning tokens are paid out of the Context window of the Provider; the rule belongs to
        // every request that translates, with or without a System Prompt of its own.
        var system = ContentOf(TranslationPrompt.Build(NewProject(), null, "Дальше.", 4000), "system");

        Assert.Contains("Размышляй коротко", system);
    }

    [Fact]
    public void Keeps_the_source_whole_when_the_budget_leaves_no_room_for_the_context()
    {
        var source = new string('в', 3000);

        var messages = TranslationPrompt.Build(NewProject(), Link("Прошлое.", "Прежнее."), source, 10);

        var user = ContentOf(messages, "user");

        Assert.Contains(source, user);
        Assert.Contains("Прежнее.", user);
    }

    [Fact]
    public void Carries_the_context_before_the_source()
    {
        var user = ContentOf(
            TranslationPrompt.Build(NewProject(), Link("Прошлое.", "Прежнее."), "Дальше.", 4000),
            "user");

        Assert.True(
            user.IndexOf("<context_previous>", StringComparison.Ordinal)
            < user.IndexOf("<source_text>", StringComparison.Ordinal));
    }
}
