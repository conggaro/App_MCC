namespace DbTransferTool.Models;

public readonly record struct SwipeDataKey(string ITimeId, DateTime ValTime)
{
    public string ITimeId { get; } = ITimeId;

    public DateTime ValTime { get; } = ValTimeNormalizer.ToSecondPrecision(ValTime);
}
