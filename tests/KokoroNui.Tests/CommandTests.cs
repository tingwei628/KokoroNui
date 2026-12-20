namespace KokoroNui.Tests;

public class CommandTests
{
    [Fact]
    public void RejectsUnknownCommands() => Assert.Equal(2, Command.Run(["unknown"]));
}
