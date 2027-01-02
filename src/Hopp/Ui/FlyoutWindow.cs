using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Styling;
using Hopp.Audio;
using Hopp.Headsets;
using Hopp.Station;
using Path = Avalonia.Controls.Shapes.Path;

namespace Hopp.Ui;

/// <summary>
/// Selection above the taskbar, like the Windows volume control. On the left the logo connects the two
/// output devices; the dot jumps to the one in use. Every change is saved immediately.
/// </summary>
internal sealed class FlyoutWindow : Window
{
    private const int PanelWidth = 348, Shadow = 16, Gap = 12;
    private const int SoundRow = 64, CallsRow = 40, RowGap = 4, RailWidth = 48;

    private readonly SettingsStore _settings;
    private readonly IAudioOutputs _outputs;
    private readonly Autostart _autostart;
    private readonly StationReset _reset;
    private readonly Log _log;
    private readonly TextBlock _inUseLabel = new() { FontSize = 12 }, _notInUseLabel = new() { FontSize = 12, Text = Language.Text("Headset aus oder in der Station", "Headset off or in its station") };
    private readonly TextBlock _problem = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(20, 14, 20, 0) };

    private Ellipse _ball = new();
    private IReadOnlyList<OutputChoice> _devices = [];
    private HeadsetState _state = new HeadsetState.Unknown(Language.Text("wird gelesen", "reading"));
    private DateTime _closed = DateTime.MinValue;
    private Palette _colors = Palette.Dark;
    private PixelPoint? _click;

    private sealed record Palette(IBrush Panel, IBrush Ink, IBrush Sub, IBrush Line, IBrush Hover, IBrush Accent, IBrush OnAccent)
    {
        public static readonly Palette Dark = Of("#2a2d32", "#ffffff", "#b9bec5", "#3d4147", "#373b41", "#ffd326", "#17140a");
        public static readonly Palette Light = Of("#f9fafb", "#17191c", "#565d65", "#dfe3e7", "#edf0f2", "#17191c", "#ffffff");

        private static Palette Of(params string[] c)
        {
            var b = c.Select(x => (IBrush)new SolidColorBrush(Color.Parse(x))).ToArray();
            return new Palette(b[0], b[1], b[2], b[3], b[4], b[5], b[6]);
        }
    }

    public FlyoutWindow(SettingsStore settings, IAudioOutputs outputs, Autostart autostart, StationReset reset, Log log)
    {
        _settings = settings;
        _outputs = outputs;
        _autostart = autostart;
        _reset = reset;
        _log = log;

        Title = "Hopp";
        WindowDecorations = WindowDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SizeToContent = SizeToContent.Height;
        Width = PanelWidth + 2 * Shadow;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        FontFamily = "Segoe UI Variable Text, Segoe UI";
        FontSize = 14;
        Win32Properties.AddWindowStylesCallback(this, (style, exStyle) => (style, exStyle | Taskbar.ExToolWindow));

        Deactivated += (_, _) => Dismiss();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Dismiss();
        };
        SizeChanged += (_, _) => Place();
    }

    /// <summary>Is the battery level shown at the left edge? The window opens above it.</summary>
    public Func<bool> IsLeft { get; set; } = () => false;

    /// <summary>Click on the icon in the notification area or on the battery level at the left edge.</summary>
    public void Toggle()
    {
        // The click has just closed the open window through Deactivated.
        if (IsVisible || DateTime.UtcNow - _closed < TimeSpan.FromMilliseconds(300)) Dismiss();
        else Open(Taskbar.Find() is { } bar ? Taskbar.Click(bar.Bounds, bar.Scale) : null);
    }

    /// <param name="click">The window opens there, otherwise on the side of the battery level.</param>
    public void Open(PixelPoint? click = null)
    {
        _click = click;
        try
        {
            _devices = _outputs.List();
        }
        catch (Exception e) // COM reports errors with many different exceptions.
        {
            _log.Write(Language.Text($"Ausgabegeräte nicht lesbar: {e.Message}", $"Output devices not readable: {e.Message}"));
        }

        var light = Taskbar.IsLight();
        _colors = light ? Palette.Light : Palette.Dark;
        RequestedThemeVariant = light ? ThemeVariant.Light : ThemeVariant.Dark;
        Build();
        Place();
        Show();
        // Windows does not always let a background program come to the front; this toggle helps.
        Topmost = false;
        Topmost = true;
        Activate();
    }

    public void Update(HeadsetState state)
    {
        _state = state;
        ShowState();
    }

    private void Dismiss()
    {
        if (!IsVisible) return;
        _closed = DateTime.UtcNow;
        Hide();
    }

    private void Place()
    {
        if (Taskbar.Find() is not { } bar) return;
        var size = new PixelSize((int)(Width * bar.Scale), (int)(Bounds.Height * bar.Scale));
        var point = _click ?? (IsLeft() ? new PixelPoint(bar.Bounds.Left, bar.Bounds.Top) : new PixelPoint(bar.Bounds.Right, bar.Bounds.Bottom));
        Position = Taskbar.Beside(bar.Bounds, Taskbar.Screen(), size, (int)((Gap - Shadow) * bar.Scale), point);
    }

    private void Build()
    {
        // The labels are kept and must be removed from the old content first.
        foreach (var label in (Control[])[_inUseLabel, _notInUseLabel, _problem]) (label.Parent as Panel)?.Children.Remove(label);
        _inUseLabel.Foreground = _notInUseLabel.Foreground = _colors.Sub;
        _problem.Foreground = _colors.Ink;

        var current = _settings.Current;
        var rowHeight = SoundRow + (current.SwitchCalls ? CallsRow : 0);
        var rows = new StackPanel { Spacing = RowGap, Children = { Group(true, _inUseLabel), Group(false, _notInUseLabel) } };
        var top = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(RailWidth, GridUnitType.Pixel), new ColumnDefinition(1, GridUnitType.Star)],
            Margin = new Thickness(12, 12, 8, 10),
            Children = { Rail(rowHeight + RowGap), rows },
        };
        Grid.SetColumn(rows, 1);

        var calls = Toggle(current.SwitchCalls, on => Change(s => s with { SwitchCalls = on }));
        var autostart = Toggle(_autostart.IsOn, on =>
        {
            _autostart.Set(on);
            Build(); // shows the actual state in case Windows rejects the change
        });

        var lines = new StackPanel
        {
            Margin = new Thickness(20, 6, 14, 8),
            Children = { Line(Language.Text("Anrufe mit umschalten", "Switch calls too"), calls), Line(Language.Text("Mit Windows starten", "Start with Windows"), autostart) },
        };
        if (_reset.IsOffered) lines.Children.Add(Line(Language.Text("Stumme A50 neu verbinden", "Reconnect a silent A50"), ResetToggle()));
        // Without room on the left there is nothing to choose.
        if (Taskbar.HasRoomOnTheLeft()) lines.Children.Add(Line(Language.Text("Akkuanzeige", "Battery display"), Sides(current.LeftOfTaskbar)));
        lines.Children.Add(Line(Language.Text("Akkufarbe", "Battery color"), ColorDots(current.Color)));

        Content = new Border
        {
            Margin = new Thickness(Shadow),
            Background = _colors.Panel,
            BorderBrush = _colors.Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            BoxShadow = BoxShadows.Parse("0 4 14 0 #60000000"),
            Child = new StackPanel
            {
                Children =
                {
                    _problem,
                    top,
                    new Border { Height = 1, Background = _colors.Line },
                    lines,
                },
            },
        };
        ShowState();
        // Only now, otherwise the dot jumps on every rebuild.
        _ball.Transitions =
        [
            new TransformOperationsTransition
            {
                Property = RenderTransformProperty, Duration = TimeSpan.FromMilliseconds(320), Easing = new BackEaseOut(),
            },
        ];
    }

    private void Change(Func<Settings, Settings> change)
    {
        _settings.Update(change);
        Build();
        Place(); // the display may be on the other side now
    }

    private void ShowState()
    {
        _inUseLabel.Text = _state is HeadsetState.InUse s ? Language.Text($"Headset an, Akku {s.Battery} %", $"Headset on, battery {s.Battery}%") : Language.Text("Headset an", "Headset on");
        _problem.IsVisible = _state is HeadsetState.Unknown;
        _problem.Text = (_state as HeadsetState.Unknown)?.Reason;
        _ball.IsVisible = _state is not HeadsetState.Unknown;
        var distance = (double)(_ball.Tag ?? 0.0);
        _ball.RenderTransform = TransformOperations.Parse(_state is HeadsetState.NotInUse
            ? FormattableString.Invariant($"translateY({distance}px)")
            : "translateY(0px)");
    }

    /// <summary>The logo upright: headband and two rings, plus the jumping dot.</summary>
    private Canvas Rail(double distance)
    {
        const double x = 36, y = SoundRow / 2.0;
        Ellipse Circle(double cy, double radius, IBrush? fill) => new()
        {
            Width = 2 * radius, Height = 2 * radius, Fill = fill, Stroke = fill is null ? _colors.Ink : null, StrokeThickness = 5,
            [Canvas.LeftProperty] = x - radius, [Canvas.TopProperty] = cy - radius,
        };
        _ball = Circle(y, 11.5, _colors.Accent);
        _ball.Tag = distance;
        var arc = FormattableString.Invariant($"M27,{y} C-3,{y} -3,{y + distance} 27,{y + distance}");
        return new Canvas
        {
            Children =
            {
                new Path { Data = Geometry.Parse(arc), Stroke = _colors.Ink, StrokeThickness = 5 },
                Circle(y, 11.5, null), Circle(y + distance, 11.5, null), _ball,
            },
        };
    }

    private StackPanel Group(bool inUse, TextBlock label)
    {
        var current = _settings.Current;
        var sound = inUse ? current.InUse : current.NotInUse;
        var text = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children = { label, NameText(sound is null ? Language.Text("Nicht umschalten", "Do not switch") : Label(sound), 15, FontWeight.SemiBold) },
        };
        var group = new StackPanel
        {
            Children =
            {
                Picker(SoundRow, text, sound, Language.Text("Nicht umschalten", "Do not switch"),
                    c => Change(s => inUse ? s with { InUse = c } : s with { NotInUse = c })),
            },
        };
        if (!current.SwitchCalls) return group;

        var calls = inUse ? current.InUseCalls : current.NotInUseCalls;
        var line = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        line.Children.Add(new TextBlock { Text = Language.Text("Anrufe", "Calls"), Foreground = _colors.Sub, FontSize = 13, Width = 56 });
        line.Children.Add(NameText(calls is null ? Language.Text("Wie der Ton", "Same as sound") : Label(calls), 13, FontWeight.Normal));
        group.Children.Add(Picker(CallsRow, line, calls, Language.Text("Wie der Ton", "Same as sound"),
            c => Change(s => inUse ? s with { InUseCalls = c } : s with { NotInUseCalls = c })));
        return group;
    }

    private TextBlock NameText(string text, double size, FontWeight weight) =>
        new() { Text = text, FontSize = size, FontWeight = weight, Foreground = _colors.Ink, TextTrimming = TextTrimming.CharacterEllipsis };

    private string Label(OutputChoice choice) =>
        DeviceName.In(_devices, choice) + (_devices.Any(d => d.Id == choice.Id) ? "" : Language.Text(" (fehlt)", " (missing)"));

    private Button Picker(double height, Control content, OutputChoice? selected, string none, Action<OutputChoice?> choose)
    {
        var arrow = new Path
        {
            Data = Geometry.Parse("M0,0 L4,4 L8,0"), Stroke = _colors.Sub, StrokeThickness = 1.5,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0),
        };
        DockPanel.SetDock(arrow, Dock.Right);
        var button = Flat(new DockPanel { Children = { arrow, content } });
        button.Height = height;
        button.Padding = new Thickness(12, 0);
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;

        var list = new StackPanel { Width = 240 };
        var flyout = new Flyout { Content = list, Placement = PlacementMode.BottomEdgeAlignedRight };
        foreach (var device in _devices.Append(null))
        {
            var isSelected = device?.Id == selected?.Id;
            var item = Flat(NameText(device is null ? none : DeviceName.In(_devices, device), 14, isSelected ? FontWeight.SemiBold : FontWeight.Normal));
            item.MinHeight = 36;
            item.Padding = new Thickness(10, 0);
            item.BorderBrush = isSelected ? _colors.Accent : Brushes.Transparent;
            item.BorderThickness = new Thickness(3, 0, 0, 0);
            if (device is not null) ToolTip.SetTip(item, device.Name);
            item.Click += (_, _) =>
            {
                flyout.Hide();
                choose(device);
            };
            list.Children.Add(item);
        }
        button.Flyout = flyout;
        return button;
    }

    private Button Flat(Control content)
    {
        var button = new Button
        {
            Content = content, Background = Brushes.Transparent, BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(6),
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        button.Resources["ButtonBackgroundPointerOver"] = button.Resources["ButtonBackgroundPressed"] = _colors.Hover;
        return button;
    }

    private ToggleSwitch Toggle(bool isOn, Action<bool> change)
    {
        var toggle = new ToggleSwitch { IsChecked = isOn, OnContent = null, OffContent = null, MinWidth = 0 };
        toggle.Resources["ToggleSwitchFillOn"] = toggle.Resources["ToggleSwitchFillOnPointerOver"] = _colors.Accent;
        toggle.Resources["ToggleSwitchFillOnPressed"] = _colors.Accent;
        toggle.Resources["ToggleSwitchKnobFillOn"] = toggle.Resources["ToggleSwitchKnobFillOnPointerOver"] = _colors.OnAccent;
        toggle.IsCheckedChanged += (_, _) => change(toggle.IsChecked == true);
        return toggle;
    }

    private ToggleSwitch ResetToggle()
    {
        var toggle = Toggle(_reset.IsOn, async on =>
        {
            await _reset.SetAsync(on);
            Open(_click); // the question of Windows closed it; shows the actual state in case the user refused
        });
        ToolTip.SetTip(toggle, Language.Text(
            "Wenn die A50-Station nicht antwortet, verbindet Hopp ihren USB-Anschluss neu. Windows fragt einmal nach Administratorrechten.",
            "If the A50 station does not answer, Hopp resets its USB port. Windows asks one time for admin rights."));
        return toggle;
    }

    private static Grid Line(string text, Control control)
    {
        control.HorizontalAlignment = HorizontalAlignment.Right;
        Avalonia.Automation.AutomationProperties.SetName(control, text);
        return new Grid
        {
            Height = 44,
            Children = { new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center }, control },
        };
    }

    /// <summary>Left edge of the taskbar or notification area next to the clock.</summary>
    private Border Sides(bool isLeft) => new()
    {
        Background = _colors.Hover, CornerRadius = new CornerRadius(6), Padding = new Thickness(2), VerticalAlignment = VerticalAlignment.Center,
        Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                Side(Language.Text("Links", "Left"), Language.Text("Am linken Rand der Taskleiste", "At the left edge of the taskbar"), true, isLeft),
                Side(Language.Text("Rechts", "Right"), Language.Text("Als Symbol neben der Uhr", "As an icon next to the clock"), false, !isLeft),
            },
        },
    };

    private RadioButton Side(string text, string tip, bool left, bool isSelected)
    {
        var side = new RadioButton
        {
            GroupName = "side", IsChecked = isSelected, Cursor = new Cursor(StandardCursorType.Hand),
            // Without the round mark of the theme, only the text on a coloured area.
            Template = new FuncControlTemplate<RadioButton>((_, _) => new Border
            {
                Background = isSelected ? _colors.Accent : Brushes.Transparent, CornerRadius = new CornerRadius(5), Padding = new Thickness(12, 4),
                Child = new TextBlock { Text = text, FontSize = 13, Foreground = isSelected ? _colors.OnAccent : _colors.Ink },
            }),
        };
        ToolTip.SetTip(side, tip);
        Avalonia.Automation.AutomationProperties.SetName(side, text);
        side.IsCheckedChanged += (_, _) =>
        {
            if (side.IsChecked != true) return;
            _click = null; // move to the new side
            Change(s => s with { LeftOfTaskbar = left });
        };
        return side;
    }

    private StackPanel ColorDots(string? selected)
    {
        var dots = new StackPanel { Orientation = Orientation.Horizontal };
        // Automatic follows the taskbar.
        dots.Children.Add(Dot(Language.Text("Automatisch", "Automatic"), null, new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Colors.White, 0.5), new GradientStop(Color.FromRgb(26, 26, 26), 0.5) },
        }, selected is null));
        foreach (var (name, german, color) in BatteryStyle.Colors) dots.Children.Add(Dot(Language.Text(german, name), name, new SolidColorBrush(color), selected == name || selected == german));
        return dots;
    }

    private Button Dot(string label, string? value, IBrush fill, bool isSelected)
    {
        var button = Flat(new Panel
        {
            Width = 24, Height = 24,
            Children =
            {
                new Ellipse { Stroke = isSelected ? _colors.Ink : null, StrokeThickness = 2 },
                new Ellipse { Width = 16, Height = 16, Fill = fill, Stroke = _colors.Line, StrokeThickness = 1 },
            },
        });
        button.Padding = new Thickness(3);
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
        button.Click += (_, _) => Change(s => s with { Color = value });
        return button;
    }
}
