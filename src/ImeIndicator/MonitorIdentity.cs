using System.Runtime.InteropServices;

namespace ImeIndicator;

// QueryDisplayConfig가 알려주는 활성 display path 하나: 어느 GDI source(\\.\DISPLAYn)에 어느
// 물리 모니터(monitorDevicePath)가 붙어 있는지.
internal readonly record struct DisplayTarget(string SourceGdiDeviceName, string MonitorDevicePath);

// 인디케이터 배율을 모니터별로 저장하기 위한 모니터 식별자를 구한다.
//
// 식별자는 monitorDevicePath(예: \\?\DISPLAY#DELD0E6#8&566dcac&0&UID256#{...})다. EDID
// 제조사·모델 코드와 연결 포트 인스턴스(UID)가 들어 있어 재부팅해도 안정적이고, EDID가 범용
// 값이거나 시리얼이 엉터리인 모니터도 구분된다. 대가로 같은 모니터를 다른 포트에 꽂으면 새
// 모니터로 인식된다(의도된 동작). Screen.DeviceName(\\.\DISPLAY1)은 부팅마다 다른 모니터에 붙을
// 수 있어 식별자로 쓰지 않고, Screen과 path를 연결하는 데만 쓴다.
internal static class MonitorIdentity
{
    // screenDeviceName(Screen.DeviceName)에 연결된 모니터의 식별자. 못 찾으면 null(=저장하지 않음).
    // 복제 모드처럼 한 source에 target이 여러 개면 경로가 있는 첫 번째 target을 쓴다.
    public static string? Resolve(string screenDeviceName, IReadOnlyList<DisplayTarget> targets)
    {
        foreach (var target in targets)
        {
            if (string.Equals(target.SourceGdiDeviceName, screenDeviceName, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(target.MonitorDevicePath))
            {
                return target.MonitorDevicePath;
            }
        }
        return null;
    }

    // 현재 활성 display path 전체를 조회한다. API 호출이 실패하면 빈 목록(=모든 모니터 식별
    // 실패, 저장 없이 동작)을 돌려준다 — 인디케이터 표시 자체는 막지 않는다.
    public static IReadOnlyList<DisplayTarget> QueryActiveTargets()
    {
        var paths = QueryActivePaths();
        var result = new List<DisplayTarget>(paths.Length);
        foreach (var path in paths)
        {
            var sourceName = new DISPLAYCONFIG_SOURCE_DEVICE_NAME
            {
                header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
                {
                    type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME,
                    size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SOURCE_DEVICE_NAME>(),
                    adapterId = path.sourceInfo.adapterId,
                    id = path.sourceInfo.id,
                },
            };
            if (DisplayConfigGetDeviceInfo(ref sourceName) != ERROR_SUCCESS)
            {
                continue;
            }

            var targetName = new DISPLAYCONFIG_TARGET_DEVICE_NAME
            {
                header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
                {
                    type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                    size = (uint)Marshal.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>(),
                    adapterId = path.targetInfo.adapterId,
                    id = path.targetInfo.id,
                },
            };
            if (DisplayConfigGetDeviceInfo(ref targetName) != ERROR_SUCCESS)
            {
                continue;
            }

            result.Add(new DisplayTarget(sourceName.viewGdiDeviceName ?? "", targetName.monitorDevicePath ?? ""));
        }
        return result;
    }

    private static DISPLAYCONFIG_PATH_INFO[] QueryActivePaths()
    {
        // 버퍼 크기를 얻은 뒤 조회하는 사이에 구성이 바뀌면 ERROR_INSUFFICIENT_BUFFER가 나므로
        // 몇 번 재시도한다.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint pathCount, out uint modeCount) != ERROR_SUCCESS)
            {
                return Array.Empty<DISPLAYCONFIG_PATH_INFO>();
            }

            var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
            var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
            int status = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
            if (status == ERROR_SUCCESS)
            {
                Array.Resize(ref paths, (int)pathCount);
                return paths;
            }
            if (status != ERROR_INSUFFICIENT_BUFFER)
            {
                break;
            }
        }
        return Array.Empty<DISPLAYCONFIG_PATH_INFO>();
    }

    // ---- Win32 (wingdi.h) ----

    private const int ERROR_SUCCESS = 0;
    private const int ERROR_INSUFFICIENT_BUFFER = 122;
    private const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
    private const int DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;
    private const int DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_PATH_SOURCE_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_RATIONAL
    {
        public uint Numerator;
        public uint Denominator;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_PATH_TARGET_INFO
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint outputTechnology;
        public uint rotation;
        public uint scaling;
        public DISPLAYCONFIG_RATIONAL refreshRate;
        public uint scanLineOrdering;
        public int targetAvailable;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_PATH_INFO
    {
        public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
        public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
        public uint flags;
    }

    // mode 정보는 읽지 않지만 QueryDisplayConfig가 버퍼를 요구한다. 실제 크기 64바이트
    // (infoType, id, adapterId 뒤에 48바이트 union, 8바이트 정렬)만 맞춘다.
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    private struct DISPLAYCONFIG_MODE_INFO
    {
        public uint infoType;
        public uint id;
        public LUID adapterId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
    {
        public int type;
        public uint size;
        public LUID adapterId;
        public uint id;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string viewGdiDeviceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
        public uint flags;
        public uint outputTechnology;
        public ushort edidManufactureId;
        public ushort edidProductCodeId;
        public uint connectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string monitorFriendlyDeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string monitorDevicePath;
    }

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(
        uint flags,
        ref uint numPathArrayElements,
        [Out] DISPLAYCONFIG_PATH_INFO[] pathArray,
        ref uint numModeInfoArrayElements,
        [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray,
        IntPtr currentTopologyId);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);
}
