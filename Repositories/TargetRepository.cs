using System.Data.Common;
using DbTransferTool.Configuration;
using DbTransferTool.Database;
using DbTransferTool.Models;

namespace DbTransferTool.Repositories;

public sealed class TargetRepository(DatabaseEndpointOptions options)
{
    private const string ExistingKeysQuery = """
        SELECT ITIME_ID, VALTIME
        FROM AT_SWIPE_DATA
        WHERE VALTIME >= @FromDate
        """;

    private const string InsertQuery = """
        INSERT INTO AT_SWIPE_DATA
        (
            ITIME_ID,
            VALTIME,
            WORKING_DAY,
            CREATED_BY,
            CREATED_DATE,
            UPDATED_BY,
            TERMINAL_ID
        )
        VALUES
        (
            @ITIME_ID,
            @VALTIME,
            @WORKING_DAY,
            @CREATED_BY,
            @CREATED_DATE,
            @UPDATED_BY,
            @TERMINAL_ID
        )
        """;

    public async Task<HashSet<SwipeDataKey>> GetExistingKeysAsync(
        DateTime fromDate,
        CancellationToken cancellationToken)
    {
        await using var connection = DbConnectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = ExistingKeysQuery;
        command.CommandTimeout = 120;

        var fromDateParameter = command.CreateParameter();
        fromDateParameter.ParameterName = "@FromDate";
        fromDateParameter.Value = fromDate.Date;
        command.Parameters.Add(fromDateParameter);

        var keys = new HashSet<SwipeDataKey>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var iTimeId = reader.GetString(reader.GetOrdinal("ITIME_ID"));
            var valTime = ValTimeNormalizer.ToSecondPrecision(reader.GetDateTime(reader.GetOrdinal("VALTIME")));
            keys.Add(new SwipeDataKey(iTimeId, valTime));
        }

        return keys;
    }

    public async Task<int> InsertAsync(
        IReadOnlyList<AtSwipeDataRecord> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return 0;
        }

        await using var connection = DbConnectionFactory.Create(options);
        await connection.OpenAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var inserted = 0;
        var now = DateTime.Now;

        try
        {
            foreach (var row in rows)
            {
                await using var command = connection.CreateCommand();
                command.Transaction = (DbTransaction)transaction;
                command.CommandText = InsertQuery;
                command.CommandTimeout = 120;

                AddParameter(command, "@ITIME_ID", row.ITimeId);
                AddParameter(command, "@VALTIME", row.ValTime);
                AddParameter(command, "@WORKING_DAY", row.WorkingDay);
                AddParameter(command, "@CREATED_BY", "DB_TRANSFER");
                AddParameter(command, "@CREATED_DATE", now);
                AddParameter(command, "@UPDATED_BY", "DB_TRANSFER");
                AddParameter(command, "@TERMINAL_ID", 1);

                inserted += await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return inserted;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
