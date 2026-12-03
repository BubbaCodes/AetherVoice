using Xunit;

namespace AetherVoice;

public sealed class LocalTranslationStartupTests
{
    private const string LocalEndpoint = "http://127.0.0.1:5000/translate";

    [Fact]
    public void StartsOnceWhenInstallationCompletes()
    {
        var startup = new LocalTranslationStartup();
        Assert.False(startup.ShouldStart(false, false, LocalEndpoint));
        Assert.True(startup.ShouldStart(true, false, LocalEndpoint));
        Assert.False(startup.ShouldStart(true, false, LocalEndpoint));
    }

    [Fact]
    public void StartsOnPluginLoadWhenAlreadyInstalled()
    {
        Assert.True(new LocalTranslationStartup().ShouldStart(true, false, LocalEndpoint));
    }

    [Fact]
    public void WaitsUntilBundledServerIsSelected()
    {
        var startup = new LocalTranslationStartup();
        Assert.False(startup.ShouldStart(true, true, LocalEndpoint));
        Assert.False(startup.ShouldStart(true, false, "https://example.com/translate"));
        Assert.True(startup.ShouldStart(true, false, LocalEndpoint));
    }

    [Theory]
    [InlineData("http://127.0.0.1:5000/translate", true)]
    [InlineData("http://localhost:5000/translate", true)]
    [InlineData("http://127.0.0.1:5001/translate", false)]
    [InlineData("https://127.0.0.1:5000/translate", false)]
    [InlineData("https://example.com/translate", false)]
    [InlineData("http://127.0.0.1:5000/translate?key=secret", false)]
    [InlineData("invalid", false)]
    public void RecognizesBundledEndpoint(string endpoint, bool expected)
    {
        Assert.Equal(expected, LocalTranslationStartup.UsesBundledServer(endpoint));
    }
}
