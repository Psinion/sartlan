using Sartlan.Application.Validation;

namespace Sartlan.Tests.Validation;

public class TranslationeseCandidatesTests
{
    [Fact]
    public void Counts_one_phrase_deleted_in_several_projects_once_with_its_project_count()
    {
        var edits = new[]
        {
            new TranslationEdit(1, "Ты сам представил собой проблему.", "Ты сам создал проблему."),
            new TranslationEdit(2, "Враг представил собой проблему.", "Враг создал проблему."),
        };

        var candidates = TranslationeseCandidates.Mine(edits);

        Assert.Single(candidates);
        Assert.Equal("представил собой", candidates[0].Phrase);
        Assert.Equal(2, candidates[0].Occurrences);
        Assert.Equal(2, candidates[0].Projects);
    }

    [Fact]
    public void Ignores_a_single_deleted_word_as_rewording()
    {
        var candidates = TranslationeseCandidates.Mine(
            [new TranslationEdit(1, "Она очень устала вчера.", "Она устала вчера.")]);

        Assert.Empty(candidates);
    }

    [Fact]
    public void Ignores_a_deleted_run_longer_than_a_phrase()
    {
        var candidates = TranslationeseCandidates.Mine(
            [new TranslationEdit(
                1,
                "Он начал говорить что то но вдруг тихо замолчал навсегда.",
                "Он замолчал навсегда.")]);

        Assert.Empty(candidates);
    }

    [Fact]
    public void Keeps_a_phrase_the_person_reworded_around()
    {
        var candidates = TranslationeseCandidates.Mine(
            [new TranslationEdit(
                1,
                "Враг совсем не представил собой опасность.",
                "Враг нисколько не представил собой опасность.")]);

        Assert.DoesNotContain(candidates, candidate => candidate.Phrase.Contains("представил", StringComparison.Ordinal));
    }

    [Fact]
    public void Puts_the_most_frequently_deleted_phrase_first()
    {
        var edits = new[]
        {
            new TranslationEdit(1, "Он представил собой угрозу.", "Он создал угрозу."),
            new TranslationEdit(2, "Ты сам представил собой проблему.", "Ты сам создал проблему."),
            new TranslationEdit(3, "Враг представил собой проблему.", "Враг создал проблему."),
            new TranslationEdit(2, "Магия несла в себе угрозу.", "Магия несла угрозу."),
        };

        var candidates = TranslationeseCandidates.Mine(edits);

        Assert.Equal(2, candidates.Count);
        Assert.Equal("представил собой", candidates[0].Phrase);
        Assert.Equal(3, candidates[0].Occurrences);
        Assert.Equal("в себе", candidates[1].Phrase);
        Assert.Equal(1, candidates[1].Occurrences);
    }

    [Fact]
    public void Merges_a_fragment_whose_words_sit_inside_a_longer_candidate()
    {
        // The same habit seen through different kept words: the first link drops "щеки слегка
        // закрасил" whole, the second keeps "щеки" and so only "слегка закрасил" registers.
        var edits = new[]
        {
            new TranslationEdit(1, "Щеки слегка закрасил румянец.", "Румянец коснулся лица."),
            new TranslationEdit(2, "Румянец слегка закрасил щеки.", "Румянец коснулся щеки."),
        };

        var candidates = TranslationeseCandidates.Mine(edits);

        Assert.Single(candidates);
        Assert.Equal("щеки слегка закрасил", candidates[0].Phrase);
        Assert.Equal(2, candidates[0].Occurrences);
        Assert.Equal(2, candidates[0].Projects);
    }
}
