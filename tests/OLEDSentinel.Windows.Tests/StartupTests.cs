using System.Diagnostics;
using System.IO;
using OledSentinel.App.Startup;

namespace OledSentinel.Windows.Tests;

public sealed class StartupTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "oled-sentinel-tests", Guid.NewGuid().ToString("N"));
    private readonly string _startup;
    private readonly string _exe;

    public StartupTests()
    {
        _startup = Path.Combine(_root, "Startup");
        _exe = Path.Combine(_root, "OLEDSentinel.exe");
        Directory.CreateDirectory(_startup);
        File.WriteAllText(_exe, "");
        File.WriteAllText(Path.Combine(_startup, "Other.lnk"), "unrelated");
    }

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void Shortcut_is_created_verified_and_removed_without_touching_others()
    {
        StartupShortcut s = new(_startup, _exe);
        Assert.False(s.Exists);
        Assert.Null(s.Set(true));
        Assert.Null(s.Set(true));
        Assert.True(s.Exists && s.PointsHere);
        Assert.Equal(2, Directory.GetFiles(_startup).Length);
        Assert.Null(s.Set(false));
        Assert.Null(s.Set(false));
        Assert.False(s.Exists);
        Assert.Equal("unrelated", File.ReadAllText(Assert.Single(Directory.GetFiles(_startup))));
    }

    [Fact]
    public void Moving_the_executable_repairs_only_a_dangling_shortcut()
    {
        new StartupShortcut(_startup, _exe).Set(true);
        string moved = Path.Combine(_root, "New", "OLEDSentinel.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(moved)!);
        File.Copy(_exe, moved);
        StartupShortcut s = new(_startup, moved);
        s.RepairIfMoved();
        Assert.False(s.PointsHere); // The original copy still exists, so its entry is respected.
        File.Delete(_exe);
        Assert.Null(s.RepairIfMoved());
        Assert.True(s.PointsHere);
        s.Set(false);
        s.RepairIfMoved();
        Assert.False(s.Exists); // Deleted by choice: not recreated.
    }

    [Fact]
    public void Failure_is_reported_instead_of_thrown()
    {
        string blocked = Path.Combine(_root, "blocked");
        File.WriteAllText(blocked, "");
        Assert.NotNull(new StartupShortcut(blocked, _exe).Set(true));
    }

    [Fact]
    public void Second_instance_detects_and_signals_the_first()
    {
        string name = "OLEDSentinel-test-" + Guid.NewGuid().ToString("N");
        using ManualResetEventSlim shown = new();
        using SingleInstance first = new(name);
        first.OnShowRequested(shown.Set);
        using (SingleInstance second = new(name))
        {
            Assert.True(first.IsFirst);
            Assert.False(second.IsFirst);
            second.AskFirstToShow();
        }

        Assert.True(shown.Wait(5_000, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Executable_carries_product_metadata()
    {
        string exe = Path.Combine(AppContext.BaseDirectory, "OLEDSentinel.exe");
        FileVersionInfo v = FileVersionInfo.GetVersionInfo(exe);
        Assert.Equal("OLED Sentinel", v.ProductName);
        Assert.Equal("OLED Display Protection Utility", v.FileDescription);
        Assert.StartsWith(App.Program.Version, v.ProductVersion);
        Assert.Contains("Hussein", v.LegalCopyright);
    }
}
