using System.Configuration;

namespace OMTplay;

/// <summary>
/// Short event log in %LocalAppData%\OMTplay\omtplay.log: start, connections, signal lost/back,
/// audio device, errors. No periodic entries (those are in video-stats.log). Below ~1 MB, one old file.
/// </summary>
internal static class AppLog
{
    public static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OMTplay");
    private static readonly object Sync = new();
    private static string _lastError = "";

    public static void Write(string line) => Append("omtplay.log", line);

    /// <summary>The same error over and over (a loop that keeps trying) is written once.</summary>
    public static void Error(string where, Exception ex)
    {
        string text = $"{where}: {ex.GetType().Name}: {ex.Message}";
        lock (Sync)
        {
            if (text == _lastError) return;
            _lastError = text;
        }
        Write("ERROR " + text);
    }

    public static void Append(string file, string line)
    {
        try
        {
            string path = Path.Combine(Folder, file);
            lock (Sync)
            {
                Directory.CreateDirectory(Folder);
                var info = new FileInfo(path);
                if (info.Exists && info.Length > 1_000_000) File.Move(path, path + ".old", true);
                File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
            }
        }
        catch { /* a log that cannot be written must never stop the player */ }
    }
}

/// <summary>User settings: taken over from the previous version, and a damaged file does not stop the start.</summary>
internal static class SettingsStore
{
    /// <summary>
    /// Windows keeps user.config in one folder per program version. Without Upgrade() every update
    /// started with empty settings (API off, no password, no automatic start).
    /// </summary>
    public static void Load()
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var settings = Properties.Settings.Default;
                if (!settings.SettingsUpgraded)
                {
                    settings.Upgrade();
                    if (!settings.SettingsUpgraded) ImportFromOmtplay(settings);
                    settings.SettingsUpgraded = true;
                    settings.Save();
                }
                return;
            }
            catch (ConfigurationErrorsException ex)
            {
                // e.g. power lost while saving: put the file aside, start with the defaults
                AppLog.Error("Settings", ex);
                string? file = ex.Filename ?? (ex.InnerException as ConfigurationErrorsException)?.Filename;
                try { if (!string.IsNullOrEmpty(file) && File.Exists(file)) File.Move(file, file + ".damaged", true); }
                catch (Exception move) { AppLog.Error("Settings", move); }
                try { Properties.Settings.Default.Reload(); } catch (ConfigurationErrorsException) { }
            }
        }
    }

    // Up to 1.1.0.9 the program was OMTplay.exe. The folder of user.config contains the program name,
    // so Upgrade() does not find those settings: the newest file is read here, once.
    private static void ImportFromOmtplay(Properties.Settings settings)
    {
        try
        {
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Peter_Aellig___Nicos_Mana");
            if (!Directory.Exists(root)) return;
            var file = new DirectoryInfo(root).GetDirectories("OMTplay_Url_*")
                .SelectMany(d => d.GetFiles("user.config", SearchOption.AllDirectories)).MaxBy(f => f.LastWriteTimeUtc);
            if (file == null) return;
            foreach (var entry in System.Xml.Linq.XDocument.Load(file.FullName).Descendants("setting"))
            {
                var property = settings.Properties[(string?)entry.Attribute("name") ?? ""];
                string? value = (string?)entry.Element("value");
                if (property == null || value == null) continue;
                settings[property.Name] = System.ComponentModel.TypeDescriptor.GetConverter(property.PropertyType).ConvertFromInvariantString(value);
            }
            AppLog.Write("settings taken over from " + file.FullName);
        }
        catch (Exception ex) { AppLog.Error("Settings of OMTplay", ex); }
    }

    public static void Save()
    {
        try { Properties.Settings.Default.Save(); }
        catch (Exception ex) { AppLog.Error("Settings", ex); }
    }
}
