namespace Sartlan.Application.DTOs.Projects;

// One page of a Game Text table, with the whole count for paging.
public partial class TextEntryPageDto
{
    public List<TextEntryDto> Items { get; set; } = [];
    public int Total { get; set; }
}
