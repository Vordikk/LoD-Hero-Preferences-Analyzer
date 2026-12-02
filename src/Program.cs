using System.Net.Http;
using System.Diagnostics;
using System.Reflection;

namespace LoDHeroPreferencesAnalyzer;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private const string HeroCatalogUrl =
        "https://raw.githubusercontent.com/Vordikk/LoD-Hero-Preferences-Analyzer/main/data/heroes.json";
    private static readonly string SettingsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LoDHeroPreferencesAnalyzer");
    private static readonly string FolderFile = Path.Combine(SettingsFolder, "warcraft-folder.txt");
    private static readonly string HeroCache = Path.Combine(SettingsFolder, "heroes.json");

    private readonly TextBox folder = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly Button browse = new() { Text = "Browse...", AutoSize = true };
    private readonly Button analyze = new() { Text = "Calculate my preferences", AutoSize = true };
    private readonly Button copy = new() { Text = "Copy results", AutoSize = true, Enabled = false };
    private readonly RichTextBox output = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, DetectUrls = false,
        ScrollBars = RichTextBoxScrollBars.Both, WordWrap = false,
        BackColor = SystemColors.Window
    };
    private readonly Task<HeroCatalog> heroCatalog;
    private readonly SkinCatalog skins;

    public MainForm()
    {
        Text = $"LoD Hero Preferences Analyzer {ReleaseChecker.CurrentVersion.ToString(3)}";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(680, 480);
        MinimumSize = new Size(460, 300);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(12),
            ColumnCount = 1, RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var folderRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, RowCount = 1
        };
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        folderRow.Controls.Add(folder, 0, 0);
        folderRow.Controls.Add(browse, 1, 0);
        layout.Controls.Add(new Label { Text = "Warcraft III folder", AutoSize = true }, 0, 0);
        layout.Controls.Add(folderRow, 0, 1);
        layout.Controls.Add(output, 0, 2);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        buttons.Controls.Add(analyze);
        buttons.Controls.Add(copy);
        layout.Controls.Add(buttons, 0, 3);
        Controls.Add(layout);

        folder.Text = ReadOptional(FolderFile) ?? "";
        output.Text = "Select your Warcraft III folder and calculate your preferences.";
        browse.Click += (_, _) => Browse();
        analyze.Click += async (_, _) => await AnalyzeAsync();
        copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(output.Text, TextDataFormat.UnicodeText); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Cannot copy results"); }
        };

        skins = CatalogJson.ReadSkins(ReadEmbedded("skins.json"));
        heroCatalog = LoadHeroesAsync();
        Shown += async (_, _) => await CheckForUpdatesAsync();
    }

    private async Task CheckForUpdatesAsync()
    {
        var latest = await ReleaseChecker.GetLatestAsync();
        if (latest is null || IsDisposed || Disposing || !IsHandleCreated) return;

        var answer = MessageBox.Show(this,
            $"A new version ({latest.ToString(3)}) is available.\n" +
            $"Your version: {ReleaseChecker.CurrentVersion.ToString(3)}.\n\n" +
            "Open the download page?", "Update available",
            MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        try
        {
            Process.Start(new ProcessStartInfo(ReleaseChecker.DownloadPage) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Cannot open the download page:\n" + ex.Message, Text);
        }
    }

    private void Browse()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select the Warcraft III folder",
            SelectedPath = Directory.Exists(folder.Text) ? folder.Text : ""
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        folder.Text = dialog.SelectedPath;
        SaveOptional(FolderFile, folder.Text);
        output.Clear();
        copy.Enabled = false;
    }

    private async Task AnalyzeAsync()
    {
        if (string.IsNullOrWhiteSpace(folder.Text))
        {
            MessageBox.Show(this, "Select your Warcraft III folder first.", Text);
            return;
        }
        var replayFolder = Path.Combine(folder.Text, "Replay");
        if (!Directory.Exists(replayFolder))
        {
            MessageBox.Show(this, "Replay folder not found:\n" + replayFolder, Text);
            return;
        }

        analyze.Enabled = browse.Enabled = copy.Enabled = false;
        output.Text = "Analyzing...";
        try
        {
            var heroes = await heroCatalog;
            var report = await Task.Run(() => ReplayAnalyzer.Analyze(
                ReplayAnalyzer.EnumerateReplays(replayFolder),
                heroes, skins));
            if (IsDisposed) return;
            ShowReport(report);
            copy.Enabled = true;
        }
        catch (Exception ex)
        {
            if (!IsDisposed) output.Text = "Cannot analyze replays: " + ex.Message;
        }
        finally
        {
            if (!IsDisposed) analyze.Enabled = browse.Enabled = true;
        }
    }

    private void ShowReport(Report report)
    {
        output.Clear();
        Append(report.Header, SystemColors.WindowText);
        foreach (var row in report.Heroes)
        {
            var color = row.Status switch
            {
                SkinStatus.Unavailable => Color.Firebrick,
                SkinStatus.Unknown => Color.DarkGoldenrod,
                _ => SystemColors.WindowText
            };
            Append(report.FormatRow(row), color);
        }
        if (report.Heroes.Length == 0)
            Append("(none)\r\n", SystemColors.WindowText);
        Append(report.Legend, SystemColors.WindowText);
        output.Select(0, 0);
        output.ScrollToCaret();
    }

    private void Append(string text, Color color)
    {
        output.Select(output.TextLength, 0);
        output.SelectionColor = color;
        output.AppendText(text);
    }

    private static async Task<HeroCatalog> LoadHeroesAsync()
    {
        // Only a fixed public catalog URL is requested. No game/player data is sent.
        var fallback = CatalogJson.ReadHeroes(ReadEmbedded("heroes.json"));
        try
        {
            var cached = ReadOptional(HeroCache);
            if (cached is not null) fallback = CatalogJson.ReadHeroes(cached);
        }
        catch (Exception) { /* Ignore malformed cached catalogs. */ }

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            var json = await client.GetStringAsync(HeroCatalogUrl);
            var catalog = CatalogJson.ReadHeroes(json);
            SaveOptional(HeroCache, json);
            return catalog;
        }
        catch (Exception) { return fallback; }
    }

    private static string ReadEmbedded(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidDataException("Missing bundled resource: " + name);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string? ReadOptional(string path)
    {
        try { return File.ReadAllText(path); }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private static void SaveOptional(string path, string value)
    {
        try
        {
            Directory.CreateDirectory(SettingsFolder);
            File.WriteAllText(path, value);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
