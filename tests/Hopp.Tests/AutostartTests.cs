using Microsoft.Win32;

namespace Hopp.Tests;

public sealed class AutostartTests : IDisposable
{
    private readonly string _key = @"Software\HoppTests-" + Guid.NewGuid().ToString("N");
    private readonly TempFolder _folder = new();
    private int _tasksRemoved;

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_key, false);
        _folder.Dispose();
    }

    private Autostart Create(string? key = null, Action? removeTask = null) =>
        new("Hopp", @"C:\Mein Ordner\Hopp.exe", removeTask ?? (() => _tasksRemoved++), new Log(_folder.File("log.txt")), key ?? _key);

    [Fact]
    public void Is_off_until_turned_on_and_can_be_turned_off()
    {
        var autostart = Create();
        Assert.False(autostart.IsOn);

        autostart.Set(true);
        Assert.True(autostart.IsOn);
        using (var run = Registry.CurrentUser.OpenSubKey(_key))
            Assert.Equal("\"C:\\Mein Ordner\\Hopp.exe\"", run!.GetValue("Hopp"));

        autostart.Set(false);
        autostart.Set(false); // schon entfernt
        Assert.False(autostart.IsOn);
        Assert.Equal(3, _tasksRemoved);
    }

    [Fact]
    public void Failed_change_is_logged_and_shows_the_actual_state()
    {
        // Unter dem Namen eines flüchtigen Schlüssels lässt Windows keinen dauerhaften zu.
        using var parent = Registry.CurrentUser.CreateSubKey(_key, true, RegistryOptions.Volatile);
        var autostart = Create(_key + @"\Run");
        autostart.Set(true);
        Assert.False(autostart.IsOn);
        Assert.Contains("Autostart nicht geändert", File.ReadAllText(_folder.File("log.txt")));
    }

    [Fact]
    public void Removing_a_missing_task_does_nothing() => Autostart.RemoveTask("HoppTests-" + Guid.NewGuid().ToString("N"));
}
