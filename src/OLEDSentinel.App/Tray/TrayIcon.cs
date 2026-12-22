using System.Drawing;
using System.Windows.Forms;
using OledSentinel.Core.Protection;

namespace OledSentinel.App.Tray;

/// <summary>Notification-area icon and menu.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly ProtectionController _controller;
    private readonly NotifyIcon _icon;
    private readonly Icon _image;
    private readonly ToolStripMenuItem _status = new() { Enabled = false };
    private readonly ToolStripMenuItem _activate = new("Activate now");
    private readonly ToolStripMenuItem _pause = new("Pause");
    private readonly ToolStripMenuItem _resume = new("Resume");

    public TrayIcon(ProtectionController controller, Action openSettings, Action openAbout, Action exit)
    {
        _controller = controller;
        _activate.Click += (_, _) =>
        {
            if (controller.ActivateNow() is { } problem)
            {
                Notify(problem);
            }
        };
        _pause.DropDownItems.Add("For 15 minutes", null, (_, _) => controller.Pause(TimeSpan.FromMinutes(15)));
        _pause.DropDownItems.Add("For 1 hour", null, (_, _) => controller.Pause(TimeSpan.FromHours(1)));
        _pause.DropDownItems.Add("Until I resume", null, (_, _) => controller.Pause(null));
        _resume.Click += (_, _) => controller.Resume();

        ContextMenuStrip menu = new() { Renderer = new ToolStripProfessionalRenderer(new DarkColors()) { RoundedEdges = false }, ShowImageMargin = false };
        ToolStripMenuItem settings = new("Settings…", null, (_, _) => openSettings());
        settings.Font = new Font(settings.Font, System.Drawing.FontStyle.Bold);
        menu.Items.AddRange(
        [
            _status, new ToolStripSeparator(), _activate, _pause, _resume, new ToolStripSeparator(), settings,
            new ToolStripMenuItem($"About (version {Program.Version})", null, (_, _) => openAbout()),
            new ToolStripSeparator(), new ToolStripMenuItem("Exit", null, (_, _) => exit()),
        ]);
        ((ToolStripDropDownMenu)_pause.DropDown).ShowImageMargin = false;
        Colorize(menu.Items);
        Colorize(_pause.DropDownItems);

        using System.IO.Stream stream = Program.OpenResource("Resources/app.ico");
        _image = new Icon(stream, SystemInformation.SmallIconSize);
        _icon = new NotifyIcon { Icon = _image, ContextMenuStrip = menu, Visible = true };
        _icon.DoubleClick += (_, _) => openSettings();
        controller.Changed += Refresh;
        controller.Notice += Notify;
        Refresh();
    }

    public void Notify(string message) => _icon.ShowBalloonTip(5000, "OLED Sentinel", message, ToolTipIcon.None);

    public void Dispose()
    {
        _controller.Changed -= Refresh;
        _controller.Notice -= Notify;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
        _image.Dispose();
    }

    private static void Colorize(ToolStripItemCollection items)
    {
        foreach (ToolStripItem item in items)
        {
            item.ForeColor = Color.FromArgb(232, 234, 242);
            item.Padding = new Padding(0, 3, 0, 3);
        }
    }

    private void Refresh()
    {
        string text = $"OLED Sentinel: {_controller.Status}";
        text = text.Length > 120 ? text[..119] + "…" : text;
        if (_icon.Text != text)
        {
            _icon.Text = text;
            _status.Text = _controller.Status;
        }

        _activate.Enabled = _controller.State is not (ProtectionState.Suspended or ProtectionState.Disabled);
        _pause.Visible = !_controller.IsPaused;
        _pause.Enabled = _controller.State != ProtectionState.Disabled;
        _resume.Visible = _controller.IsPaused;
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        private static readonly Color Surface = Color.FromArgb(20, 20, 28);
        private static readonly Color Hover = Color.FromArgb(44, 42, 66);
        private static readonly Color Line = Color.FromArgb(48, 48, 62);

        public override Color ToolStripDropDownBackground => Surface;
        public override Color ImageMarginGradientBegin => Surface;
        public override Color ImageMarginGradientMiddle => Surface;
        public override Color ImageMarginGradientEnd => Surface;
        public override Color MenuBorder => Line;
        public override Color MenuItemBorder => Hover;
        public override Color MenuItemSelected => Hover;
        public override Color MenuItemSelectedGradientBegin => Hover;
        public override Color MenuItemSelectedGradientEnd => Hover;
        public override Color MenuItemPressedGradientBegin => Hover;
        public override Color MenuItemPressedGradientEnd => Hover;
        public override Color SeparatorDark => Line;
        public override Color SeparatorLight => Line;
    }
}
