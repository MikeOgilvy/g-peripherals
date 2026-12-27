using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace GHelper.Linux.Helpers;

/// <summary>
/// AOT-compatible JSON serialization context for config.
/// We use Dictionary&lt;string, JsonElement&gt; instead of Dictionary&lt;string, object&gt;
/// because AOT source generators cannot resolve polymorphic 'object' values at compile time.
/// JsonElement is a self-describing value type that serializes/deserializes without reflection.
/// Lenient read options (trailing commas, comments) so a hand-edited config
/// doesn't lose all settings over a stray comma.
/// </summary>
[JsonSerializable(typeof(Dictionary<string, JsonElement>))]
[JsonSourceGenerationOptions(WriteIndented = true,
    AllowTrailingCommas = true,
    ReadCommentHandling = JsonCommentHandling.Skip)]
internal partial class ConfigJsonContext : JsonSerializerContext { }

/// <summary>
/// Linux port of G-Helper's AppConfig.cs.
/// Stores configuration in ~/.config/g-peripherals/config.json (XDG-compliant).
/// 
/// Key differences from Windows version:
///   - Uses XDG config dir instead of %APPDATA%
///   - Model detection via DMI sysfs instead of WMI
///   - No WMI or Registry access
///   - Same JSON format for config portability
///   - Uses JsonElement storage for Native AOT compatibility
/// </summary>
public static class AppConfig
{
    // ConfigDir/ConfigFile/BackupFile are intentionally NOT readonly so the
    // C# test harness can redirect them at runtime via ResetForTest(...).
    // In production they are written once at static-ctor time and never
    // mutated again.
    private static string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".config", "g-peripherals");

    private static string ConfigFile = Path.Combine(ConfigDir, "config.json");
    private static string BackupFile = ConfigFile + ".bak";

    /// <summary>
    /// Reset all in-memory state and redirect on-disk storage to a fresh
    /// directory. Used by the C# scenario test harness so each test starts
    /// with a clean config without forking a new process. No-op outside
    /// tests - production code never calls this.
    /// </summary>
    internal static void ResetForTest(string newConfigDir)
    {
        lock (_lock)
        {
            _writeTimer?.Stop();
            _config.Clear();
            _lastWrite = 0;

            ConfigDir = newConfigDir;
            ConfigFile = Path.Combine(newConfigDir, "config.json");
            BackupFile = ConfigFile + ".bak";
            Directory.CreateDirectory(ConfigDir);
            IsNewInstall = !File.Exists(ConfigFile);

            if (File.Exists(ConfigFile))
            {
                try
                {
                    string text = File.ReadAllText(ConfigFile);
                    _config = JsonSerializer.Deserialize(text, ConfigJsonContext.Default.DictionaryStringJsonElement)
                        ?? new Dictionary<string, JsonElement>();
                }
                catch
                {
                    _config = new Dictionary<string, JsonElement>();
                }
            }
        }
    }

    private static Dictionary<string, JsonElement> _config = new();
    private static readonly object _lock = new();
    // Guards the config file itself, not _config. Never taken with _lock held.
    private static readonly object _writeLock = new();
    private static System.Timers.Timer? _writeTimer;
    private static long _lastWrite;


    /// <summary>
    /// Get the app version from assembly metadata (set by .csproj &lt;Version&gt; or CI).
    /// Returns "1.0.0" as fallback if metadata is unavailable.
    /// </summary>
    public static string AppVersion
    {
        get
        {
            var attr = typeof(AppConfig).Assembly
                .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>();
            // Strip commit hash if present (e.g., "1.0.7+abc123" → "1.0.7")
            var version = attr?.InformationalVersion?.Split('+')[0] ?? "1.0.0";
            return version;
        }
    }

    static AppConfig()
    {
        Directory.CreateDirectory(ConfigDir);

        if (File.Exists(ConfigFile))
        {
            try
            {
                string text = File.ReadAllText(ConfigFile);
                _config = JsonSerializer.Deserialize(text, ConfigJsonContext.Default.DictionaryStringJsonElement)
                    ?? new Dictionary<string, JsonElement>();
            }
            catch (Exception ex)
            {
                Logger.WriteLine($"Broken config: {ex.Message}");
                if (!TryRecoverConfig(ConfigFile))
                    TryLoadBackup();
            }
        }
        else
        {
            IsNewInstall = true;
            Init();
        }

        // Debounced write timer (2 second delay like original)
        _writeTimer = new System.Timers.Timer(2000);
        _writeTimer.Elapsed += (_, _) => FlushConfig();
        _writeTimer.AutoReset = false;
    }

    // Core Get/Set

    public static int Get(string name, int empty = -1)
    {
        lock (_lock)
        {
            if (_config.TryGetValue(name, out var je))
            {
                if (je.ValueKind == JsonValueKind.Number && je.TryGetInt32(out int intVal))
                    return intVal;
                if (je.ValueKind == JsonValueKind.String && int.TryParse(je.GetString(), out intVal))
                    return intVal;
                if (je.ValueKind == JsonValueKind.True)
                    return 1;
                if (je.ValueKind == JsonValueKind.False)
                    return 0;
            }
            return empty;
        }
    }

    public static bool Is(string name)
    {
        return Get(name) == 1;
    }

    public static bool IsNotFalse(string name)
    {
        return Get(name) != 0;
    }

    public static string? GetString(string name, string? empty = null)
    {
        lock (_lock)
        {
            if (_config.TryGetValue(name, out var je))
            {
                if (je.ValueKind == JsonValueKind.String)
                    return je.GetString();
                // For numbers/bools, return their string representation
                if (je.ValueKind != JsonValueKind.Null && je.ValueKind != JsonValueKind.Undefined)
                    return je.ToString();
            }
            return empty;
        }
    }

    public static bool Exists(string name)
    {
        lock (_lock)
        {
            return _config.ContainsKey(name);
        }
    }

    public static void Set(string name, int value)
    {
        lock (_lock)
        {
            // Create a JsonElement from an int by parsing its string representation
            _config[name] = JsonDocument.Parse(value.ToString()).RootElement.Clone();
        }
        ScheduleWrite();
    }

    public static void Set(string name, string value)
    {
        lock (_lock)
        {
            // Create a JsonElement from a string by JSON-encoding it
            _config[name] = JsonDocument.Parse($"\"{EscapeJsonString(value)}\"").RootElement.Clone();
        }
        ScheduleWrite();
    }

    /// <summary>Stores colors as a comma list of ARGB hex values.</summary>
    public static void Set(string name, System.Drawing.Color[] colors) =>
        Set(name, string.Join(",", colors.Select(c => c.ToArgb().ToString("x8"))));

    /// <summary>The stored colors, filled up to <paramref name="count"/> with <paramref name="fill"/>.</summary>
    public static System.Drawing.Color[] GetColors(string name, int count, System.Drawing.Color fill)
    {
        var colors = Enumerable.Repeat(fill, count).ToArray();
        string[] stored = GetString(name)?.Split(',') ?? [];
        for (int i = 0; i < count && i < stored.Length; i++)
            if (int.TryParse(stored[i], System.Globalization.NumberStyles.HexNumber, null, out int argb))
                colors[i] = System.Drawing.Color.FromArgb(argb);
        return colors;
    }

    public static void Remove(string name)
    {
        lock (_lock)
        {
            _config.Remove(name);
        }
        ScheduleWrite();
    }

    /// <summary>Store a dictionary as a JSON sub-object. AOT-safe (no reflection).</summary>
    public static void SetObject(string name, Dictionary<string, object> value)
    {
        using var ms = new System.IO.MemoryStream();
        using (var w = new System.Text.Json.Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            foreach (var kv in value)
            {
                w.WritePropertyName(kv.Key);
                switch (kv.Value)
                {
                    case int i:
                        w.WriteNumberValue(i);
                        break;
                    case bool b:
                        w.WriteBooleanValue(b);
                        break;
                    case string s:
                        w.WriteStringValue(s);
                        break;
                    case List<int> li:
                        w.WriteStartArray();
                        foreach (int v in li)
                            w.WriteNumberValue(v);
                        w.WriteEndArray();
                        break;
                    case List<string> ls:
                        w.WriteStartArray();
                        foreach (string v in ls)
                            w.WriteStringValue(v);
                        w.WriteEndArray();
                        break;
                    default:
                        w.WriteNullValue();
                        break;
                }
            }
            w.WriteEndObject();
        }
        string json = System.Text.Encoding.UTF8.GetString(ms.ToArray());
        lock (_lock)
        {
            _config[name] = JsonDocument.Parse(json).RootElement.Clone();
        }
        ScheduleWrite();
    }

    /// <summary>Read a JSON sub-object. Returns null if the key is missing or not an object.</summary>
    public static Dictionary<string, object>? GetObject(string name)
    {
        lock (_lock)
        {
            if (!_config.TryGetValue(name, out var je) || je.ValueKind != JsonValueKind.Object)
                return null;
            var dict = new Dictionary<string, object>();
            foreach (var prop in je.EnumerateObject())
                dict[prop.Name] = prop.Value.Clone();
            return dict;
        }
    }

    private static string EscapeJsonString(string s)
    {
        return s.Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");
    }

    /// <summary>True on the first start, when there was no config file yet.</summary>
    public static bool IsNewInstall { get; private set; }

    private static void Init()
    {
        _config = new Dictionary<string, JsonElement>();
        // Set default performance mode
        Set("performance_mode", 0);
        // New installs use Blobmoji icons; existing configs keep their set or the Noto default.
        if (IsNewInstall)
            Set("icon_set", "blobmoji");
        // Force immediate write for initial config
        FlushConfig();
    }

    // Matches "key": value pairs where value is a string, number, bool or null.
    // Used to salvage settings from a truncated/corrupted config file.
    private static readonly Regex KeyValueRegex = new(
        @"""((?:\\.|[^""\\])*)""\s*:\s*(""(?:\\.|[^""\\])*""|-?\d+(?:\.\d+)?|true|false|null)");

    /// <summary>
    /// Last-resort recovery for a corrupted config: extract all simple
    /// key-value pairs via regex, rebuild a valid JSON object and parse that.
    /// Returns false if nothing could be salvaged.
    /// </summary>
    private static bool TryRecoverConfig(string path)
    {
        if (!File.Exists(path))
            return false;
        try
        {
            var pairs = new Dictionary<string, string>();
            foreach (Match m in KeyValueRegex.Matches(File.ReadAllText(path)))
                pairs["\"" + m.Groups[1].Value + "\""] = m.Groups[2].Value;

            if (pairs.Count == 0)
                return false;

            string rebuilt = "{" + string.Join(",", pairs.Select(p => p.Key + ":" + p.Value)) + "}";
            _config = JsonSerializer.Deserialize(rebuilt, ConfigJsonContext.Default.DictionaryStringJsonElement)
                ?? new Dictionary<string, JsonElement>();
            Logger.WriteLine($"Recovered {pairs.Count} values from broken config {path}");
            return true;
        }
        catch (Exception ex)
        {
            Logger.WriteLine($"Config recovery failed {path}: {ex.Message}");
            return false;
        }
    }

    private static void TryLoadBackup()
    {
        try
        {
            if (File.Exists(BackupFile))
            {
                string text = File.ReadAllText(BackupFile);
                _config = JsonSerializer.Deserialize(text, ConfigJsonContext.Default.DictionaryStringJsonElement)
                    ?? new Dictionary<string, JsonElement>();
                Logger.WriteLine("Loaded config from backup");
            }
            else
            {
                Init();
            }
        }
        catch (Exception ex)
        {
            Logger.WriteLine($"Broken backup config: {ex.Message}");
            Init();
        }
    }

    /// <summary>Force immediate config write to disk (bypasses 2-second debounce timer).</summary>
    public static void Flush() => FlushConfig();

    private static void ScheduleWrite()
    {
        _writeTimer?.Stop();
        _writeTimer?.Start();
    }

    private static void FlushConfig()
    {
        try
        {
            string json;
            lock (_lock)
            {
                json = JsonSerializer.Serialize(_config, ConfigJsonContext.Default.DictionaryStringJsonElement);
            }

            // Write to a sibling temp file then rename. A crash or power loss
            // mid-write leaves the old config intact instead of a truncated one.
            // Serialised because the debounce timer and Flush() can land here
            // together and would otherwise share the one temp path.
            var tmpFile = ConfigFile + ".tmp";
            lock (_writeLock)
            {
                try
                {
                    File.WriteAllText(tmpFile, json);
                    File.Move(tmpFile, ConfigFile, true);
                }
                catch
                {
                    try
                    { File.Delete(tmpFile); }
                    catch { }
                    throw;
                }
            }

            _lastWrite = DateTimeOffset.Now.ToUnixTimeMilliseconds();

            // Create backup after successful write
            Task.Run(async () =>
            {
                await Task.Delay(5000);
                if (Math.Abs(DateTimeOffset.Now.ToUnixTimeMilliseconds() - _lastWrite) < 4000)
                    return;

                try
                {
                    var text = File.ReadAllText(ConfigFile);
                    if (!string.IsNullOrWhiteSpace(text) && text.StartsWith("{") && text.TrimEnd().EndsWith("}"))
                        File.Copy(ConfigFile, BackupFile, true);
                }
                catch { }
            });
        }
        catch (Exception ex)
        {
            Logger.WriteLine($"Config write failed: {ex.Message}");
        }
    }
}
