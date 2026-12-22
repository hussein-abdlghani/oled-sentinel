using System.Globalization;

namespace OledSentinel.Core.Diagnostics;

/// <summary>A small bounded log: one current file and one previous file. Logging never throws.</summary>
public sealed class FileLog(string directory, long maxBytes = 256 * 1024)
{
    private readonly Lock _gate = new();

    public string FilePath { get; } = Path.Combine(directory, "oled-sentinel.log");

    public void Info(string message) => Write("INFO ", message);

    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message}: {exception}");

    private void Write(string level, string message)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(directory);
                FileInfo file = new(FilePath);
                if (file.Exists && file.Length > maxBytes)
                {
                    File.Move(FilePath, Path.Combine(directory, "oled-sentinel.previous.log"), overwrite: true);
                }

                string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
                File.AppendAllText(FilePath, $"{time} {level} {message}{Environment.NewLine}");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Diagnostics are best effort.
            }
        }
    }
}
