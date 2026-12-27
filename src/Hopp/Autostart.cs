using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using Microsoft.Win32;

namespace Hopp;

/// <summary>Start with Windows through the user's Run key. The entry itself is the setting.</summary>
internal sealed class Autostart(string name, string exe, Action removeOldTask, Log log, string key = Autostart.RunKey)
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public bool IsOn
    {
        get
        {
            try
            {
                using var run = Registry.CurrentUser.OpenSubKey(key);
                return run?.GetValue(name) is not null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
            {
                log.Write(Language.Text($"Autostart nicht lesbar: {e.Message}", $"Start with Windows not readable: {e.Message}"));
                return false;
            }
        }
    }

    public void Set(bool on)
    {
        try
        {
            using var run = Registry.CurrentUser.CreateSubKey(key);
            if (on) run.SetValue(name, $"\"{exe}\"");
            else run.DeleteValue(name, false);
            removeOldTask();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException or Win32Exception)
        {
            log.Write(Language.Text($"Autostart nicht geändert: {e.Message}", $"Start with Windows not changed: {e.Message}"));
        }
    }

    /// <summary>Earlier versions started through a scheduled task of the same name. If it is missing, nothing happens.</summary>
    public static void RemoveTask(string name)
    {
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"))
        {
            ArgumentList = { "/delete", "/f", "/tn", name },
            CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        })!;
        process.WaitForExit(5000);
    }
}
