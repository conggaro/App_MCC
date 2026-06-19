using System.Data.Common;
using DbTransferTool.Configuration;
using DbTransferTool.Database;

namespace DbTransferTool.Repositories;

public sealed class SourceRepository(DatabaseEndpointOptions options)
{
    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> PreviewAsync(CancellationToken cancellationToken)
    {
        await using var connection = DbConnectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = options.PreviewQuery;
        command.CommandTimeout = 60;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await ReadRowsAsync(reader, cancellationToken);
    }

    private static async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ReadRowsAsync(
        DbDataReader reader,
        CancellationToken cancellationToken)
    {
        var rows = new List<IReadOnlyDictionary<string, object?>>();

        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = await reader.IsDBNullAsync(i, cancellationToken)
                    ? null
                    : reader.GetValue(i);
            }

            rows.Add(row);
        }

        return rows;
    }
}
