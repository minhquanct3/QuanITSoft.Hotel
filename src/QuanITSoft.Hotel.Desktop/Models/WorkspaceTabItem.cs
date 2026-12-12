namespace QuanITSoft.Hotel.Desktop.Models;

public sealed class WorkspaceTabItem
{
    public required string Key { get; init; }

    public required string Title { get; init; }

    public required string Description { get; init; }

    public required object Content { get; init; }

    public bool CanClose { get; init; } = true;
}
