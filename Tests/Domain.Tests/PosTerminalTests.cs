using OnlineShop.Services.Pos.Domain;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class PosTerminalTests
{
    [Fact]
    public void Create_NormalizesCodeAndKeepsTerminalActive()
    {
        var terminal = Terminal.Create(" counter-1 ", "صندوق یک");

        Assert.Equal("COUNTER-1", terminal.Code);
        Assert.Equal("صندوق یک", terminal.Name);
        Assert.True(terminal.IsActive);
    }

    [Fact]
    public void Create_RejectsMissingCodeOrName()
    {
        Assert.Throws<ArgumentException>(() => Terminal.Create(" ", "صندوق"));
        Assert.Throws<ArgumentException>(() => Terminal.Create("C1", " "));
    }
}
