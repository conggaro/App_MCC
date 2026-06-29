using DbTransferTool.Configuration;
using DbTransferTool.Database;
using DbTransferTool.Models;
using DbTransferTool.Repositories;

namespace DbTransferTool.Services;

public sealed class TransferPreviewService(AppSettings settings)
{
    private const int LookbackDays = 32;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        settings.TargetDb.Validate(nameof(settings.TargetDb));

        var networkChecker = new NetworkChecker();
        await networkChecker.CheckAsync("SourceDb", settings.SourceDb.NetworkCheck, cancellationToken);

        Console.WriteLine();

        var tester = new DbConnectionTester();
        await tester.TestAsync("SourceDb", settings.SourceDb, cancellationToken);
        await tester.TestAsync("TargetDb", settings.TargetDb, cancellationToken);

        var sourceRepository = new SourceRepository(settings.SourceDb);
        var sourceRows = await sourceRepository.GetRecentIoInfoAsync(LookbackDays, cancellationToken);

        Console.WriteLine();
        Console.WriteLine($"Source rows (last {LookbackDays} days): {sourceRows.Count}");

        var mappedRows = IoInfoToSwipeDataMapper.Map(sourceRows);
        var skippedInvalid = sourceRows.Count - mappedRows.Count;

        Console.WriteLine($"Mapped rows: {mappedRows.Count}");
        if (skippedInvalid > 0)
        {
            Console.WriteLine($"Skipped invalid rows: {skippedInvalid}");
        }

        PrintSampleRows(mappedRows);

        var fromDate = ValTimeNormalizer.ToSecondPrecision(DateTime.Today.AddDays(-LookbackDays));
        var targetRepository = new TargetRepository(settings.TargetDb);
        var existingKeys = await targetRepository.GetExistingKeysAsync(fromDate, cancellationToken);

        var uniqueRows = new List<AtSwipeDataRecord>();
        var duplicateCount = 0;

        foreach (var row in mappedRows)
        {
            var key = new SwipeDataKey(row.ITimeId, row.ValTime);
            if (!existingKeys.Add(key))
            {
                duplicateCount++;
                continue;
            }

            uniqueRows.Add(row);
        }

        Console.WriteLine();
        Console.WriteLine($"Duplicate rows skipped: {duplicateCount}");
        Console.WriteLine($"Rows to insert: {uniqueRows.Count}");

        if (uniqueRows.Count == 0)
        {
            Console.WriteLine("No new rows to insert.");
            return;
        }

        var inserted = await targetRepository.InsertAsync(uniqueRows, cancellationToken);

        Console.WriteLine();
        Console.WriteLine($"Inserted rows: {inserted}");
    }

    private static void PrintSampleRows(IReadOnlyList<AtSwipeDataRecord> rows)
    {
        if (rows.Count == 0)
        {
            Console.WriteLine("No mapped data.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Sample mapped rows:");

        foreach (var row in rows.Take(5))
        {
            Console.WriteLine(
                $"ITIME_ID={row.ITimeId} | WORKING_DAY={row.WorkingDay:yyyy-MM-dd} | VALTIME={row.ValTime:yyyy-MM-dd HH:mm:ss}");
        }
    }
}
