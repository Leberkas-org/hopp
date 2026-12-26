# Zeigt den Akkustand des A50 als Zahl neben der Uhr an.
# Wird von a50-dock.js gestartet und ueber die Standardeingabe gesteuert, je Zeile ein Befehl:
#   93      Symbol mit 93 % anzeigen
#   hide    Symbol ausblenden
# Endet, sobald die Eingabe geschlossen wird, also zusammen mit dem Hauptprogramm.
$ErrorActionPreference = 'Stop'

Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

public static class A50Tray {
    const int LowPercent = 20;
    const string TipPrefix = "A50 Akku";

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);

    static NotifyIcon tray;
    static IntPtr iconHandle = IntPtr.Zero;

    static bool LightTaskbar() {
        object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
        return v is int && (int)v == 1;
    }

    static IntPtr Render(int percent) {
        int size = SystemInformation.SmallIconSize.Width;
        Color color = percent <= LowPercent ? Color.FromArgb(255, 80, 80) : LightTaskbar() ? Color.Black : Color.White;
        string text = percent.ToString();
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        using (var font = new Font("Segoe UI", size * (text.Length > 2 ? 0.56f : 0.8f), FontStyle.Bold, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color)) {
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            SizeF s = g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic);
            g.DrawString(text, font, brush, (size - s.Width) / 2, (size - s.Height) / 2, StringFormat.GenericTypographic);
            return bmp.GetHicon();
        }
    }

    // Windows 11 versteckt neue Symbole hinter dem Pfeil. Einmalig sichtbar schalten;
    // hat der Benutzer selbst etwas eingestellt (Wert vorhanden), bleibt das so.
    static bool Promote() {
        using (var root = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings")) {
            if (root == null) return false;
            foreach (string name in root.GetSubKeyNames()) {
                using (var key = root.OpenSubKey(name, true)) {
                    string exe = key.GetValue("ExecutablePath") as string ?? "";
                    string tip = key.GetValue("InitialTooltip") as string ?? "";
                    if (!exe.EndsWith("powershell.exe", StringComparison.OrdinalIgnoreCase) || !tip.StartsWith(TipPrefix)) continue;
                    if (key.GetValue("IsPromoted") == null) key.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                    return true;
                }
            }
        }
        return false;
    }

    static void Handle(string line) {
        int percent;
        if (!int.TryParse(line, out percent)) { tray.Visible = false; return; }
        IntPtr old = iconHandle;
        iconHandle = Render(percent);
        tray.Icon = Icon.FromHandle(iconHandle);
        tray.Text = TipPrefix + ": " + percent + " %";
        tray.Visible = true;
        if (old != IntPtr.Zero) DestroyIcon(old);
    }

    public static void Run() {
        SetProcessDPIAware();
        var ui = new Control();
        ui.CreateControl();
        IntPtr force = ui.Handle; // Handle anlegen, damit BeginInvoke funktioniert
        tray = new NotifyIcon();

        int tries = 0;
        var promote = new System.Windows.Forms.Timer { Interval = 2000 };
        promote.Tick += delegate {
            if (!tray.Visible) return;
            try { if (Promote() || ++tries >= 10) promote.Stop(); } catch { promote.Stop(); }
        };
        promote.Start();

        var reader = new Thread(delegate () {
            using (var input = new StreamReader(Console.OpenStandardInput())) {
                string line;
                while ((line = input.ReadLine()) != null) {
                    string value = line.Trim();
                    ui.BeginInvoke((Action)delegate { Handle(value); });
                }
            }
            ui.BeginInvoke((Action)delegate { tray.Visible = false; tray.Dispose(); Application.ExitThread(); });
        });
        reader.IsBackground = true;
        reader.Start();
        Application.Run();
    }
}
'@

[A50Tray]::Run()
