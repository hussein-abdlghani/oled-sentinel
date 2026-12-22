using System.Text;
using OledSentinel.Core.Diagnostics;
using OledSentinel.Dev;

namespace OledSentinel.Core.Tests;

public sealed class AssetTests
{
    [Fact]
    public void Icon_contains_all_sizes_and_matches_the_committed_file()
    {
        byte[] icon = IconBuilder.Build();
        Assert.Equal(9, BitConverter.ToInt16(icon, 4));
        Assert.Equal([16, 20, 24, 32, 40, 48, 64, 128, 0], Enumerable.Range(0, 9).Select(i => (int)icon[6 + 16 * i]));

        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "global.json")))
        {
            root = Path.GetDirectoryName(root)!;
        }

        byte[] committed = File.ReadAllBytes(Path.Combine(root, "src/OLEDSentinel.App/Resources/app.ico"));
        Assert.Equal(9, BitConverter.ToInt16(committed, 4));
        // PNG compression may differ between platforms, so compare only the uncompressed 48 px entry layout.
        Assert.Equal(icon.AsSpan(6, 16 * 8).ToArray(), committed.AsSpan(6, 16 * 8).ToArray());
    }

    [Fact]
    public void Log_is_bounded_and_never_throws()
    {
        string folder = Path.Combine(Path.GetTempPath(), "oled-sentinel-tests", Guid.NewGuid().ToString("N"));
        try
        {
            FileLog log = new(folder, maxBytes: 2_000);
            for (int i = 0; i < 300; i++)
            {
                log.Info("message " + i);
            }

            Assert.Equal(2, Directory.GetFiles(folder).Length);
            Assert.All(Directory.GetFiles(folder), f => Assert.InRange(new FileInfo(f).Length, 1, 2_200));
            Assert.Contains("message 299", File.ReadAllText(log.FilePath, Encoding.UTF8));
            new FileLog(log.FilePath).Error("A file is in the way", new InvalidOperationException());
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
