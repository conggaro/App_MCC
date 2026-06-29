using System.Data.Common;
using DbTransferTool.Configuration;
using DbTransferTool.Database;
using DbTransferTool.Models;

namespace DbTransferTool.Repositories;

public sealed class SourceRepository(DatabaseEndpointOptions options)
{
    private const string RecentIoInfoQuery = """
        SELECT
            IO_ID,
            DEV_ID,
            CA_ID,
            EM_ID,
            IO_DATE,
            IO_TIME,
            IO_IMAGE
        FROM IO_INFO
        WHERE IO_DATE >= CAST(DATEADD(DAY, -@Days, GETDATE()) AS DATE)
          AND EM_ID IS NOT NULL
          AND IO_DATE IS NOT NULL
          AND IO_TIME IS NOT NULL
        ORDER BY IO_DATE, IO_TIME, IO_ID
        """;

    public async Task<IReadOnlyList<IoInfoRecord>> GetRecentIoInfoAsync(
        int days,
        CancellationToken cancellationToken)
    {
        await using var connection = DbConnectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = RecentIoInfoQuery;
        command.CommandTimeout = 120;

        var daysParameter = command.CreateParameter();
        daysParameter.ParameterName = "@Days";
        daysParameter.Value = days;
        command.Parameters.Add(daysParameter);

        var rows = new List<IoInfoRecord>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new IoInfoRecord
            {
                IoId = reader.GetInt32(reader.GetOrdinal("IO_ID")),
                DevId = await ReadNullableInt32Async(reader, "DEV_ID", cancellationToken),
                CaId = await ReadNullableInt32Async(reader, "CA_ID", cancellationToken),
                EmId = await ReadNullableInt32Async(reader, "EM_ID", cancellationToken),
                IoDate = await ReadNullableDateAsync(reader, "IO_DATE", cancellationToken),
                IoTime = await ReadNullableTimeAsync(reader, "IO_TIME", cancellationToken),
                IoImage = await ReadNullableStringAsync(reader, "IO_IMAGE", cancellationToken)
            });
        }

        return rows;
    }

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> PreviewAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.PreviewQuery))
        {
            throw new InvalidOperationException("SourceDb: PreviewQuery is required for preview mode.");
        }

        await using var connection = DbConnectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = options.PreviewQuery;
        command.CommandTimeout = 60;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await ReadRowsAsync(reader, cancellationToken);
    }

    private static async Task<int?> ReadNullableInt32Async(
        DbDataReader reader,
        string columnName,
        CancellationToken cancellationToken)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return await reader.IsDBNullAsync(ordinal, cancellationToken) ? null : reader.GetInt32(ordinal);
    }

    private static async Task<DateTime?> ReadNullableDateAsync(
        DbDataReader reader,
        string columnName,
        CancellationToken cancellationToken)
    {
        var ordinal = reader.GetOrdinal(columnName);
        if (await reader.IsDBNullAsync(ordinal, cancellationToken))
        {
            return null;
        }

        var value = reader.GetValue(ordinal);
        return value switch
        {
            DateTime dateTime => dateTime.Date,
            DateOnly dateOnly => dateOnly.ToDateTime(TimeOnly.MinValue),
            _ => Convert.ToDateTime(value).Date
        };
    }

    private static async Task<TimeSpan?> ReadNullableTimeAsync(
        DbDataReader reader,
        string columnName,
        CancellationToken cancellationToken)
    {
        var ordinal = reader.GetOrdinal(columnName);
        if (await reader.IsDBNullAsync(ordinal, cancellationToken))
        {
            return null;
        }

        var value = reader.GetValue(ordinal);
        return value switch
        {
            TimeSpan timeSpan => timeSpan,
            DateTime dateTime => dateTime.TimeOfDay,
            TimeOnly timeOnly => timeOnly.ToTimeSpan(),
            _ => TimeSpan.Parse(Convert.ToString(value) ?? string.Empty)
        };
    }

    private static async Task<string?> ReadNullableStringAsync(
        DbDataReader reader,
        string columnName,
        CancellationToken cancellationToken)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return await reader.IsDBNullAsync(ordinal, cancellationToken)
            ? null
            : reader.GetString(ordinal);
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
