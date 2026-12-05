using Sartlan.Application.Data.Providers;
using Sartlan.Application.Prompting;

namespace Sartlan.Tests.Prompting;

public class EditingPromptTests
{
    private static string ContentOf(IReadOnlyList<LlmMessage> messages, string role)
        => messages.Single(message => message.Role == role).Content;

    [Fact]
    public void Never_shows_the_editor_the_source_text()
    {
        var messages = EditingPrompt.Build("Перевод.", "Прежнее.", null);

        Assert.All(messages, message => Assert.DoesNotContain("<source_text>", message.Content));
        Assert.Contains("<translation>\nПеревод.\n</translation>", ContentOf(messages, "user"));
    }

    [Fact]
    public void Carries_the_previous_translation_before_the_one_being_edited()
    {
        var user = ContentOf(EditingPrompt.Build("Перевод.", "Прежнее.", null), "user");

        Assert.Contains("<previous_translation>\nПрежнее.\n</previous_translation>", user);

        Assert.True(
            user.IndexOf("<previous_translation>", StringComparison.Ordinal)
            < user.IndexOf("<translation>", StringComparison.Ordinal));
    }

    [Fact]
    public void Leaves_the_previous_block_out_when_there_is_none()
    {
        var user = ContentOf(EditingPrompt.Build("Перевод.", null, null), "user");

        Assert.DoesNotContain("<previous_translation>", user);
    }

    [Fact]
    public void Carries_the_glossary_only_when_there_is_one_to_guard()
    {
        Assert.Contains(
            "<glossary>\nСтранник = Странник\n</glossary>",
            ContentOf(EditingPrompt.Build("Перевод.", null, "Странник = Странник"), "user"));

        Assert.DoesNotContain(
            "<glossary>",
            ContentOf(EditingPrompt.Build("Перевод.", null, null), "user"));
    }
}
