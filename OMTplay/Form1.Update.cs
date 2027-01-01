using System.Diagnostics;
using System.Text.Json;

namespace OMTplay;

public partial class Form1
{
    private const string UpdateFeed = "https://fastvideo.ch/updates/omt-player/windows/update.json";
    private Process? _updater;
    private bool _closingPlayer;
    private string _normalVersionText = "";

    // The shared helper owns the floating window, download and SHA-256 check.
    private async void StartUpdateCheck()
    {
        if (_closingPlayer || _isFullscreen || _autoConnectPending || _executingApi ||
            _updater != null || IsDisposed || !Visible) return;
        string exe = Path.Combine(AppContext.BaseDirectory, "fastvideo-update.exe");
        if (!File.Exists(exe)) return;
        var start = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true,
            WorkingDirectory = AppContext.BaseDirectory
        };
        foreach (string arg in new[]
        {
            "-program", "omt-player", "-name", AppTitle,
            "-version", Application.ProductVersion.Split('+')[0],
            "-file", UpdateFeed, "-icon", Environment.ProcessPath!,
            "-config", Path.Combine(AppLog.Folder, "update.json"),
            "-note", "Installing the update will close the player and interrupt video and audio."
        }) start.ArgumentList.Add(arg);

        using var helper = new Process { StartInfo = start };
        try
        {
            if (!helper.Start()) return;
            _updater = helper;
            while (await helper.StandardOutput.ReadLineAsync() is string line)
            {
                if (_updater != helper || _closingPlayer || IsDisposed) break;
                if (!line.StartsWith("Update=", StringComparison.Ordinal)) continue;
                using var doc = JsonDocument.Parse(line.AsMemory(7));
                var state = doc.RootElement;
                if (state.GetProperty("phase").GetString() == "leaving")
                {
                    Close();
                    return;
                }
                SetUpdateLabel(state.GetProperty("available").GetBoolean()
                    ? state.GetProperty("version").GetString() : null);
            }
        }
        catch (Exception ex) { if (!_closingPlayer) AppLog.Error("Update check", ex); }
        finally
        {
            if (_updater == helper) StopUpdateCheck();
        }
    }

    private void SetUpdateLabel(string? version)
    {
        if (_closingPlayer || IsDisposed) return;
        bool available = !string.IsNullOrEmpty(version);
        _lblVersion.Text = available ? $"↑ Update {version}" : _normalVersionText;
        _lblVersion.Cursor = available ? Cursors.Hand : Cursors.Default;
        _sourceTip.SetToolTip(_lblVersion, available ? "Show the available update" : "");
    }

    private void ShowUpdate(object? sender, EventArgs args)
    {
        if (_isFullscreen || _closingPlayer || _updater == null) return;
        try { _updater.StandardInput.WriteLine("show"); }
        catch (Exception ex) { AppLog.Error("Show update", ex); }
    }

    private void StopUpdateCheck()
    {
        var helper = _updater;
        _updater = null;
        if (helper == null) return;
        // Closing stdin also dismisses a visible update window.
        try { helper.StandardInput.Close(); }
        catch (Exception ex) { AppLog.Error("Stop update", ex); }
        SetUpdateLabel(null);
    }
}
