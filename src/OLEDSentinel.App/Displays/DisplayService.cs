using System.Runtime.InteropServices;
using OledSentinel.Core.Displays;
using static OledSentinel.App.Interop.NativeMethods;

namespace OledSentinel.App.Displays;

internal static class DisplayService
{
    private sealed record Target(string Path, string Name, bool IsInternal);

    /// <summary>Lists connected displays with physical bounds, ordered left to right.</summary>
    public static IReadOnlyList<DisplayInfo> GetDisplays()
    {
        Dictionary<string, Target> targets = GetTargets();
        List<DisplayInfo> displays = [];
        bool Visit(nint monitor, nint dc, nint rect, nint data)
        {
            MONITORINFOEX info = new() { Size = Marshal.SizeOf<MONITORINFOEX>(), DeviceName = "" };
            if (GetMonitorInfo(monitor, ref info))
            {
                RECT r = info.Monitor;
                targets.TryGetValue(info.DeviceName, out Target? target);
                string fallback = $"Display {info.DeviceName.TrimStart('\\', '.').Replace("DISPLAY", "", StringComparison.OrdinalIgnoreCase)}";
                string name = target switch
                {
                    { Name.Length: > 0 } => target.Name,
                    { IsInternal: true } => "Built-in display",
                    _ => fallback,
                };
                displays.Add(new DisplayInfo(
                    target?.Path is { Length: > 0 } path ? path : info.DeviceName,
                    name,
                    new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top),
                    (info.Flags & MONITORINFOF_PRIMARY) != 0,
                    target?.IsInternal ?? false));
            }

            return true;
        }

        EnumDisplayMonitors(0, 0, Visit, 0);
        return [.. displays.OrderBy(d => d.Bounds.Left).ThenBy(d => d.Bounds.Top)];
    }

    /// <summary>Maps GDI device names to friendly names and stable device paths. Empty if unsupported.</summary>
    private static Dictionary<string, Target> GetTargets()
    {
        Dictionary<string, Target> result = new(StringComparer.OrdinalIgnoreCase);
        if (GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint pathCount, out uint modeCount) != 0)
        {
            return result;
        }

        DISPLAYCONFIG_PATH_INFO[] paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        DISPLAYCONFIG_MODE_INFO[] modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
        if (QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, 0) != 0)
        {
            return result;
        }

        foreach (DISPLAYCONFIG_PATH_INFO path in paths.Take((int)pathCount))
        {
            DISPLAYCONFIG_SOURCE_DEVICE_NAME source = new()
            {
                Header = Header<DISPLAYCONFIG_SOURCE_DEVICE_NAME>(DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME, path.Source.AdapterId, path.Source.Id),
                GdiDeviceName = "",
            };
            DISPLAYCONFIG_TARGET_DEVICE_NAME target = new()
            {
                Header = Header<DISPLAYCONFIG_TARGET_DEVICE_NAME>(DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME, path.Target.AdapterId, path.Target.Id),
                FriendlyName = "",
                DevicePath = "",
            };
            if (DisplayConfigGetDeviceInfo(ref source) == 0 && DisplayConfigGetDeviceInfo(ref target) == 0)
            {
                bool isInternal = target.OutputTechnology is OUTPUT_TECHNOLOGY_INTERNAL
                    or OUTPUT_TECHNOLOGY_EMBEDDED_DISPLAYPORT or OUTPUT_TECHNOLOGY_LVDS;
                result.TryAdd(source.GdiDeviceName, new Target(target.DevicePath, target.FriendlyName, isInternal));
            }
        }

        return result;
    }

    private static DISPLAYCONFIG_DEVICE_INFO_HEADER Header<T>(int type, LUID adapter, uint id) =>
        new() { Type = type, Size = Marshal.SizeOf<T>(), AdapterId = adapter, Id = id };
}
