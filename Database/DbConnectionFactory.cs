using System.Data.Common;
using DbTransferTool.Configuration;
using Microsoft.Data.SqlClient;

namespace DbTransferTool.Database;

public static class DbConnectionFactory
{
    private static readonly IReadOnlyDictionary<string, Func<string, DbConnection>> ConnectionFactories =
        new Dictionary<string, Func<string, DbConnection>>(StringComparer.OrdinalIgnoreCase)
        {
            ["SqlServer"] = connectionString => new SqlConnection(connectionString)
        };

    public static DbConnection Create(DatabaseEndpointOptions options)
    {
        if (!ConnectionFactories.TryGetValue(options.Provider, out var createConnection))
        {
            throw new NotSupportedException(
                $"Unsupported provider '{options.Provider}'. Supported values: {string.Join(", ", ConnectionFactories.Keys)}.");
        }

        return createConnection(options.ConnectionString);
    }
}
