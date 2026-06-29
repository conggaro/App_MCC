namespace DbTransferTool.Models;

public sealed class IoInfoRecord
{
    public int IoId { get; init; }

    public int? DevId { get; init; }

    public int? CaId { get; init; }

    public int? EmId { get; init; }

    public DateTime? IoDate { get; init; }

    public TimeSpan? IoTime { get; init; }

    public string? IoImage { get; init; }
}
