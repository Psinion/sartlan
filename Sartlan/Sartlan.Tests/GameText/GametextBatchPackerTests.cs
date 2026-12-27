using Sartlan.Application.GameText;
using Sartlan.Domain.Entities.Projects;
using Xunit;

namespace Sartlan.Tests.GameText;

public class GametextBatchPackerTests
{
    private static TextEntry Line(long order, string source, string? group = "a|1")
        => new()
        {
            Id = order,
            ProjectId = 1,
            ExternalId = $"line-{order}",
            OrderIndex = order,
            GroupLabel = group,
            Sources = GametextSources.Write(new Dictionary<string, string> { ["en"] = source })
        };

    [Fact]
    public void Reading_order_survives_a_mixed_input()
    {
        var batches = GametextBatchPacker.Pack(
            new List<TextEntry> { Line(30, "c"), Line(10, "a"), Line(20, "b") }, "en");

        Assert.Single(batches);
        Assert.Equal(new long[] { 10, 20, 30 }, batches[0].Select(entry => entry.OrderIndex));
    }

    [Fact]
    public void A_batch_never_grows_past_the_entry_ceiling()
    {
        var lines = Enumerable.Range(1, GametextBatchPacker.MaxEntries + 10)
            .Select(at => Line(at, "short")).ToList();

        var batches = GametextBatchPacker.Pack(lines, "en");

        Assert.All(batches, batch => Assert.True(batch.Count <= GametextBatchPacker.MaxEntries));
        Assert.Equal(GametextBatchPacker.MaxEntries, batches[0].Count);
    }

    [Fact]
    public void A_batch_never_grows_past_the_character_ceiling()
    {
        var longLine = new string('x', 800);
        var lines = new List<TextEntry> { Line(1, longLine), Line(2, longLine), Line(3, "short") };

        var batches = GametextBatchPacker.Pack(lines, "en");

        Assert.Equal(2, batches.Count);
        Assert.Single(batches[0]);
        Assert.Equal(2, batches[1].Count);
    }

    [Fact]
    public void A_scene_boundary_starts_a_fresh_batch()
    {
        var lines = new List<TextEntry>
        {
            Line(1, "one", "scene-a"),
            Line(2, "two", "scene-a"),
            Line(3, "three", "scene-b")
        };

        var batches = GametextBatchPacker.Pack(lines, "en");

        Assert.Equal(2, batches.Count);
        Assert.Equal(new long[] { 1, 2 }, batches[0].Select(entry => entry.OrderIndex));
        Assert.Equal(new long[] { 3 }, batches[1].Select(entry => entry.OrderIndex));
    }

    [Fact]
    public void Lines_without_a_label_are_one_flat_run()
    {
        var lines = new List<TextEntry> { Line(1, "one", null), Line(2, "two", null) };

        var batches = GametextBatchPacker.Pack(lines, "en");

        Assert.Single(batches);
    }
}
