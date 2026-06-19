using DbTransferTool.Configuration;

namespace DbTransferTool.Database;

public sealed class DbConnectionTester
{
    public async Task TestAsync(string name, DatabaseEndpointOptions options, CancellationToken cancellationToken)
    {
        await using var connection = DbConnectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        Console.WriteLine($"[{name}] Connection successful.");
    }
}
