using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace AetherVoice;

internal sealed record VoiceInstallLanguage(string Name, string Culture);

internal sealed class VoiceLanguageInstaller : IDisposable
{
    public static readonly VoiceInstallLanguage[] Languages =
    [
        new("English (United States)", "en-US"),
        new("English (Canada)", "en-CA"),
        new("English (United Kingdom)", "en-GB"),
        new("Japanese", "ja-JP"),
        new("Korean", "ko-KR"),
        new("French (France)", "fr-FR"),
        new("French (Canada)", "fr-CA"),
        new("German (Germany)", "de-DE"),
        new("Spanish (Spain)", "es-ES"),
        new("Spanish (Mexico)", "es-MX"),
        new("Chinese (Simplified)", "zh-CN"),
        new("Chinese (Traditional, Taiwan)", "zh-TW"),
        new("Chinese (Traditional, Hong Kong)", "zh-HK"),
        new("Portuguese (Brazil)", "pt-BR"),
        new("Portuguese (Portugal)", "pt-PT"),
    ];

    private Process? process;
    private string installingName = string.Empty;
    public bool Installing => process != null;
    public string Detail { get; private set; } = string.Empty;

    public void Start(VoiceInstallLanguage language)
    {
        if (Installing)
            return;
        var command = BuildCommand(language);
        try
        {
            var executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
                "WindowsPowerShell", "v1.0", "powershell.exe");
            var info = new ProcessStartInfo(executable)
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            info.ArgumentList.Add("-NoProfile");
            info.ArgumentList.Add("-NonInteractive");
            info.ArgumentList.Add("-EncodedCommand");
            info.ArgumentList.Add(Convert.ToBase64String(Encoding.Unicode.GetBytes(command)));
            process = Process.Start(info) ?? throw new InvalidOperationException("Windows did not start the installer.");
            installingName = language.Name;
            Detail = $"Installing {installingName} Windows speech features. This may take several minutes.";
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            Plugin.Log.Error(ex, "Unable to start Windows speech language installer");
            Detail = $"Could not start voice installation: {ex.Message}";
        }
    }

    internal static string BuildCommand(VoiceInstallLanguage language)
    {
        if (!Languages.Contains(language))
            throw new ArgumentException("Unsupported Windows voice language.", nameof(language));

        return "$ErrorActionPreference = 'Stop'; try { " +
            $"$basic = Add-WindowsCapability -Online -Name 'Language.Basic~~~{language.Culture}~0.0.1.0'; " +
            $"$speech = Add-WindowsCapability -Online -Name 'Language.TextToSpeech~~~{language.Culture}~0.0.1.0'; " +
            "if ($basic.RestartNeeded -or $speech.RestartNeeded) { exit 2 }; exit 0 " +
            "} catch { Write-Error $_; exit 1 }";
    }

    public void Update()
    {
        if (process == null || !process.HasExited)
            return;
        var exitCode = process.ExitCode;
        process.Dispose();
        process = null;
        Detail = exitCode switch
        {
            0 => $"{installingName} installation completed. Restart the game to load the new voices.",
            2 => $"{installingName} installation completed. Restart Windows, then the game, to load the new voices.",
            _ => $"{installingName} installation failed (exit code {exitCode}). Check Windows Update and the Windows DISM log.",
        };
        if (exitCode != 0 && exitCode != 2)
            Plugin.Log.Error("Windows speech language installation failed with exit code {ExitCode}", exitCode);
    }

    public void Dispose() => process?.Dispose();
}
