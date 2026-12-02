using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AetherVoice;

internal enum InstallState { Checking, NotInstalled, Installing, Installed, Failed }

// Downloads a private embeddable Python and installs the free, third-party LibreTranslate into it.
internal sealed class LibreTranslateInstaller : IDisposable
{
    private const string PythonUrl = "https://www.python.org/ftp/python/3.11.9/python-3.11.9-embed-amd64.zip";
    private const string GetPipUrl = "https://bootstrap.pypa.io/get-pip.py";
    private const string Languages = "en,ja,fr,de,es,zh,pt";
    private readonly string root;
    private Process? server;

    public InstallState State { get; private set; } = InstallState.Checking;
    public string Detail { get; private set; } = string.Empty;
    public bool ServerRunning => server is { HasExited: false };
    private string PythonExe => Path.Combine(root, "python", "python.exe");
    private string Marker => Path.Combine(root, "installed.ok");

    public LibreTranslateInstaller(string root)
    {
        this.root = root;
        Check();
    }

    public void Check()
    {
        if (State == InstallState.Installing)
            return;
        var ok = File.Exists(PythonExe) && File.Exists(Marker);
        State = ok ? InstallState.Installed : InstallState.NotInstalled;
        Detail = ok ? string.Empty : "Not downloaded yet.";
    }

    public void Install()
    {
        if (State == InstallState.Installing)
            return;
        State = InstallState.Installing;
        _ = Task.Run(async () =>
        {
            try
            {
                await InstallAsync();
                State = InstallState.Installed;
                Detail = string.Empty;
            }
            catch (Exception ex)
            {
                State = InstallState.Failed;
                Detail = "Download failed: " + Tail(ex.Message);
            }
        });
    }

    private async Task InstallAsync()
    {
        var python = Path.Combine(root, "python");
        if (File.Exists(Marker))
            File.Delete(Marker);
        if (Directory.Exists(python))
            Directory.Delete(python, true);
        Directory.CreateDirectory(root);

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        Detail = "Step 1/3: downloading Python runtime...";
        var zip = Path.Combine(root, "python.zip");
        await File.WriteAllBytesAsync(zip, await http.GetByteArrayAsync(PythonUrl));
        ZipFile.ExtractToDirectory(zip, python, true);
        File.Delete(zip);
        foreach (var pth in Directory.GetFiles(python, "python*._pth"))
            File.WriteAllText(pth, File.ReadAllText(pth).Replace("#import site", "import site"));

        Detail = "Step 2/3: installing pip...";
        var getPip = Path.Combine(root, "get-pip.py");
        await File.WriteAllBytesAsync(getPip, await http.GetByteArrayAsync(GetPipUrl));
        await Run($"\"{getPip}\" --no-warn-script-location", 600_000);
        File.Delete(getPip);

        Detail = "Step 3/3: downloading LibreTranslate (several minutes, a few hundred MB)...";
        await Run("-m pip install libretranslate --no-warn-script-location", 3_600_000);
        await Run("-c \"import libretranslate\"", 120_000);
        File.WriteAllText(Marker, "ok");
    }

    public void StartServer()
    {
        if (State != InstallState.Installed || ServerRunning)
            return;
        try
        {
            var info = Info("-c \"from libretranslate.main import main; main()\" --host 127.0.0.1 --port 5000 --load-only "
                + Languages + " --update-models");
            info.RedirectStandardOutput = false;
            info.RedirectStandardError = false;
            server = Process.Start(info);
            Detail = "Local server starting. The first start downloads language models and can take a few minutes.";
        }
        catch (Exception ex)
        {
            Detail = "Could not start LibreTranslate: " + Tail(ex.Message);
        }
    }

    public void StopServer()
    {
        try
        {
            if (ServerRunning)
                server!.Kill(true);
        }
        catch (Exception)
        {
        }
    }

    public void Dispose()
    {
        StopServer();
        server?.Dispose();
    }

    private async Task Run(string args, int timeoutMs)
    {
        using var process = Process.Start(Info(args)) ?? throw new InvalidOperationException("Could not start Python.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var cts = new CancellationTokenSource(timeoutMs);
        try
        {
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            throw new TimeoutException("Timed out.");
        }
        if (process.ExitCode != 0)
            throw new InvalidOperationException(await error + await output);
    }

    private ProcessStartInfo Info(string args)
    {
        var info = new ProcessStartInfo(PythonExe, args)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = root,
        };
        info.Environment["PYTHONUTF8"] = "1";
        return info;
    }

    private static string Tail(string text)
    {
        text = text.Trim();
        return text.Length <= 300 ? text : text[^300..];
    }
}
