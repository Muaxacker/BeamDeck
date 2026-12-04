using BeamDeck.Desktop.Services;
using Xunit;

namespace BeamDeck.Desktop.Tests;

public class CommandValidatorTests
{
    [Theory]
    [InlineData("""{"commandId":"c1","action":"next"}""", "next")]
    [InlineData("""{"commandId":"c2","action":"prev"}""", "prev")]
    [InlineData("""{"commandId":"c3","action":"goto","slide":5}""", "goto")]
    [InlineData("""{"action":"laserMove","dx":25,"dy":-30}""", "laserMove")]
    [InlineData("""{"action":"laserSize","size":48}""", "laserSize")]
    [InlineData("""{"action":"laserToggle","active":true}""", "laserToggle")]
    public void ValidCommands_PassValidation(string json, string expectedAction)
    {
        var ok = CommandValidator.TryParseAndValidate(json, out var req, out var err);
        Assert.True(ok, err);
        Assert.NotNull(req);
        Assert.Equal(expectedAction, req!.Action);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-json")]
    [InlineData("[]")]
    [InlineData("""{"action":"unknownAction"}""")]
    [InlineData("""{"action":"goto"}""")]
    [InlineData("""{"action":"goto","slide":0}""")]
    [InlineData("""{"action":"goto","slide":10001}""")]
    [InlineData("""{"action":"laserMove","dx":999,"dy":0}""")]
    [InlineData("""{"action":"laserSize","size":8}""")]
    [InlineData("""{"action":"laserSize","size":200}""")]
    [InlineData("""{"action":"laserToggle","active":"yes"}""")]
    public void InvalidCommands_FailValidation(string json)
    {
        var ok = CommandValidator.TryParseAndValidate(json, out var req, out var err);
        Assert.False(ok);
        Assert.Null(req);
        Assert.False(string.IsNullOrWhiteSpace(err));
    }
}
