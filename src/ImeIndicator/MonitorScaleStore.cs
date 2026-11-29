using System.Security;
using Microsoft.Win32;

namespace ImeIndicator;

// 모니터 식별자(monitorDevicePath) 하나에 대한 인디케이터 배율 원시 값(%)을 읽고 쓰는 저장소.
// 값 해석과 실패 처리 정책은 MonitorScaleStore가 맡고, 구현은 저장 매체 접근만 한다.
internal interface IMonitorScaleStorage
{
    // 값이 없거나 해석할 수 없는 형식이면 null.
    int? Read(string monitorId);

    void Write(string monitorId, int percent);
}

// HKCU 레지스트리 저장소. 관리자 권한이 필요 없고 exe 위치(release/ 폴더 교체)와 무관하다.
// 값 이름 = 모니터 식별자, 값 = REG_DWORD(100/200/300).
internal sealed class RegistryMonitorScaleStorage : IMonitorScaleStorage
{
    // 시스템에 남는 자원 이름은 ingee로 시작한다는 규칙 적용.
    public const string DefaultKeyPath = @"Software\ingee\ImeIndicator\MonitorScale";

    private readonly string _keyPath;

    public RegistryMonitorScaleStorage(string keyPath = DefaultKeyPath)
    {
        _keyPath = keyPath;
    }

    public int? Read(string monitorId)
    {
        using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
        return key?.GetValue(monitorId) is int percent ? percent : null;
    }

    public void Write(string monitorId, int percent)
    {
        using var key = Registry.CurrentUser.CreateSubKey(_keyPath);
        key.SetValue(monitorId, percent, RegistryValueKind.DWord);
    }
}

// 모니터별 인디케이터 배율을 불러오고 저장한다.
// - 식별자가 null(식별 실패)인 모니터는 저장소를 건드리지 않는다. 대체 식별자로 엉뚱한 모니터가
//   배율을 물려받는 것을 막기 위함이다. 그 모니터의 배율은 호출자 쪽 메모리에만 남는다.
// - 저장소 접근에 실패해도 예외를 밖으로 내지 않는다(IPC/훅 실패와 같은 방어적 처리).
internal sealed class MonitorScaleStore
{
    private readonly IMonitorScaleStorage _storage;

    public MonitorScaleStore(IMonitorScaleStorage storage)
    {
        _storage = storage;
    }

    public IndicatorScale Load(string? monitorId)
    {
        if (monitorId is null)
        {
            return IndicatorScale.Default;
        }

        try
        {
            return IndicatorScale.FromStored(_storage.Read(monitorId));
        }
        catch (Exception e) when (IsStorageFailure(e))
        {
            return IndicatorScale.Default;
        }
    }

    public void Save(string? monitorId, IndicatorScale scale)
    {
        if (monitorId is null)
        {
            return;
        }

        try
        {
            _storage.Write(monitorId, scale.Percent);
        }
        catch (Exception e) when (IsStorageFailure(e))
        {
        }
    }

    private static bool IsStorageFailure(Exception e) =>
        e is IOException or UnauthorizedAccessException or SecurityException;
}
