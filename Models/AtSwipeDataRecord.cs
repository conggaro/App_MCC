namespace DbTransferTool.Models;

public sealed class AtSwipeDataRecord
{
    public required string ITimeId { get; init; }

    public required DateTime ValTime { get; init; }

    public required DateTime WorkingDay { get; init; }
}
