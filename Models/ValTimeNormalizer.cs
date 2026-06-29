namespace DbTransferTool.Models;

public static class ValTimeNormalizer
{
    public static DateTime ToSecondPrecision(DateTime value)
    {
        return new DateTime(
            value.Year,
            value.Month,
            value.Day,
            value.Hour,
            value.Minute,
            value.Second,
            value.Kind);
    }
}
