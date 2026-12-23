using System.Reflection;

namespace PulpyLauncher;

public class MainForm : Form
{
    private readonly Button _installButton;
    private readonly Button _openButton;
    private readonly Label _statusLabel;
    private readonly ProgressBar _progress;

    private static readonly Color Bg = Color.FromArgb(14, 14, 14);
    private static readonly Color Panel = Color.FromArgb(24, 24, 24);
    private static readonly Color Line = Color.FromArgb(60, 60, 60);
    private static readonly Color Muted = Color.FromArgb(150, 150, 150);

    public MainForm()
    {
        Text = "Pulpy Visual — установка";
        ClientSize = new Size(760, 440);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        Font = new Font("Segoe UI", 9f);

        var logo = new PictureBox
        {
            Image = LoadEmbeddedImage("assets.logo.png"),
            SizeMode = PictureBoxSizeMode.Zoom,
            Location = new Point(28, 28),
            Size = new Size(56, 56),
            BackColor = Color.Transparent
        };

        var title = new Label
        {
            Text = Config.AppTitle,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 20f, FontStyle.Bold),
            Location = new Point(96, 28),
            AutoSize = true
        };
        var subtitle = new Label
        {
            Text = Config.AppSubtitle,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9f),
            Location = new Point(98, 66),
            AutoSize = true
        };

        var card = new Panel
        {
            BackColor = Panel,
            Location = new Point(28, 110),
            Size = new Size(704, 230),
            BorderStyle = BorderStyle.None
        };
        card.Paint += (_, e) => e.Graphics.DrawRectangle(new Pen(Line), 0, 0, card.Width - 1, card.Height - 1);

        var versionLabel = new Label
        {
            Text = $"Версия игры: {Config.MinecraftVersion}  ·  Fabric Loader {Config.FabricLoaderVersion}",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Location = new Point(20, 18),
            AutoSize = true
        };
        var hint = new Label
        {
            Text = "Установщик добавит Fabric в твой обычный лаунчер Minecraft и положит Pulpy Visual в mods.\n" +
                   "Запусти игру через официальный лаунчер Minecraft, выбрав профиль Fabric, как обычно.",
            ForeColor = Muted,
            Location = new Point(20, 46),
            Size = new Size(664, 40)
        };

        _installButton = MakeButton("Установить / обновить мод", new Point(20, 100), new Size(300, 42));
        _installButton.Click += InstallButton_Click;

        _openButton = MakeButton("Открыть Minecraft", new Point(334, 100), new Size(300, 42));
        _openButton.Click += (_, _) => Installer.OpenOfficialLauncher();

        _progress = new ProgressBar
        {
            Location = new Point(20, 156),
            Size = new Size(664, 8),
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 0,
            Visible = false
        };

        _statusLabel = new Label
        {
            Text = "Готов к установке.",
            ForeColor = Muted,
            Location = new Point(20, 176),
            Size = new Size(664, 40)
        };

        card.Controls.Add(versionLabel);
        card.Controls.Add(hint);
        card.Controls.Add(_installButton);
        card.Controls.Add(_openButton);
        card.Controls.Add(_progress);
        card.Controls.Add(_statusLabel);

        var links = new FlowLayoutPanel
        {
            Location = new Point(28, 360),
            Size = new Size(704, 30),
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Bg
        };
        links.Controls.Add(MakeLink("Discord", Config.DiscordUrl));
        links.Controls.Add(MakeSeparator());
        links.Controls.Add(MakeLink("Сайт", Config.SiteUrl));
        links.Controls.Add(MakeSeparator());
        links.Controls.Add(MakeLink("Магазин", Config.ShopUrl));

        Controls.Add(logo);
        Controls.Add(title);
        Controls.Add(subtitle);
        Controls.Add(card);
        Controls.Add(links);
    }

    private static Button MakeButton(string text, Point location, Size size)
    {
        var b = new Button
        {
            Text = text,
            Location = location,
            Size = size,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 34, 34),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Line;
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(46, 46, 46);
        return b;
    }

    private static LinkLabel MakeLink(string text, string url)
    {
        var l = new LinkLabel
        {
            Text = text,
            LinkColor = Color.White,
            ActiveLinkColor = Color.Gainsboro,
            VisitedLinkColor = Color.White,
            AutoSize = true,
            Margin = new Padding(0, 4, 14, 0)
        };
        l.Click += (_, _) => Installer.OpenUrl(url);
        return l;
    }

    private static Label MakeSeparator() => new Label
    {
        Text = "·",
        ForeColor = Muted,
        AutoSize = true,
        Margin = new Padding(0, 4, 14, 0)
    };

    private static Image? LoadEmbeddedImage(string suffix)
    {
        var asm = Assembly.GetExecutingAssembly();
        string? name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (name is null) return null;
        using var stream = asm.GetManifestResourceStream(name);
        return stream is null ? null : Image.FromStream(stream);
    }

    private async void InstallButton_Click(object? sender, EventArgs e)
    {
        _installButton.Enabled = false;
        _openButton.Enabled = false;
        _progress.Visible = true;
        _progress.MarqueeAnimationSpeed = 30;
        _statusLabel.ForeColor = Muted;

        var progress = new Progress<string>(msg => _statusLabel.Text = msg);
        try
        {
            await Installer.InstallAllAsync(progress);
            _statusLabel.ForeColor = Color.FromArgb(150, 230, 150);
        }
        catch (Exception ex)
        {
            _statusLabel.ForeColor = Color.FromArgb(230, 150, 150);
            _statusLabel.Text = ex.Message;
        }
        finally
        {
            _progress.MarqueeAnimationSpeed = 0;
            _progress.Visible = false;
            _installButton.Enabled = true;
            _openButton.Enabled = true;
        }
    }
}
