using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LoDHeroPreferencesAnalyzer;

internal sealed record HeroDefinition(string Name, string[] Aliases);
internal sealed record HeroCatalog(Dictionary<string, HeroDefinition> Heroes)
{
    public Dictionary<string, string> BuildAliases()
    {
        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, hero) in Heroes)
        {
            if (string.IsNullOrWhiteSpace(id) || hero is null ||
                string.IsNullOrWhiteSpace(hero.Name) || hero.Aliases is null)
                throw new InvalidDataException("Invalid hero catalog entry.");
            Add(hero.Name, id);
            foreach (var alias in hero.Aliases) Add(alias, id);
        }
        return aliases;

        void Add(string alias, string id)
        {
            if (string.IsNullOrWhiteSpace(alias))
                throw new InvalidDataException("Empty hero alias.");
            if (aliases.TryGetValue(alias, out var previous) && previous != id)
                throw new InvalidDataException($"Ambiguous hero alias: {alias}");
            aliases[alias] = id;
        }
    }
}

internal sealed record SkinCatalog(string[] HeroesWithSkins, string[] HeroesReviewed);
internal enum SkinStatus { Available, Unavailable, Unknown }
internal sealed record HeroResult(string Name, int Count, SkinStatus Status);
internal sealed record Report(int Total, int Ignored, HeroResult[] Heroes)
{
    public string Header => $"LoD replays with a selected hero: {Total}\r\nUnique heroes played: {Heroes.Count(hero => hero.Count > 0)}\r\nTotal heroes listed: {Heroes.Length}\r\nIgnored .w3g files: {Ignored}\r\n\r\nAll heroes:\r\n";
    public string Legend => "\r\n[+] Skins available | [−] No skins available | [?] Unknown hero / skin status\r\n";

    public string FormatRow(HeroResult hero)
    {
        var marker = hero.Status switch
        {
            SkinStatus.Available => "[+]",
            SkinStatus.Unavailable => "[−]",
            _ => "[?]"
        };
        var percent = (Total == 0 ? 0.0 : 100.0 * hero.Count / Total).ToString("0.##", CultureInfo.InvariantCulture);
        return $"{marker} {hero.Name} — {hero.Count} ({percent}%)\r\n";
    }
}

internal static class CatalogJson
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static HeroCatalog ReadHeroes(string json)
    {
        var catalog = JsonSerializer.Deserialize<HeroCatalog>(json, Options);
        if (catalog?.Heroes is null || catalog.Heroes.Count == 0)
            throw new InvalidDataException("Missing hero catalog.");
        _ = catalog.BuildAliases();
        return catalog;
    }

    public static SkinCatalog ReadSkins(string json)
    {
        var catalog = JsonSerializer.Deserialize<SkinCatalog>(json, Options);
        if (catalog?.HeroesWithSkins is null || catalog.HeroesReviewed is null ||
            catalog.HeroesWithSkins.Except(catalog.HeroesReviewed, StringComparer.Ordinal).Any())
            throw new InvalidDataException("Invalid skin catalog.");
        return catalog;
    }
}

internal static class ReplayAnalyzer
{
    private static readonly Regex ReplayPattern = new(
        @"\AReplay_(?<date>[0-9]{4}_[0-9]{2}_[0-9]{2}_[0-9]{4})_(?<hero>.+?)_LoD_(?<version>.+)\.w3g\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string? ParseHero(string filename)
    {
        var match = ReplayPattern.Match(Path.GetFileName(filename));
        if (!match.Success || !DateTime.TryParseExact(match.Groups["date"].Value,
            "yyyy_MM_dd_HHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return null;

        var hero = match.Groups["hero"].Value.Trim();
        return hero.Length == 0 ||
            hero.Equals("NoHero", StringComparison.OrdinalIgnoreCase) ||
            hero.Equals("No Hero", StringComparison.OrdinalIgnoreCase) ||
            hero.Equals("Observer", StringComparison.OrdinalIgnoreCase) ||
            hero.Equals("DM", StringComparison.OrdinalIgnoreCase)
            ? null : hero;
    }

    public static IEnumerable<string> EnumerateReplays(string replayFolder) =>
        Directory.EnumerateFiles(replayFolder, "*.w3g", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = false,
            AttributesToSkip = FileAttributes.ReparsePoint,
            MatchCasing = MatchCasing.CaseInsensitive
        });

    public static Report Analyze(IEnumerable<string> filenames, HeroCatalog heroes, SkinCatalog skins)
    {
        var aliases = heroes.BuildAliases();
        var withSkins = skins.HeroesWithSkins.ToHashSet(StringComparer.Ordinal);
        var reviewed = skins.HeroesReviewed.ToHashSet(StringComparer.Ordinal);
        var known = new Dictionary<string, int>(StringComparer.Ordinal);
        var unknown = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var ignored = 0;
        foreach (var filename in filenames)
        {
            var name = ParseHero(filename);
            if (name is null) { ignored++; continue; }

            if (aliases.TryGetValue(name, out var id))
                known[id] = known.GetValueOrDefault(id) + 1;
            else
                unknown[name] = unknown.GetValueOrDefault(name) + 1;
        }

        var rows = heroes.Heroes.Select(x => new HeroResult(x.Value.Name, known.GetValueOrDefault(x.Key),
                withSkins.Contains(x.Key) ? SkinStatus.Available :
                reviewed.Contains(x.Key) ? SkinStatus.Unavailable : SkinStatus.Unknown))
            .Concat(unknown.Select(x => new HeroResult(x.Key, x.Value, SkinStatus.Unknown)))
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return new Report(rows.Sum(x => x.Count), ignored, rows);
    }
}
