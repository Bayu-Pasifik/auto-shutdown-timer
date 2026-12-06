using AutoShutdownTimer.Core.Settings;
using Microsoft.Win32;

namespace AutoShutdownTimer.Tests;

public class AutostartServiceTests : IDisposable
{
    private readonly string _key = @"Software\AutoShutdownTimerTests\" + Guid.NewGuid().ToString("N");

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(@"Software\AutoShutdownTimerTests", false);

    [Fact]
    public void EnableDisable_WritesAndRemovesRunValue()
    {
        var svc = new AutostartService(_key, "Test");
        Assert.False(svc.IsEnabled);
        svc.Enable(@"C:\Apps\Timer.exe");
        Assert.True(svc.IsEnabled);
        using (var k = Registry.CurrentUser.OpenSubKey(_key))
            Assert.Equal("\"C:\\Apps\\Timer.exe\" --tray", k!.GetValue("Test"));
        svc.Disable();
        Assert.False(svc.IsEnabled);
        svc.Disable(); // idempoten
    }
}
