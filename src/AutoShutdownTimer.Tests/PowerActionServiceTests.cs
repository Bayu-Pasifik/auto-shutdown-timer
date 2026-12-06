using AutoShutdownTimer.Core.Power;

namespace AutoShutdownTimer.Tests;

public class PowerActionServiceTests
{
    [Fact]
    public void FakePower_RecordsCalls_ForCoordinatorTests()
    {
        var p = new FakePower();
        IPowerActionService svc = p;
        svc.Execute(PowerAction.Sleep, true);
        Assert.Equal([(PowerAction.Sleep, true)], p.Calls);
    }

    [Fact]
    public void RealService_ImplementsInterface_WithoutExecutingAnything()
    {
        // Sengaja tidak memanggil Execute: itu akan mematikan mesin pengembang.
        IPowerActionService svc = new PowerActionService();
        Assert.NotNull(svc);
    }
}
