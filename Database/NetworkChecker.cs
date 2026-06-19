using System.Net.NetworkInformation;
using System.Net.Sockets;
using DbTransferTool.Configuration;

namespace DbTransferTool.Database;

public sealed class NetworkChecker
{
    public async Task CheckAsync(string name, NetworkCheckOptions? options, CancellationToken cancellationToken)
    {
        if (options is { Enabled: false })
        {
            Console.WriteLine($"[{name}] Network reference check disabled by config.");
            return;
        }

        if (options is not { IsConfigured: true })
        {
            Console.WriteLine($"[{name}] Network reference check skipped. Configure NetworkCheck.Host and NetworkCheck.Port to enable it.");
            return;
        }

        var timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds));

        Console.WriteLine($"[{name}] Network reference check target: {options.Host}:{options.Port}");
        Console.WriteLine($"[{name}] This check is informational only. The app will still try to connect to SQL Server.");
        PrintManualCommands(options);

        await CheckPingAsync(name, options, timeout);
        await CheckTcpPortAsync(name, options, timeout, cancellationToken);
    }

    private static void PrintManualCommands(NetworkCheckOptions options)
    {
        Console.WriteLine($"[{nameof(NetworkCheckOptions)}] Windows ping: ping {options.Host}");
        Console.WriteLine($"[{nameof(NetworkCheckOptions)}] Windows port: Test-NetConnection {options.Host} -Port {options.Port}");
        Console.WriteLine($"[{nameof(NetworkCheckOptions)}] Linux ping: ping -c 4 {options.Host}");
        Console.WriteLine($"[{nameof(NetworkCheckOptions)}] Linux port: nc -vz {options.Host} {options.Port}");
    }

    private static async Task CheckPingAsync(string name, NetworkCheckOptions options, TimeSpan timeout)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(options.Host, (int)timeout.TotalMilliseconds);

            Console.WriteLine(reply.Status == IPStatus.Success
                ? $"[{name}] Ping successful: {reply.RoundtripTime} ms."
                : $"[{name}] Ping failed: {reply.Status}.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{name}] Ping failed: {ex.Message}");
        }
    }

    private static async Task CheckTcpPortAsync(
        string name,
        NetworkCheckOptions options,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        try
        {
            using var client = new TcpClient();
            var connectTask = client.ConnectAsync(options.Host, options.Port, cancellationToken).AsTask();
            var timeoutTask = Task.Delay(timeout, cancellationToken);

            var completedTask = await Task.WhenAny(connectTask, timeoutTask);
            if (completedTask != connectTask)
            {
                Console.WriteLine($"[{name}] TCP port check failed: timeout after {timeout.TotalSeconds:0} seconds.");
                return;
            }

            await connectTask;
            Console.WriteLine($"[{name}] TCP port check successful: {options.Host}:{options.Port} is reachable.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{name}] TCP port check failed: {ex.Message}");
        }
    }
}
