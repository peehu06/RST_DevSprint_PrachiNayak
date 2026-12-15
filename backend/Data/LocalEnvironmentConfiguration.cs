using Microsoft.Extensions.Configuration;

namespace ExamSphere.Api.Data;

public static class LocalEnvironmentConfiguration
{
    public static Dictionary<string, string?> Read(string contentRoot)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var path = Path.Combine(contentRoot, ".env.local");
        if (!File.Exists(path)) return values;

        foreach (var line in File.ReadLines(path))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;

            var separator = trimmed.IndexOf('=');
            if (separator <= 0) continue;

            var key = NormalizeKey(trimmed[..separator].Trim());
            var value = trimmed[(separator + 1)..].Trim();
            if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
            {
                value = value[1..^1];
            }

            if (key.Length > 0) values[key] = value;
        }

        return values;
    }

    public static string NormalizeKey(string key) => key.Replace("__", ConfigurationPath.KeyDelimiter, StringComparison.Ordinal);

    public static void Load(ConfigurationManager configuration, string contentRoot)
    {
        var values = Read(contentRoot);
        if (values.Count == 0) return;

        configuration.AddInMemoryCollection(values);
        configuration.AddEnvironmentVariables();
    }
}
