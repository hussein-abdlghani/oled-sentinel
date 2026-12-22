using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using Microsoft.Win32;

namespace OledSentinel.App.Startup;

/// <summary>
/// Launch at sign-in through a single shortcut in the user's Startup folder. Only the file named
/// "OLED Sentinel.lnk" is ever read, written or deleted.
/// </summary>
internal sealed class StartupShortcut(string startupFolder, string executablePath)
{
    public const string FileName = "OLED Sentinel.lnk";
    public const string QuietArgument = "--startup";

    private const string ApprovalKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

    public string ShortcutPath { get; } = Path.Combine(startupFolder, FileName);

    public static StartupShortcut ForCurrentUser() =>
        new(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Environment.ProcessPath ?? "");

    public bool Exists => File.Exists(ShortcutPath);

    public bool PointsHere => string.Equals(ReadTarget(), executablePath, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the user switched the entry off in Task Manager or Windows Settings.</summary>
    public static bool IsBlockedByWindows()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ApprovalKey);
        return key?.GetValue(FileName) is byte[] { Length: > 0 } state && (state[0] & 1) != 0;
    }

    /// <summary>Creates or removes the shortcut and verifies the outcome.</summary>
    /// <returns>Null on success, otherwise a message suitable for the user.</returns>
    public string? Set(bool enabled)
    {
        try
        {
            if (!enabled)
            {
                File.Delete(ShortcutPath);
                return null;
            }

            if (!PointsHere)
            {
                Write();
            }

            return PointsHere ? null : "Windows did not keep the startup shortcut.";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException)
        {
            return $"Launch at sign-in could not be changed: {e.Message}";
        }
    }

    /// <summary>
    /// Repairs the shortcut after the executable was moved. A shortcut to another copy that still exists
    /// is left alone, and a shortcut the user deleted is not recreated.
    /// </summary>
    public string? RepairIfMoved()
    {
        string? target = ReadTarget();
        return target is null || PointsHere || File.Exists(target) ? null : Set(true);
    }

    public string? ReadTarget()
    {
        if (!Exists)
        {
            return null;
        }

        object link = new ShellLink();
        try
        {
            ((IPersistFile)link).Load(ShortcutPath, 0);
            StringBuilder path = new(1024);
            ((IShellLinkW)link).GetPath(path, path.Capacity, 0, 0);
            return path.ToString();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or COMException)
        {
            return "";
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    private void Write()
    {
        Directory.CreateDirectory(startupFolder);
        object link = new ShellLink();
        try
        {
            IShellLinkW shell = (IShellLinkW)link;
            shell.SetPath(executablePath);
            shell.SetArguments(QuietArgument);
            shell.SetWorkingDirectory(Path.GetDirectoryName(executablePath) ?? "");
            shell.SetDescription("OLED Sentinel display protection");
            ((IPersistFile)link).Save(ShortcutPath, true);
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, nint findData, uint flags);
        void GetIDList(out nint idList);
        void SetIDList(nint idList);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int max);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder directory, int max);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder arguments, int max);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int show);
        void SetShowCmd(int show);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int max, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(nint hwnd, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }
}
