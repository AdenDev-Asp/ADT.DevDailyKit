using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Serialization.Metadata;

namespace DDKit;

internal static class ConfigPersistence
{
    private static readonly SemaphoreSlim AppSettingsLock = new(1, 1);
    private static readonly SemaphoreSlim EnvFileLock = new(1, 1);

    private static readonly JsonSerializerOptions PrettyJsonOptions = new()
    {
        WriteIndented = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    public static async Task PersistAppSettingsAsync(
        IDDKitAppSettingsSection appSettings,
        string appSettingsPath,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(appSettings);
        if (string.IsNullOrWhiteSpace(appSettingsPath))
            return;

        var flatValues = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        appSettings.CollectValues(flatValues);

        await AppSettingsLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            JsonObject rootObj;
            if (File.Exists(appSettingsPath))
            {
                string existingText = await File.ReadAllTextAsync(appSettingsPath, Encoding.UTF8, ct).ConfigureAwait(false);
                rootObj = JsonNode.Parse(existingText)?.AsObject() ?? new JsonObject();
            }
            else
            {
                EnsureParentDirectory(appSettingsPath);
                rootObj = new JsonObject();
            }

            foreach (var kvp in flatValues)
            {
                SetJsonPathValue(rootObj, kvp.Key, kvp.Value);
            }

            string output = rootObj.ToJsonString(PrettyJsonOptions);
            await File.WriteAllTextAsync(appSettingsPath, output, Encoding.UTF8, ct).ConfigureAwait(false);
        }
        finally
        {
            AppSettingsLock.Release();
        }
    }

    public static async Task PersistEnvAsync(
        IDDKitEnvSection envSection,
        string envFilePath,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(envSection);
        if (string.IsNullOrWhiteSpace(envFilePath))
            return;

        var updates = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        envSection.CollectValues(updates);

        await EnvFileLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            EnsureParentDirectory(envFilePath);

            var lines = File.Exists(envFilePath)
                ? new List<string>(await File.ReadAllLinesAsync(envFilePath, Encoding.UTF8, ct).ConfigureAwait(false))
                : new List<string>();

            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < lines.Count; i++)
            {
                string trimmed = lines[i].Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith("#"))
                    continue;

                string candidate = trimmed.StartsWith("export ", StringComparison.OrdinalIgnoreCase)
                    ? trimmed[7..].TrimStart()
                    : trimmed;

                int eqIndex = candidate.IndexOf('=');
                if (eqIndex <= 0)
                    continue;

                string key = candidate[..eqIndex].Trim();
                if (updates.TryGetValue(key, out string? newVal))
                {
                    lines[i] = FormatEnvLine(key, newVal ?? string.Empty);
                    seenKeys.Add(key);
                }
            }

            foreach (var kvp in updates)
            {
                if (!seenKeys.Contains(kvp.Key))
                {
                    lines.Add(FormatEnvLine(kvp.Key, kvp.Value ?? string.Empty));
                }
            }

            await File.WriteAllLinesAsync(envFilePath, lines, Encoding.UTF8, ct).ConfigureAwait(false);
        }
        finally
        {
            EnvFileLock.Release();
        }
    }

    private static void SetJsonPathValue(JsonObject root, string colonPath, object? value)
    {
        var segments = colonPath.Split(':', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
            return;

        JsonObject current = root;
        for (int i = 0; i < segments.Length - 1; i++)
        {
            string seg = segments[i];
            if (current[seg] is not JsonObject nextObj)
            {
                nextObj = new JsonObject();
                current[seg] = nextObj;
            }
            current = nextObj;
        }

        string leafKey = segments[^1];
        current[leafKey] = value is null ? null : JsonValue.Create(value);
    }

    private static string FormatEnvLine(string key, string value)
    {
        bool needsQuotes = value.Length == 0
            || value.Contains(' ')
            || value.Contains('#')
            || value.Contains('"')
            || value.Contains('\'');

        if (!needsQuotes)
            return $"{key}={value}";

        string escaped = value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        return $"{key}=\"{escaped}\"";
    }

    private static void EnsureParentDirectory(string filePath)
    {
        string? dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }
}