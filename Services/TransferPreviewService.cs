using DbTransferTool.Configuration;
using DbTransferTool.Database;
using DbTransferTool.Repositories;

namespace DbTransferTool.Services;

public sealed class TransferPreviewService(AppSettings settings)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var networkChecker = new NetworkChecker();
        await networkChecker.CheckAsync("SourceDb", settings.SourceDb.NetworkCheck, cancellationToken);

        Console.WriteLine();

        var tester = new DbConnectionTester();
        await tester.TestAsync("SourceDb", settings.SourceDb, cancellationToken);

        var sourceRepository = new SourceRepository(settings.SourceDb);
        var rows = await sourceRepository.PreviewAsync(cancellationToken);

        Console.WriteLine();
        Console.WriteLine($"Preview rows: {rows.Count}");
        PrintRows(rows);

        Console.WriteLine();
        Console.WriteLine("Target insert is not executed yet. Waiting for business mapping approval.");
    }

    private static void PrintRows(IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        if (rows.Count == 0)
        {
            Console.WriteLine("No data returned.");
            return;
        }

        foreach (var row in rows)
        {
            Console.WriteLine(string.Join(" | ", row.Select(column => $"{column.Key}={FormatValue(column.Value)}")));
        }
    }

    private static string FormatValue(object? value)
    {
        return value switch
        {
            null => "NULL",
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd HH:mm:ss"),
            _ => Convert.ToString(value) ?? string.Empty
        };
    }
}
