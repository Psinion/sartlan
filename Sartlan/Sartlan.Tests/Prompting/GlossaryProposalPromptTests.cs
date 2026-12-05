using Sartlan.Application.Glossary;
using Sartlan.Application.Prompting;

namespace Sartlan.Tests.Prompting;

public class GlossaryProposalPromptTests
{
    private static GlossaryCandidate Candidate(string term, params string[] snippets)
        => new(term, 2, snippets);

    [Fact]
    public void Reads_the_lines_the_model_answers_with()
    {
        var entries = GlossaryProposalPrompt.ReadAnswer("""
            Урсум Кал = Урсум Кал
            - Странник = Скиталец | Странник
            Я не совсем понял задачу.
            """);

        Assert.Equal(["Урсум Кал", "Странник"], entries.Select(entry => entry.Term));
        Assert.Equal(["Скиталец", "Странник"], entries[1].Renderings);
    }

    [Fact]
    public void Proposes_nobody_approved()
    {
        var entries = GlossaryProposalPrompt.ReadAnswer("странник = скиталец");

        Assert.False(Assert.Single(entries).Approved);
    }

    [Fact]
    public void Keeps_nobody_the_model_only_apologised_to()
    {
        Assert.Empty(GlossaryProposalPrompt.ReadAnswer("Конечно, вот ваши термины."));
        Assert.Empty(GlossaryProposalPrompt.ReadAnswer(null));
    }

    [Fact]
    public void Keeps_no_term_the_length_of_a_sentence()
    {
        var line = new string('т', 80) + " = вариант";

        Assert.Empty(GlossaryProposalPrompt.ReadAnswer(line));
    }

    [Fact]
    public void Asks_in_one_user_message_never_in_the_system_role()
    {
        var messages = GlossaryProposalPrompt.Build([Candidate("Урсум Кал", "…про Урсум Кал…")], null);

        var message = Assert.Single(messages);

        Assert.Equal("user", message.Role);
        Assert.DoesNotContain("<project_instructions>", message.Content);
    }

    [Fact]
    public void Carries_the_Project_instructions_as_a_block_the_answer_is_still_read_by()
    {
        var message = Assert.Single(GlossaryProposalPrompt.Build([Candidate("Урсум Кал", "…про Урсум Кал…")], "Переводи вольно."));

        Assert.Contains("<project_instructions>\nПереводи вольно.\n</project_instructions>", message.Content);
        Assert.Contains("<candidates>\nУрсум Кал\n  …про Урсум Кал…\n</candidates>", message.Content);
    }
}
