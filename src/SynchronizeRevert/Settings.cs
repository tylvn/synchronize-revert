using System;
using System.IO;
using System.Text.Json;
using MegaCrit.Sts2.Core.Logging;

namespace SynchronizeRevert;

/// <summary>
/// Single source of truth for the selected callback version.
/// Uses the same JSON dictionary format as BaseLib's mod_configs/*.cfg files so that
/// BaseLib's settings dropdown and standalone (no-framework) usage share one file.
/// </summary>
public static class Settings
{
    public const string ModId = "SynchronizeRevert";
    public const string ConfigFileName = "SynchronizeRevert.cfg";
    public const string ConfigKey = "CallbackVersion";

    private static readonly object Gate = new object();
    private static CallbackVersion _current = CallbackVersion.V0_110;
    private static DateTime _lastWriteUtc = DateTime.MinValue;
    private static bool _initialized;

    public static string ConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SlayTheSpire2",
        "mod_configs",
        ConfigFileName);

    /// <summary>
    /// Returns the currently selected version, refreshing from disk when the file changed.
    /// </summary>
    public static CallbackVersion Current
    {
        get
        {
            Reload(force: false);
            return _current;
        }
    }

    public static void Reload(bool force)
    {
        lock (Gate)
        {
            string path = ConfigPath;
            try
            {
                DateTime writeUtc = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
                if (!force && _initialized && writeUtc == _lastWriteUtc)
                {
                    return;
                }

                _initialized = true;
                _lastWriteUtc = writeUtc;
                if (!File.Exists(path))
                {
                    if (force)
                    {
                        WriteCurrent(_current);
                    }
                    return;
                }

                string json = File.ReadAllText(path);
                using JsonDocument doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return;
                }

                foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
                {
                    if (!string.Equals(prop.Name, ConfigKey, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (prop.Value.ValueKind == JsonValueKind.String)
                    {
                        _current = Parse(prop.Value.GetString());
                    }
                    else if (prop.Value.TryGetInt32(out int numeric))
                    {
                        _current = numeric switch
                        {
                            1 => CallbackVersion.V0_104,
                            2 => CallbackVersion.Vanilla,
                            _ => CallbackVersion.V0_110,
                        };
                    }
                    break;
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"[SynchronizeRevert] Could not read config '{path}': {ex.GetType().Name}: {ex.Message}", 2);
            }
        }
    }

    public static void Set(CallbackVersion version)
    {
        lock (Gate)
        {
            _initialized = true;
            _current = version;
            WriteCurrent(version);
        }
    }

    private static void WriteCurrent(CallbackVersion version)
    {
        try
        {
            string path = ConfigPath;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string text = "{\n  \"" + ConfigKey + "\": \"" + version + "\"\n}\n";
            File.WriteAllText(path, text);
            _lastWriteUtc = File.GetLastWriteTimeUtc(path);
        }
        catch (Exception ex)
        {
            Log.Warn($"[SynchronizeRevert] Could not write config: {ex.GetType().Name}: {ex.Message}", 2);
        }
    }

    private static CallbackVersion Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return CallbackVersion.V0_110;
        }

        string s = raw.Trim().TrimStart('v', 'V').Replace(" ", "").Replace("-", "_");
        if (s.Contains("V0_110") || s.Contains("0_110") || s == "0" || s.Contains("PRE_NERF") || s.Contains("2_3"))
        {
            return CallbackVersion.V0_110;
        }

        if (s.Contains("V0_104") || s.Contains("0_104") || s == "1" || s.Contains("EXHAUST"))
        {
            return CallbackVersion.V0_104;
        }

        if (s.Contains("VANILLA") || s.Contains("CURRENT") || s.Contains("0_111") || s == "2")
        {
            return CallbackVersion.Vanilla;
        }

        return CallbackVersion.V0_110;
    }

    /// <summary>
    /// Focus gained per unique Orb for the selected version.
    /// </summary>
    public static decimal FocusPerOrb(bool upgraded, CallbackVersion version)
    {
        return version switch
        {
            CallbackVersion.V0_104 => 2m,
            CallbackVersion.Vanilla => upgraded ? 2m : 1m,
            _ => upgraded ? 3m : 2m,
        };
    }

    /// <summary>
    /// Focus per unique Orb of the un-upgraded canonical card (used by CanonicalVars).
    /// </summary>
    public static decimal BaseFocusPerOrb(CallbackVersion version)
    {
        return FocusPerOrb(upgraded: false, version);
    }

    /// <summary>
    /// Only the v0.104 callback version has Exhaust on the base card (removed on upgrade).
    /// </summary>
    public static bool HasExhaust(bool upgraded, CallbackVersion version)
    {
        return version == CallbackVersion.V0_104 && !upgraded;
    }
}
