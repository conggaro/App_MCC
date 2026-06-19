namespace DbTransferTool.Configuration;

public sealed class DatabaseEndpointOptions
{
    public string Provider { get; init; } = string.Empty;

    public string ConnectionString { get; init; } = string.Empty;

    public string? PreviewQuery { get; init; }

    public NetworkCheckOptions? NetworkCheck { get; init; }

    public void Validate(string sectionName, bool requirePreviewQuery = false)
    {
        if (string.IsNullOrWhiteSpace(Provider))
        {
            throw new InvalidOperationException($"{sectionName}: Provider is required.");
        }

        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new InvalidOperationException($"{sectionName}: ConnectionString is required.");
        }

        if (requirePreviewQuery && string.IsNullOrWhiteSpace(PreviewQuery))
        {
            throw new InvalidOperationException($"{sectionName}: PreviewQuery is required.");
        }
    }
}
