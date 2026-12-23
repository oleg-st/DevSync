using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace DevSync;

public static class DotEnv
{
    public const string LocalVariable = "DEVSYNC_LOCAL";
    public const string HostVariable = "DEVSYNC_HOST";
    public const string UserVariable = "DEVSYNC_USER";
    public const string RemoteVariable = "DEVSYNC_REMOTE";

    private static readonly HashSet<string> KnownVariables =
    [
        LocalVariable,
        HostVariable,
        UserVariable,
        RemoteVariable
    ];

    private static readonly Regex LineRegex = new(
        @"^(?:export\s+)?([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*)$",
        RegexOptions.Compiled);

    public static Dictionary<string, string> LoadFromDirectory(string directory)
    {
        var values = new Dictionary<string, string>();
        var envPath = Path.Combine(directory, ".env");
        if (!File.Exists(envPath))
        {
            return values;
        }

        foreach (var line in File.ReadAllLines(envPath))
        {
            var trimmedLine = line.Trim();
            if (trimmedLine.Length == 0 || trimmedLine.StartsWith('#'))
            {
                continue;
            }

            var match = LineRegex.Match(trimmedLine);
            if (!match.Success)
            {
                continue;
            }

            var key = match.Groups[1].Value;
            if (!KnownVariables.Contains(key))
            {
                continue;
            }

            var value = Unquote(match.Groups[2].Value.Trim());
            if (!string.IsNullOrWhiteSpace(value))
            {
                values[key] = value;
            }
        }

        return values;
    }

    public static string? GetValue(string name, IReadOnlyDictionary<string, string> fileValues) =>
        fileValues.TryGetValue(name, out var value) ? value : null;

    private static string Unquote(string value)
    {
        if (value.Length >= 2)
        {
            var first = value[0];
            var last = value[^1];
            if ((first == '"' && last == '"') || (first == '\'' && last == '\''))
            {
                return value[1..^1];
            }
        }

        return value;
    }
}
