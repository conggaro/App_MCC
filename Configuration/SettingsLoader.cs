using System.Reflection;
using System.Text.Json;

namespace DbTransferTool.Configuration;

public static class SettingsLoader
{
    public const string DefaultEmbeddedConfigName = "appsettings.Production.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static AppSettings Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Configuration file not found: {path}", path);
        }

        return Parse(File.ReadAllText(path));
    }

    public static AppSettings LoadEmbedded(string resourceName = DefaultEmbeddedConfigName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(
                $"Embedded configuration not found: {resourceName}. Available: {string.Join(", ", assembly.GetManifestResourceNames())}",
                resourceName);

        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    private static AppSettings Parse(string json)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions)
            ?? throw new InvalidOperationException("Unable to read configuration.");

        settings.SourceDb.Validate(nameof(settings.SourceDb));

        return settings;
    }
}
