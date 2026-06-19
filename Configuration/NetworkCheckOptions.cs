namespace DbTransferTool.Configuration;

public sealed class NetworkCheckOptions
{
    public bool Enabled { get; init; } = true;

    public string Host { get; init; } = string.Empty;

    public int Port { get; init; }

    public int TimeoutSeconds { get; init; } = 5;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host) && Port > 0;
}
