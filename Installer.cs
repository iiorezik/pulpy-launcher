using System.Diagnostics;
using System.Text.Json;

namespace PulpyLauncher;

/// <summary>
/// Вся установка идёт через официальный установщик FabricMC (fabric-installer.jar) —
/// тот же самый файл, который предлагает сам сайт fabricmc.net. Мы просто скачиваем
/// его и запускаем автоматически, с нужной версией игры и загрузчика, а потом кладём
/// наш .jar в папку mods того же .minecraft. Это ровно те же шаги, что человек делает
/// руками по инструкции, только без ручных кликов.
/// </summary>
internal static class Installer
{
    private static readonly HttpClient Http = new HttpClient
    {
        Timeout = TimeSpan.FromMinutes(5)
    };

    public static string MinecraftDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");

    /// <summary>Ищет java.exe: сначала в PATH, потом в типовых папках установки Java и в рантайме самого Minecraft.</summary>
    public static string? FindJava()
    {
        if (TryRun("java", "-version")) return "java";

        var candidates = new List<string>();
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        foreach (var vendor in new[] { "Eclipse Adoptium", "Java", "Microsoft\\jdk-21.0.1.12-hotspot" })
        {
            string dir = Path.Combine(pf, vendor);
            if (Directory.Exists(dir))
            {
                foreach (var sub in Directory.GetDirectories(dir))
                {
                    string exe = Path.Combine(sub, "bin", "javaw.exe");
                    if (File.Exists(exe)) candidates.Add(exe);
                }
            }
        }
        // Java, которую устанавливает сам официальный лаунчер Minecraft.
        string mcRuntime = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Packages");
        if (Directory.Exists(mcRuntime))
        {
            try
            {
                foreach (var pkg in Directory.GetDirectories(mcRuntime, "Microsoft.4297127D64EC6*"))
                {
                    string runtimeRoot = Path.Combine(pkg, "LocalCache", "Local", "runtime");
                    if (Directory.Exists(runtimeRoot))
                    {
                        var found = Directory.GetFiles(runtimeRoot, "javaw.exe", SearchOption.AllDirectories);
                        candidates.AddRange(found);
                    }
                }
            }
            catch { /* нет доступа — пропускаем */ }
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    private static bool TryRun(string exe, string args)
    {
        try
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p is null) return false;
            p.WaitForExit(5000);
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Узнаёт у FabricMC свежую ссылку на официальный установщик (чтобы не хардкодить версию).</summary>
    public static async Task<string> GetLatestInstallerUrlAsync()
    {
        string json = await Http.GetStringAsync("https://meta.fabricmc.net/v2/versions/installer");
        using var doc = JsonDocument.Parse(json);
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            if (item.TryGetProperty("stable", out var stable) && stable.GetBoolean())
                return item.GetProperty("url").GetString()!;
        }
        // на случай если вдруг нет помеченных stable — берём первую запись
        return doc.RootElement[0].GetProperty("url").GetString()!;
    }

    public static async Task<string> DownloadFileAsync(string url, string destPath, IProgress<string>? status = null)
    {
        status?.Report($"Скачиваю {Path.GetFileName(destPath)}…");
        Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
        byte[] data = await Http.GetByteArrayAsync(url);
        await File.WriteAllBytesAsync(destPath, data);
        return destPath;
    }

    /// <summary>Запускает официальный установщик Fabric в тихом режиме — он сам создаёт профиль в обычном лаунчере.</summary>
    public static async Task RunFabricInstallerAsync(string javaExe, string installerJar, string mcDir, IProgress<string> status)
    {
        status.Report("Устанавливаю Fabric (через официальный установщик FabricMC)…");
        var psi = new ProcessStartInfo(javaExe,
            $"-jar \"{installerJar}\" client -mcversion {Config.MinecraftVersion} -loader {Config.FabricLoaderVersion} -dir \"{mcDir}\"")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi) ?? throw new Exception("Не удалось запустить установщик Fabric.");
        string stdout = await p.StandardOutput.ReadToEndAsync();
        string stderr = await p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        if (p.ExitCode != 0)
            throw new Exception("Установщик Fabric завершился с ошибкой:\n" + stdout + "\n" + stderr);
    }

    public static async Task InstallModAsync(string mcDir, IProgress<string> status)
    {
        status.Report("Скачиваю Pulpy Visual…");
        string modsDir = Path.Combine(mcDir, "mods");
        Directory.CreateDirectory(modsDir);

        // убираем старые версии мода, чтобы не копились дубли
        foreach (var old in Directory.GetFiles(modsDir, "pulpy-visual*.jar"))
        {
            try { File.Delete(old); } catch { /* файл может быть занят — не критично */ }
        }

        await DownloadFileAsync(Config.ModDownloadUrl, Path.Combine(modsDir, Config.ModJarFileName), status);
    }

    /// <summary>Полная установка одной кнопкой: Java → официальный установщик Fabric → наш .jar.</summary>
    public static async Task InstallAllAsync(IProgress<string> status)
    {
        string? java = FindJava();
        if (java is null)
            throw new Exception("Не нашёл Java на компьютере. Установи Java (java.com) или один раз открой официальный лаунчер Minecraft, чтобы он скачал свою версию Java, и попробуй снова.");

        string mcDir = MinecraftDir;
        Directory.CreateDirectory(mcDir);

        string installerUrl = await GetLatestInstallerUrlAsync();
        string tmpDir = Path.Combine(Path.GetTempPath(), "PulpyLauncher");
        string installerJar = await DownloadFileAsync(installerUrl, Path.Combine(tmpDir, "fabric-installer.jar"), status);

        await RunFabricInstallerAsync(java, installerJar, mcDir, status);
        await InstallModAsync(mcDir, status);

        status.Report("Готово! Открой обычный лаунчер Minecraft, выбери профиль «fabric-loader-" + Config.MinecraftVersion + "» и нажми Play.");
    }

    /// <summary>Открывает официальный лаунчер Minecraft, если найдёт его, иначе просто открывает страницу Microsoft Store/сайта.</summary>
    public static void OpenOfficialLauncher()
    {
        try
        {
            // Стандартный протокол официального лаунчера (версия из Microsoft Store).
            Process.Start(new ProcessStartInfo("minecraft://") { UseShellExecute = true });
        }
        catch
        {
            OpenUrl("https://www.minecraft.net/download");
        }
    }

    public static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch { /* если браузер не нашёлся — молча игнорируем */ }
    }
}
