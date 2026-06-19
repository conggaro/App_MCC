namespace DbTransferTool.Configuration;

public sealed class AppSettings
{
    public DatabaseEndpointOptions SourceDb { get; init; } = new();

    public DatabaseEndpointOptions TargetDb { get; init; } = new();
}
