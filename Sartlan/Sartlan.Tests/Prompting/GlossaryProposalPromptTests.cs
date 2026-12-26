using Sartlan.Application.Glossary;
using Sartlan.Application.Prompting;

namespace Sartlan.Tests.Prompting;

public class GlossaryProposalPromptTests
{
    private static GlossaryCandidate Candidate(string term, params string[] snippets)
        => new(term, 2, snippets);

    private static GlossaryEntry Proposal(string term)
        => new(term, ["вариант"], false);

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

    [Fact]
    public void Puts_the_term_the_chain_repeats_most_first()
    {
        var candidates = new[]
        {
            new GlossaryCandidate("Странник", 2, []),
            new GlossaryCandidate("Урсум Кал", 7, []),
        };

        var ranked = GlossaryProposalPrompt.RankByFrequency(
            [Proposal("Странник"), Proposal("Урсум Кал")],
            candidates);

        Assert.Equal(["Урсум Кал", "Странник"], ranked.Select(entry => entry.Term));
    }

    [Fact]
    public void Keeps_a_proposal_no_candidate_offers_in_the_last_place()
    {
        var ranked = GlossaryProposalPrompt.RankByFrequency(
            [Proposal("Диковинка"), Proposal("Урсум Кал")],
            [new GlossaryCandidate("Урсум Кал", 3, [])]);

        Assert.Equal(["Урсум Кал", "Диковинка"], ranked.Select(entry => entry.Term));
    }

    [Fact]
    public void Breaks_a_frequency_tie_by_the_term_itself()
    {
        var candidates = new[]
        {
            new GlossaryCandidate("Якорь", 4, []),
            new GlossaryCandidate("Абордаж", 4, []),
        };

        var ranked = GlossaryProposalPrompt.RankByFrequency(
            [Proposal("Якорь"), Proposal("Абордаж")],
            candidates);

        Assert.Equal(["Абордаж", "Якорь"], ranked.Select(entry => entry.Term));
    }
}
