using Microsoft.Win32;

namespace ImeIndicator.Tests;

// 실제 HKCU에 쓰는 통합 테스트. 실제 저장 위치를 건드리지 않도록 테스트마다 전용 임시 키를 쓰고,
// 끝나면 지운다.
public sealed class RegistryMonitorScaleStorageTests : IDisposable
{
    private const string TestRootPath = @"Software\ingee\ImeIndicator.Tests";
    private const string MonitorA = @"\\?\DISPLAY#DELD0E6#5&1a2b3c&0&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

    private readonly string _keyPath = $@"{TestRootPath}\{Guid.NewGuid():N}";

    // CreateSubKey가 중간 경로(Software\ingee 등)까지 만들기 때문에, 테스트 키를 지운 뒤
    // 비어 버린 상위 키도 Software\ingee까지 거슬러 올라가며 지운다.
    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);

        foreach (var path in new[] { TestRootPath, @"Software\ingee" })
        {
            bool isEmpty;
            using (var key = Registry.CurrentUser.OpenSubKey(path))
            {
                isEmpty = key is not null && key.SubKeyCount == 0 && key.ValueCount == 0;
            }
            if (!isEmpty)
            {
                return;
            }
            Registry.CurrentUser.DeleteSubKey(path, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void DefaultKeyPath_IsIngeePrefixedUnderHkcuSoftware()
    {
        Assert.Equal(@"Software\ingee\ImeIndicator\MonitorScale", RegistryMonitorScaleStorage.DefaultKeyPath);
    }

    [Fact]
    public void Read_KeyDoesNotExist_ReturnsNull()
    {
        var storage = new RegistryMonitorScaleStorage(_keyPath);

        Assert.Null(storage.Read(MonitorA));
    }

    // 값 이름에 monitorDevicePath의 '\'가 그대로 들어가도 저장·조회가 돼야 한다.
    [Fact]
    public void Write_ThenRead_RoundTripsAsDword()
    {
        var storage = new RegistryMonitorScaleStorage(_keyPath);

        storage.Write(MonitorA, 300);

        Assert.Equal(300, storage.Read(MonitorA));
        using var key = Registry.CurrentUser.OpenSubKey(_keyPath);
        Assert.Equal(RegistryValueKind.DWord, key!.GetValueKind(MonitorA));
    }

    [Fact]
    public void Write_Twice_OverwritesValue()
    {
        var storage = new RegistryMonitorScaleStorage(_keyPath);

        storage.Write(MonitorA, 200);
        storage.Write(MonitorA, 100);

        Assert.Equal(100, storage.Read(MonitorA));
    }

    // 사용자가 손으로 문자열 값을 넣는 등 DWORD가 아니면 "값 없음"으로 본다.
    [Fact]
    public void Read_NonDwordValue_ReturnsNull()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(_keyPath))
        {
            key.SetValue(MonitorA, "200", RegistryValueKind.String);
        }
        var storage = new RegistryMonitorScaleStorage(_keyPath);

        Assert.Null(storage.Read(MonitorA));
    }
}
