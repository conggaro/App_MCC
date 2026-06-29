using DbTransferTool.Models;

namespace DbTransferTool.Services;

public static class IoInfoToSwipeDataMapper
{
    public static IReadOnlyList<AtSwipeDataRecord> Map(IEnumerable<IoInfoRecord> sourceRows)
    {
        var mapped = new List<AtSwipeDataRecord>();

        foreach (var row in sourceRows)
        {
            if (!TryMap(row, out var record))
            {
                continue;
            }

            mapped.Add(record);
        }

        return mapped;
    }

    public static bool TryMap(IoInfoRecord row, out AtSwipeDataRecord record)
    {
        record = null!;

        if (row.EmId is null or <= 0 || row.IoDate is null || row.IoTime is null)
        {
            return false;
        }

        var workingDay = row.IoDate.Value.Date;
        var valTime = ValTimeNormalizer.ToSecondPrecision(workingDay.Add(row.IoTime.Value));

        record = new AtSwipeDataRecord
        {
            ITimeId = row.EmId.Value.ToString(),
            WorkingDay = workingDay,
            ValTime = valTime
        };

        return true;
    }
}
