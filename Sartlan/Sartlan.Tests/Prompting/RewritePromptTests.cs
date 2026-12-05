using Sartlan.Application.Data.Providers;
using Sartlan.Application.Prompting;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Tests.Prompting;

public class RewritePromptTests
{
    private const string Translation = "Она оглянулась один раз и пошла дальше, не сказав ни слова.";

    private static Project NewProject(string? systemPrompt = null, string? glossary = null)
        => new() { Title = "Тест", SystemPrompt = systemPrompt, Glossary = glossary };

    private static ChainLink Link(string original, string? translate)
        => new() { ProjectId = 1, OrderIndex = 0, Original = original, Translate = translate };

    private static string ContentOf(IReadOnlyList<LlmMessage> messages, string role)
        => messages.Single(message => message.Role == role).Content;

    private static SelectionRewrite Around(string translation, string selected, string? direction = null,
        IReadOnlyList<string>? alreadyTried = null)
        => new(translation, translation.IndexOf(selected, StringComparison.Ordinal), selected.Length, direction, alreadyTried);

    [Fact]
    public void Wraps_only_the_selected_stretch_in_the_marker()
    {
        var messages = RewritePrompt.Build(
            NewProject(),
            null,
            "She looked back once and walked on.",
            Around(Translation, "оглянулась"),
            4000);

        var user = ContentOf(messages, "user");

        Assert.Contains("<edit_this>оглянулась</edit_this>", user);
        Assert.DoesNotContain("<edit_this>оглянулась</edit_this><edit_this>", user);

        // Everything around the marker is left exactly as the person sees it.
        Assert.Contains(
            "<translation>\nОна <edit_this>оглянулась</edit_this> один раз и пошла дальше, не сказав ни слова.\n</translation>",
            user);
    }

    [Fact]
    public void Shows_the_whole_link_so_the_fragment_can_be_made_to_fit_it()
    {
        var messages = RewritePrompt.Build(
            NewProject(),
            null,
            "She looked back once and walked on.",
            Around(Translation, "оглянулась"),
            4000);

        var user = ContentOf(messages, "user");

        Assert.Contains("<source_text>\nShe looked back once and walked on.\n</source_text>", user);
        Assert.Contains("<translation>", user);
    }

    [Fact]
    public void Carries_the_context_tail_of_the_link_before_as_a_translation_request_does()
    {
        var messages = RewritePrompt.Build(
            NewProject(),
            Link("Previous.", "Прежнее звено кончалось вот тут."),
            "She looked back once.",
            Around(Translation, "оглянулась"),
            4000);

        var user = ContentOf(messages, "user");

        Assert.Contains("<previous_translation>\nПрежнее звено кончалось вот тут.\n</previous_translation>", user);
        Assert.Contains(PromptRules.ContextTail, ContentOf(messages, "system"));
    }

    [Fact]
    public void Says_what_the_person_wants_instead_only_when_they_said_it()
    {
        var withDirection = ContentOf(
            RewritePrompt.Build(
                NewProject(),
                null,
                "Source.",
                Around(Translation, "оглянулась", "живее и короче"),
                4000),
            "user");

        var withoutDirection = ContentOf(
            RewritePrompt.Build(NewProject(), null, "Source.", Around(Translation, "оглянулась"), 4000),
            "user");

        Assert.Contains("<direction>\nживее и короче\n</direction>", withDirection);
        Assert.DoesNotContain("<direction>", withoutDirection);
    }

    [Fact]
    public void Tells_the_model_which_variants_it_already_produced()
    {
        var user = ContentOf(
            RewritePrompt.Build(
                NewProject(),
                null,
                "Source.",
                Around(Translation, "оглянулась", null, ["обернулась", "огляделась"]),
                4000),
            "user");

        Assert.Contains("«обернулась»", user);
        Assert.Contains("«огляделась»", user);
        Assert.Contains("не повторяй", user);
    }

    [Fact]
    public void Keeps_the_project_glossary_bound_to_the_link_being_rewritten()
    {
        var system = ContentOf(
            RewritePrompt.Build(
                NewProject("Переводи вольно.", "road = тракт\nriver = река"),
                null,
                "The road was long.",
                Around(Translation, "оглянулась"),
                4000),
            "system");

        Assert.Contains("road = тракт", system);
        Assert.DoesNotContain("river", system);
        Assert.Contains("Переводи вольно.", system);
    }

    [Fact]
    public void Composes_the_link_a_variant_would_produce()
    {
        var rewrite = Around(Translation, "оглянулась");

        Assert.Equal("оглянулась", rewrite.Selected);
        Assert.Equal(
            "Она обернулась один раз и пошла дальше, не сказав ни слова.",
            rewrite.ComposedWith("обернулась"));
    }
}
