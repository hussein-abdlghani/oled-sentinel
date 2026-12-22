using System.Text.Json;
using OledSentinel.Core.Animation;

namespace OledSentinel.Core.Configuration;

public enum LoadStatus
{
    FirstRun,
    Loaded,
    Repaired,

    /// <summary>The file was unusable. Defaults are returned and setup must be confirmed again.</summary>
    Reset,
}

public sealed record LoadResult(Settings Settings, LoadStatus Status, string? Message = null);

/// <summary>Reads and atomically writes settings.json in the given directory.</summary>
public sealed class SettingsStore(string directory)
{
    public const int MaxBackups = 3;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public string FilePath { get; } = Path.Combine(directory, "settings.json");

    public LoadResult Load()
    {
        string text;
        try
        {
            if (!File.Exists(FilePath))
            {
                return new(new Settings(), LoadStatus.FirstRun);
            }

            text = File.ReadAllText(FilePath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(new Settings(), LoadStatus.Reset, $"Settings could not be read: {e.Message}");
        }

        try
        {
            Settings loaded = JsonSerializer.Deserialize<Settings>(text, Json) ?? throw new JsonException("Empty document.");
            if (loaded.SchemaVersion > Settings.CurrentSchema)
            {
                BackUp();
                return new(new Settings(), LoadStatus.Reset,
                    "Settings were written by a newer version. A backup was kept; please review your choices.");
            }

            Settings normalized = SettingsValidator.AdoptNewAnimations(SettingsValidator.Normalize(loaded, out bool changed));
            return changed
                ? new(normalized, LoadStatus.Repaired, "Some saved settings were invalid and have been corrected.")
                : new(normalized, LoadStatus.Loaded);
        }
        catch (JsonException)
        {
            BackUp();
            return new(new Settings(), LoadStatus.Reset,
                "The settings file was damaged. A backup was kept; please review your choices.");
        }
    }

    /// <summary>Writes to a temporary sibling first so an interrupted save never truncates the real file.</summary>
    /// <exception cref="IOException">The destination cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The destination cannot be written.</exception>
    public void Save(Settings settings)
    {
        Directory.CreateDirectory(directory);
        string temporary = FilePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings with
        {
            SchemaVersion = Settings.CurrentSchema,
            KnownAnimations = EffectCatalog.All.Count,
        }, Json));
        File.Move(temporary, FilePath, overwrite: true);
    }

    private void BackUp()
    {
        try
        {
            string stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture);
            File.Copy(FilePath, Path.Combine(directory, $"settings.backup-{stamp}.json"), overwrite: true);
            foreach (string old in Directory.GetFiles(directory, "settings.backup-*.json")
                         .OrderByDescending(f => f, StringComparer.Ordinal).Skip(MaxBackups))
            {
                File.Delete(old);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A failed backup must not prevent the app from starting with safe defaults.
        }
    }
}
