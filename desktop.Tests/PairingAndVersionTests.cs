using BeamDeck.Desktop.Services;
using Xunit;

namespace BeamDeck.Desktop.Tests;

public class PairingAndVersionTests
{
    [Fact]
    public void PairingService_ValidatesAndRotatesTokens()
    {
        var pairing = new PairingService();
        var first = pairing.CurrentToken;
        Assert.Equal(32, first.Length);
        Assert.True(pairing.ValidateToken(first));
        Assert.False(pairing.ValidateToken("wrong-token"));
        Assert.False(pairing.ValidateToken(""));

        string? eventToken = null;
        pairing.TokenRotated += t => eventToken = t;

        var second = pairing.RotateToken();
        Assert.NotEqual(first, second);
        Assert.Equal(second, eventToken);
        Assert.False(pairing.ValidateToken(first));
        Assert.True(pairing.ValidateToken(second));
    }

    [Theory]
    [InlineData("1.0.9", "1.0.10", true)]
    [InlineData("1.0.10", "1.1.0", true)]
    [InlineData("1.9.0", "2.0.0", true)]
    [InlineData("v1.0.5", "v1.0.6", true)]
    [InlineData("1.0.5", "1.0.5", false)]
    [InlineData("1.0.10", "1.0.9", false)]
    public void SemanticVersion_ComparesCorrectly(string older, string newer, bool expectedNewer)
    {
        Assert.True(SemanticVersion.TryParse(older, out var vOld));
        Assert.True(SemanticVersion.TryParse(newer, out var vNew));
        Assert.Equal(expectedNewer, vNew > vOld);
    }

    [Fact]
    public void UpdateChecker_ParsesSha256Sums()
    {
        var sums = """
            aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa  BeamDeck.apk
            bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb  BeamDeck-Setup.exe
            """;
        var hash = UpdateChecker.ParseExpectedHash(sums, "BeamDeck-Setup.exe");
        Assert.Equal("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", hash);
        Assert.Null(UpdateChecker.ParseExpectedHash(sums, "Missing.exe"));
    }
}
