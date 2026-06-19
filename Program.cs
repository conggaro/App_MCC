using DbTransferTool.Configuration;
using DbTransferTool.Services;

try
{
    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cts.Cancel();
    };

    var configPath = args.Length > 0 ? args[0] : "appsettings.json";
    var settings = SettingsLoader.Load(configPath);

    var service = new TransferPreviewService(settings);
    await service.RunAsync(cts.Token);

    return 0;
}
catch (OperationCanceledException)
{
    Console.WriteLine("Operation canceled.");
    return 2;
}
catch (Exception ex)
{
    Console.Error.WriteLine("Application failed.");
    Console.Error.WriteLine(ex.Message);
    return 1;
}
