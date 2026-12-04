using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml.Linq;
using Xunit;

namespace AetherVoice;

public sealed class VoiceOptionsTests
{
    private static readonly VoiceOption[] Voices =
    [
        new("English female", "en-US", "Female"),
        new("English male", "en-GB", "Male"),
        new("Canadian", "en-CA", "Female"),
        new("Spanish Spain", "es-ES", "Female"),
        new("Spanish Mexico", "es-MX", "Female"),
        new("Spanish Argentina", "es-AR", "Male"),
        new("Japanese female", "ja-JP", "Female"),
        new("Korean female", "ko-KR", "Female"),
        new("Chinese female", "zh-CN", "Female"),
        new("Portuguese male", "pt-BR", "Male"),
    ];

    [Fact]
    public void FiltersVoicesByLanguageAndGender()
    {
        Assert.Equal(new[] { "English male" },
            VoiceOptions.Matching(Voices, "en", "Male").Select(v => v.Name));
        Assert.Equal(3, VoiceOptions.Matching(Voices, "en", "Any").Length);
        Assert.Empty(VoiceOptions.Matching(Voices, "ja", "Male"));
        Assert.Equal("Chinese female", VoiceOptions.Resolve(Voices, "zh", "Any", "")?.Name);
        Assert.Equal("Portuguese male", VoiceOptions.Resolve(Voices, "pt", "Male", "")?.Name);
        Assert.Equal("Korean female", VoiceOptions.Resolve(Voices, "ko", "Any", "")?.Name);
    }

    [Theory]
    [InlineData("en-NA", "English female", "Canadian")]
    [InlineData("en-GB", "English male", null)]
    [InlineData("es-419", "Spanish Mexico", "Spanish Argentina")]
    [InlineData("es-ES", "Spanish Spain", null)]
    public void RegionalVoiceSelectionDoesNotFallBackToOtherRegions(string language, string first, string? second)
    {
        var matches = VoiceOptions.Matching(Voices, language, "Any").Select(v => v.Name).ToArray();
        Assert.Equal(second == null ? new[] { first } : new[] { first, second }, matches);
    }

    [Fact]
    public void ExplicitMissingVoiceDoesNotFallBackToAnother()
    {
        Assert.Equal("English female", VoiceOptions.Resolve(Voices, "en", "Any", "")?.Name);
        Assert.Equal("English male", VoiceOptions.Resolve(Voices, "en", "Male", "English male")?.Name);
        Assert.Null(VoiceOptions.Resolve(Voices, "en", "Male", "English female"));
        Assert.Null(VoiceOptions.Resolve(Voices, "fr", "Any", ""));
    }

    [Fact]
    public void InstalledLanguagesGroupVoicesByActualCulture()
    {
        var installed = VoiceOptions.InstalledLanguages(
        [
            new("First", "en-US", "Female"),
            new("Second", "en-us", "Male"),
            new("Third", "ja-JP", "Female"),
        ]);
        Assert.Equal(2, installed.Length);
        Assert.Equal(2, Assert.Single(installed, v => v.Culture.Equals("en-US", StringComparison.OrdinalIgnoreCase)).VoiceCount);
        Assert.Equal(1, Assert.Single(installed, v => v.Culture == "ja-JP").VoiceCount);
        Assert.Empty(VoiceOptions.InstalledLanguages([]));
    }

    [Fact]
    public void InstallerUsesSelectedCultureAndRejectsUnknownInput()
    {
        var japanese = VoiceLanguageInstaller.Languages.Single(language => language.Culture == "ja-JP");
        var command = VoiceLanguageInstaller.BuildCommand(japanese);
        Assert.Contains("Language.Basic~~~ja-JP~0.0.1.0", command);
        Assert.Contains("Language.TextToSpeech~~~ja-JP~0.0.1.0", command);
        Assert.True(command.IndexOf("Language.Basic", StringComparison.Ordinal) <
                    command.IndexOf("Language.TextToSpeech", StringComparison.Ordinal));
        Assert.Throws<ArgumentException>(() =>
            VoiceLanguageInstaller.BuildCommand(new VoiceInstallLanguage("Invalid", "ja-JP'; exit 0; '")));
    }

    [Theory]
    [InlineData("success", 0)]
    [InlineData("restart", 2)]
    [InlineData("missing", 11)]
    [InlineData("failure", 1)]
    public void InstallerReportsWindowsOutcomes(string outcome, int expected)
    {
        var mock = "function Add-WindowsCapability { param([switch]$Online, [string]$Name) " +
            $"if ('{outcome}' -eq 'missing') {{ throw [System.Runtime.InteropServices.COMException]::new('Source missing', -2146498529) }}; " +
            $"if ('{outcome}' -eq 'failure') {{ throw 'Other error' }}; " +
            $"[pscustomobject]@{{ RestartNeeded = ('{outcome}' -eq 'restart') }} }}; ";
        var language = VoiceLanguageInstaller.Languages.Single(item => item.Culture == "es-ES");
        var mutexName = $"Local\\AetherVoice.Tests.{Guid.NewGuid():N}";
        var script = mock + VoiceLanguageInstaller.BuildCommand(language)
            .Replace("Local\\AetherVoice.WindowsVoiceInstaller", mutexName);
        Assert.Equal(expected, RunInstallerScript(script));
    }

    [Fact]
    public void InstallerDoesNotStartAnotherWindowsInstallation()
    {
        var mutexName = $"Local\\AetherVoice.Tests.{Guid.NewGuid():N}";
        using var mutex = new Mutex(true, mutexName);
        try
        {
            var language = VoiceLanguageInstaller.Languages.Single(item => item.Culture == "es-ES");
            var script = "function Add-WindowsCapability { exit 99 }; " +
                VoiceLanguageInstaller.BuildCommand(language)
                    .Replace("Local\\AetherVoice.WindowsVoiceInstaller", mutexName);
            Assert.Equal(12, RunInstallerScript(script));
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private static int RunInstallerScript(string script)
    {
        var powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
            "WindowsPowerShell", "v1.0", "powershell.exe");
        var info = new ProcessStartInfo(powershell) { UseShellExecute = false, CreateNoWindow = true };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        info.ArgumentList.Add("-EncodedCommand");
        info.ArgumentList.Add(Convert.ToBase64String(Encoding.Unicode.GetBytes(script)));
        using var process = Process.Start(info)!;
        Assert.True(process.WaitForExit(30000));
        return process.ExitCode;
    }

    [Fact]
    public void MissingWindowsFeaturesAreReportedAsInstallationFailure()
    {
        var message = VoiceLanguageInstaller.ResultMessage("Spanish", 11);
        Assert.Contains("failed", message);
        Assert.Contains("0x800f081f", message);
        Assert.Contains("Windows Settings", message);
    }

    [Theory]
    [InlineData("en", "Welcome to Eorzea, Warrior of Light.")]
    [InlineData("en-NA", "Welcome to Eorzea, Warrior of Light.")]
    [InlineData("en-GB", "Welcome to Eorzea, Warrior of Light.")]
    [InlineData("ja", "エオルゼアへようこそ、光の戦士。")]
    [InlineData("ko", "에오르제아에 오신 것을 환영합니다, 빛의 전사여.")]
    [InlineData("fr", "Bienvenue en Éorzéa, Guerrier de la Lumière.")]
    [InlineData("de", "Willkommen in Eorzea, Krieger des Lichts.")]
    [InlineData("es", "Bienvenido a Eorzea, Guerrero de la Luz.")]
    [InlineData("es-419", "Bienvenido a Eorzea, Guerrero de la Luz.")]
    [InlineData("es-ES", "Bienvenido a Eorzea, Guerrero de la Luz.")]
    [InlineData("zh", "欢迎来到艾欧泽亚，光之战士。")]
    [InlineData("pt", "Boas-vindas a Eorzea, Guerreiro da Luz.")]
    public void EverySupportedLanguageHasAnOfflinePreview(string language, string expected) =>
        Assert.Equal(expected, VoiceOptions.Preview(language));

    [Fact]
    public void UnsupportedPreviewDoesNotSilentlyUseAnotherLanguage() =>
        Assert.Throws<ArgumentException>(() => VoiceOptions.Preview("xx"));

    [Theory]
    [InlineData("ja", "Japanese female", "ja-JP", "en", "English female", "en-US")]
    [InlineData("en", "English female", "en-US", "es-419", "Spanish Mexico", "es-MX")]
    [InlineData("es-419", "Spanish Mexico", "es-MX", "es-ES", "Spanish Spain", "es-ES")]
    public void PreviewPromptsUseEachSelectedVoicesCultureAndName(
        string preferredLanguage, string preferredName, string preferredCulture,
        string targetLanguage, string targetName, string targetCulture)
    {
        var preferred = Voices.Single(v => v.Name == preferredName);
        var target = Voices.Single(v => v.Name == targetName);
        var prompts = VoiceOptions.PreviewPrompts(preferred, preferredLanguage, target, targetLanguage);

        AssertPrompt(prompts.Preferred.ToXml(), preferredCulture, preferredName, VoiceOptions.Preview(preferredLanguage));
        AssertPrompt(prompts.Target.ToXml(), targetCulture, targetName, VoiceOptions.Preview(targetLanguage));
    }

    [Fact]
    public void SpeechPromptUsesSelectedVoicesCultureAndName()
    {
        var prompt = VoiceOptions.CreatePrompt(Voices.Single(v => v.Name == "Japanese female"));
        SpeechText.AppendWithNames(prompt, "Cid", "ja");
        prompt.EndVoice();
        AssertPrompt(prompt.ToXml(), "ja-JP", "Japanese female", "Cid");
    }

    private static void AssertPrompt(string markup, string culture, string voiceName, string text)
    {
        var root = XDocument.Parse(markup).Root!;
        Assert.Equal(culture, root.Attribute(XNamespace.Xml + "lang")?.Value);
        var voice = Assert.Single(root.Elements());
        Assert.Equal("voice", voice.Name.LocalName);
        Assert.Equal(voiceName, voice.Attribute("name")?.Value);
        Assert.Equal(text, voice.Value);
    }
}
