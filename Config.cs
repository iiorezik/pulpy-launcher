namespace PulpyLauncher;

/// <summary>
/// Здесь настройки лаунчера. Поменяй ссылки под себя перед сборкой.
/// </summary>
internal static class Config
{
    public const string AppTitle = "PULPY VISUAL";
    public const string AppSubtitle = "ЛУЧШИЕ ВИЗУАЛЫ ДЛЯ MINECRAFT";

    // Версия игры и Fabric, под которую собран мод (совпадает с gradle.properties мода).
    public const string MinecraftVersion = "1.21.4";
    public const string FabricLoaderVersion = "0.16.10";

    // Прямая ссылка на .jar мода — та же, что указана в DOWNLOAD_URL на сайте (GitHub Releases).
    public const string ModDownloadUrl = "https://github.com/iiorezik/my-mod/releases/download/1.0.0/pulpy-visual-1.0.0.jar";
    public const string ModJarFileName = "pulpy-visual-1.0.0.jar";

    // Ссылки внизу окна.
    public const string SiteUrl = "https://pulpy-site.nubikpenn58.workers.dev";
    public const string DiscordUrl = "https://discord.gg/2KK3BseTjW";
    public const string ShopUrl = "https://pulpy-site.nubikpenn58.workers.dev/#shop";
}
