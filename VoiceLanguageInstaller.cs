using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AetherVoice;

internal sealed record VoiceInstallLanguage(string Name, string Culture);

internal sealed class VoiceLanguageInstaller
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
    public static readonly string[] Names = Languages.Select(language => language.Name).ToArray();

    private Task<int>? installation;
    private string installingName = string.Empty;
    public bool Installing => installation != null;
    public string Detail { get; private set; } = string.Empty;

    public void Start(VoiceInstallLanguage language)
    {
        if (Installing)
            return;
        var command = BuildCommand(language);
        installingName = language.Name;
        Detail = $"Installing {installingName}; approve the Windows administrator prompt. Installation can affect game performance.";
        installation = Task.Run(() => RunAsync(command));
    }

    private static async Task<int> RunAsync(string command)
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
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Windows did not start the installer.");
        await process.WaitForExitAsync().ConfigureAwait(false);
        return process.ExitCode;
    }

    public void Update()
    {
        if (installation == null || !installation.IsCompleted)
            return;
        try
        {
            var exitCode = installation.GetAwaiter().GetResult();
            Detail = ResultMessage(installingName, exitCode);
            if (exitCode != 0 && exitCode != 2)
                Plugin.Log.Error("Windows speech language installation failed with exit code {ExitCode}", exitCode);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            Plugin.Log.Error(ex, "Unable to start Windows speech language installer");
            Detail = $"Could not start voice installation: {ex.Message}";
        }
        finally
        {
            installation = null;
        }
    }

    internal static string BuildCommand(VoiceInstallLanguage language)
    {
        if (!Languages.Contains(language))
            throw new ArgumentException("Unsupported Windows voice language.", nameof(language));

        return "$ErrorActionPreference = 'Stop'; " +
            "$mutex = [System.Threading.Mutex]::new($false, 'Local\\AetherVoice.WindowsVoiceInstaller'); " +
            "try { try { $locked = $mutex.WaitOne(0) } catch [System.Threading.AbandonedMutexException] { $locked = $true }; " +
            "if (-not $locked) { exit 12 }; try { " +
            $"$basic = Add-WindowsCapability -Online -Name 'Language.Basic~~~{language.Culture}~0.0.1.0'; " +
            $"$speech = Add-WindowsCapability -Online -Name 'Language.TextToSpeech~~~{language.Culture}~0.0.1.0'; " +
            "if ($basic.RestartNeeded -or $speech.RestartNeeded) { exit 2 }; exit 0 " +
            "} catch { $errorException = $_.Exception; while ($null -ne $errorException) { " +
            "if ($errorException.HResult -eq -2146498529 -or $errorException.Message -match '0x800f081f') { exit 11 }; " +
            "$errorException = $errorException.InnerException }; exit 1 } finally { $mutex.ReleaseMutex() } " +
            "} finally { $mutex.Dispose() }";
    }

    internal static string ResultMessage(string name, int exitCode) =>
        exitCode switch
        {
            0 => $"{name} installation completed. Restart the game to load the new voices.",
            2 => $"{name} installation completed. Restart Windows, then the game, to load the new voices.",
            11 => $"{name} installation failed (0x800f081f): Windows could not find the feature files. Check Windows Update or install the language's text-to-speech feature in Windows Settings.",
            12 => "Another AetherVoice language installation is already running. Wait for it to finish before retrying.",
            _ => $"{name} installation failed (exit code {exitCode}). Check Windows Update and the Windows DISM log.",
        };
}
