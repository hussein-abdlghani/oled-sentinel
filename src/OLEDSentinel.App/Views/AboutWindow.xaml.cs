using System.Diagnostics;
using System.IO;
using System.Windows;

namespace OledSentinel.App.Views;

internal partial class AboutWindow : Window
{
    private readonly string _dataFolder;

    public AboutWindow(string dataFolder)
    {
        _dataFolder = dataFolder;
        InitializeComponent();
        VersionText.Text = $"Version {Program.Version}";
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        DarkTitleBar.Apply(this);
    }

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(_dataFolder);
        Process.Start(new ProcessStartInfo(_dataFolder) { UseShellExecute = true })?.Dispose();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
