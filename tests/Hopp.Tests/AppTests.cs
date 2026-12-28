using System.Collections.Concurrent;
using Hopp.Headsets;
using Hopp.Ui;

namespace Hopp.Tests;

public sealed class AppTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private SettingsStore Store() => new(_folder.File("sub/settings.json"), new Log(_folder.File("log.txt")));

    [Fact]
    public void Missing_settings_are_empty() => Assert.Equal(new Settings(), Store().Current);

    [Fact]
    public void Settings_survive_a_restart()
    {
        var expected = new Settings { InUse = new("1", "Headphones"), NotInUse = new("2", "Monitor"), Color = "Blue", LeftOfTaskbar = true };
        Store().Update(_ => expected);
        Assert.Equal(expected, Store().Current);
    }

    [Fact]
    public void Unreadable_settings_are_empty_and_logged()
    {
        Directory.CreateDirectory(_folder.File("sub"));
        File.WriteAllText(_folder.File("sub/settings.json"), "{ kaputt");
        Assert.Equal(new Settings(), Store().Current);
        Assert.Contains("not readable", File.ReadAllText(_folder.File("log.txt")));
    }

    [Fact]
    public void Locked_log_does_not_throw()
    {
        var file = _folder.File("log.txt");
        using var locked = new FileStream(file, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        new Log(file).Write("egal");
    }

    [Fact]
    public void Log_size_is_limited()
    {
        var file = _folder.File("log.txt");
        var log = new Log(file, 200);
        for (var i = 0; i < 100; i++) log.Write("Zeile");
        Assert.True(new FileInfo(file).Length < 300);
    }

    [Fact]
    public void Second_start_reaches_the_first()
    {
        var name = "HoppTest" + Guid.NewGuid().ToString("N");
        Assert.False(SingleInstance.Send(name + "x", "stop"));
        using var first = SingleInstance.TryAcquire(name);
        Assert.NotNull(first);
        Assert.Null(SingleInstance.TryAcquire(name));

        var commands = new BlockingCollection<string>();
        _ = first.ListenAsync(commands.Add);
        foreach (var command in (string[])["settings", "stop"])
        {
            Assert.True(SingleInstance.Send(name, command));
            Assert.True(commands.TryTake(out var received, 3000));
            Assert.Equal(command, received);
        }
    }

    [Theory]
    [InlineData("SteelSeries Sonar - Gaming (SteelSeries Sonar Virtual Audio Device)", "Sonar Gaming")]
    [InlineData("Headphones (Arctis Nova Pro Wireless)", "Arctis Nova Pro Wireless")]
    [InlineData("Headset Earphone (A50 Voice)", "A50 Voice")]
    [InlineData("Kopfhörer (2- A50 Game)", "A50 Game")]
    [InlineData("DELL U2415 (NVIDIA High Definition Audio)", "DELL U2415")]
    [InlineData("Ohne Klammer", "Ohne Klammer")]
    public void Device_names_are_shortened(string name, string expected) => Assert.Equal(expected, DeviceName.Short(name));

    [Fact]
    public void Equal_short_names_stay_long()
    {
        OutputChoice a = new("1", "DELL (NVIDIA)"), b = new("2", "DELL (Intel)"), c = new("3", "Lautsprecher (Realtek)");
        Assert.Equal("DELL (NVIDIA)", DeviceName.In([a, b, c], a));
        Assert.Equal("Realtek", DeviceName.In([a, b, c], c));
    }

    [Theory]
    [InlineData(100, 11)]
    [InlineData(50, 6)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void Battery_fill(int percent, int width) => Assert.Equal(width, TrayImage.FillWidth(percent, 11));

    [Fact]
    public void Left_display_shows_the_battery_in_the_dock_dimmed()
    {
        Assert.Equal(("75 %", 75, false), TaskbarBattery.Describe(new HeadsetState.InUse(75)));
        Assert.Equal(("89 %", 89, true), TaskbarBattery.Describe(new HeadsetState.NotInUse(89)));
        Assert.Equal(("–", null, true), TaskbarBattery.Describe(new HeadsetState.Unknown("x")));
    }

    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(null, 0, true)]
    [InlineData(0, 0, false)] // Start button
    [InlineData(1, 1, false)] // widgets button
    [InlineData(1, null, false)] // Windows shows the widgets button by default
    public void Left_only_where_the_taskbar_is_free(object? alignment, object? widgets, bool expected) =>
        Assert.Equal(expected, Taskbar.HasRoomOnTheLeft(alignment, widgets));

    // Screen 3440 x 1440, flyout 380 x 320 with a transparent margin; everything at 100 % and 150 %.
    [Theory]
    [InlineData(1.0, 0, 1392, 3440, 1440, 59, 1416, -4, 1076)] // bottom, click on the left display
    [InlineData(1.0, 0, 1392, 3440, 1440, 3000, 1416, 2810, 1076)] // bottom, click on the icon
    [InlineData(1.0, 0, 1392, 3440, 1440, 3430, 1416, 3064, 1076)] // bottom, right corner
    [InlineData(1.0, 0, 0, 3440, 48, 3000, 20, 2810, 44)] // top
    [InlineData(1.0, 0, 0, 72, 1440, 30, 1200, 68, 1040)] // left
    [InlineData(1.0, 3368, 0, 3440, 1440, 3400, 1435, 2992, 1124)] // right, lower corner
    [InlineData(1.5, 0, 1368, 3440, 1440, 88, 1400, -6, 894)]
    [InlineData(1.5, 0, 1368, 3440, 1440, 3000, 1400, 2715, 894)]
    [InlineData(1.5, 0, 0, 108, 1440, 50, 1435, 102, 966)]
    public void Flyout_opens_beside_the_taskbar_at_the_click(
        double scale, int left, int top, int right, int bottom, int clickX, int clickY, int x, int y)
    {
        var bar = new Taskbar.Rect { Left = left, Top = top, Right = right, Bottom = bottom };
        var screen = new Taskbar.Rect { Right = 3440, Bottom = 1440 };
        var size = new Avalonia.PixelSize((int)(380 * scale), (int)(320 * scale));
        Assert.Equal(new Avalonia.PixelPoint(x, y),
            Taskbar.Beside(bar, screen, size, (int)(-4 * scale), new Avalonia.PixelPoint(clickX, clickY)));
    }

    [Fact]
    public void Low_battery_is_red_whatever_was_chosen()
    {
        Assert.Equal(BatteryStyle.For(20, null, true), BatteryStyle.For(20, "Blue", true));
        Assert.NotEqual(BatteryStyle.For(21, null, true), BatteryStyle.For(20, null, true));
        Assert.Equal(BatteryStyle.Colors[3].Color, BatteryStyle.For(21, "Blue", true));
        Assert.NotEqual(BatteryStyle.For(50, null, true), BatteryStyle.For(50, null, false));
    }

    [Fact]
    public async Task One_time_query_exit_codes()
    {
        async Task<int> Query(FakeStation? station) => OneTimeQuery.ExitCode(
            await OneTimeQuery.RunAsync(new FakeFinder(station), TimeSpan.FromMilliseconds(200)));

        var off = new FakeStation(new NovaProProtocol());
        off.Send(0x06, 0xb0, 0, 0, 1, 0, 0, 8, 8, 0, 2, 6, 3, 1, 4, 1);
        var on = new FakeStation(new NovaProProtocol());
        on.Send(0x06, 0xb0, 0, 0, 1, 0, 8, 8, 8, 0, 2, 6, 3, 1, 8, 8);
        Assert.Equal(0, await Query(off));
        Assert.Equal(1, await Query(on));
        Assert.Equal(2, await Query(null));
        Assert.Equal(2, await Query(new FakeStation(new NovaProProtocol())));
    }
}
