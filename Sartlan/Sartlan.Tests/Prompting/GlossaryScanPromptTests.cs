using Sartlan.Application.Prompting;

namespace Sartlan.Tests.Prompting;

public class GlossaryScanPromptTests
{
    [Fact]
    public void Reads_the_terms_and_notes_a_scan_answers_with()
    {
        var found = GlossaryScanPrompt.ReadAnswer("""
            [
              { "term": "Xey'sa", "note": "женское имя, склоняется" },
              { "term": "Kessarine", "note": "название места, не склоняется" }
            ]
            """);

        Assert.Equal(["Xey'sa", "Kessarine"], found.Select(candidate => candidate.Term));
        Assert.Equal("женское имя, склоняется", found[0].Note);
    }

    // A real server writes one row badly and still means the rest: a broken object costs itself, never
    // the good terms written beside it in the same array.
    [Fact]
    public void Keeps_the_good_rows_when_one_object_in_the_array_is_broken()
    {
        var found = GlossaryScanPrompt.ReadAnswer("""
            ```json
            [
              { "term": "thrall-market", "note": "рынок рабов" },
              { � "term": "Dombek", "note": "название места" },
              { "term": "Yvenne", "note": "женское имя" }
            ]
            ```
            """);

        Assert.Equal(["thrall-market", "Yvenne"], found.Select(candidate => candidate.Term));
    }

    // A note is the whole reason a scanned term is kept: a term with nothing to say about it is a term
    // code can find on its own, so the scan adds no row for it.
    [Fact]
    public void Drops_a_scanned_term_the_scan_said_nothing_about()
    {
        var found = GlossaryScanPrompt.ReadAnswer("""
            [
              { "term": "Harrowdeep", "note": "   " },
              { "term": "Wardens", "note": "название сословия" }
            ]
            """);

        Assert.Equal(["Wardens"], found.Select(candidate => candidate.Term));
    }

    [Fact]
    public void Drops_a_clause_the_model_wrote_instead_of_a_term()
    {
        var longTerm = new string('с', 70);

        var found = GlossaryScanPrompt.ReadAnswer($$"""[ { "term": "{{longTerm}}", "note": "заметка" } ]""");

        Assert.Empty(found);
    }

    // Prose, an apology, no array at all: an empty scan, not a crash — the code floor stands on its own.
    [Fact]
    public void Answers_nothing_when_the_scan_wrote_no_json()
    {
        Assert.Empty(GlossaryScanPrompt.ReadAnswer("I could not find any entities in this passage."));
        Assert.Empty(GlossaryScanPrompt.ReadAnswer(null));
    }

    // A batch of ChainLinks is scanned in one request, each kept in its own passage so the entities
    // still carry the context they came from (ADR 0014).
    [Fact]
    public void Builds_one_request_with_a_passage_per_link_when_scanning_a_batch()
    {
        var message = Assert.Single(GlossaryScanPrompt.Build(["Xey'sa stands.", "Kessarine sleeps."], null));

        Assert.Contains("<passage n=\"1\">", message.Content);
        Assert.Contains("<passage n=\"2\">", message.Content);
        Assert.Contains("Xey'sa stands.", message.Content);
        Assert.Contains("Kessarine sleeps.", message.Content);
        Assert.DoesNotContain("<source_text>", message.Content);
    }

    // A single ChainLink goes through the same batch shape, so the scan sees one passage either way.
    [Fact]
    public void Wraps_a_single_link_in_a_passage_too()
    {
        var message = Assert.Single(GlossaryScanPrompt.Build("Xey'sa stands.", null));

        Assert.Contains("<passage n=\"1\">", message.Content);
        Assert.Contains("Xey'sa stands.", message.Content);
    }
}
