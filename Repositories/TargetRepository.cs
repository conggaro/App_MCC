using DbTransferTool.Configuration;

namespace DbTransferTool.Repositories;

public sealed class TargetRepository(DatabaseEndpointOptions options)
{
    public Task InsertAsync(IEnumerable<IReadOnlyDictionary<string, object?>> mappedRows, CancellationToken cancellationToken)
    {
        // Pending business mapping: implement batch insert/upsert here after source data is approved.
        _ = options;
        _ = mappedRows;
        _ = cancellationToken;

        throw new NotImplementedException("Target insert is intentionally deferred until business mapping is approved.");
    }
}
