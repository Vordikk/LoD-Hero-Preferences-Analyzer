using LoDHeroPreferencesAnalyzer;
using System.Reflection;

var heroes = CatalogJson.ReadHeroes(Read("heroes.json"));
var skins = CatalogJson.ReadSkins(Read("skins.json"));
Check(skins.HeroesWithSkins.Distinct().Count() == 88, "88 unique skin hero IDs");
Check(skins.HeroesWithSkins.All(heroes.Heroes.ContainsKey), "All skin IDs map to heroes");

string[] files =
[
    "Replay_2026_12_02_1608_Kodo Master_LoD_702c.w3g",
    "Replay_2026_11_26_2152_Kodo Master_LoD_702c.w3g",
    "Replay_2026_12_01_0110_Clockwerk Goblin_LoD_702c.w3g",
    "Replay_2026_11_30_1600_Clockwerk Goblin_LoD_702c.w3g",
    "Replay_2026_12_02_0018_Fire Lord_LoD_702c.w3g",
    "Replay_2026_12_01_2306_Morphling_LoD_702c.w3g",
    "Replay_2026_12_01_0134_Rikimaru_LoD_702c.w3g",
    "Replay_2026_12_01_0135_Dirty Assassin_LoD_702c.w3g",
    "Replay_2026_12_01_0136_Bag Bear_LoD_702c.w3g",
    "Replay_2026_12_01_0137_Lone Druid_LoD_702c.w3g",
    "Replay_2026_12_01_0138_New Hero_LoD_702c.w3g",
    "Replay_2026_12_01_0133_NoHero.w3g",
    "Replay_2026_12_01_0133_NoHero_LoD_702c.w3g",
    "Replay_2026_12_01_0133_Observer_LoD_702c.w3g",
    "Replay_2026_12_01_0133_DM_LoD_702c.w3g",
    "Replay_2026_12_01_0133_Fire Lord_Other_1.w3g",
    "Replay_2026_13_01_0133_Fire Lord_LoD_702c.w3g",
    "Replay_2026_12_01_0133_Fire Lord_LoD_702c.w3g.bak"
];

var report = ReplayAnalyzer.Analyze(files, heroes, skins);
Check(report.Total == 11 && report.Ignored == 7 && report.Heroes.Count(x => x.Count > 0) == 8 && report.Heroes.Length == heroes.Heroes.Count + 1, "Totals");
Check(report.Heroes[0].Name == "Clockwerk Goblin", "Alphabetical tie break");
Check(report.Heroes.Single(x => x.Name == "Dirty Assassin").Count == 2, "Aliases");
Check(report.Heroes.Single(x => x.Name == "Bag Bear").Status == SkinStatus.Available, "Bag Bear");
Check(report.Heroes.Single(x => x.Name == "Lone Druid").Status == SkinStatus.Available, "Lone Druid separate");
Check(report.Heroes.Single(x => x.Name == "New Hero").Status == SkinStatus.Unknown, "Unknown hero");
Check(report.FormatRow(report.Heroes[0]).StartsWith("[−]"), "No skins marker");
Check(report.FormatRow(report.Heroes.Single(x => x.Name == "Morphling")).StartsWith("[+]"), "Available marker");
var empty = ReplayAnalyzer.Analyze([], heroes, skins);
Check(empty.Total == 0 && empty.Heroes.Length == heroes.Heroes.Count, "Empty input includes all heroes");
Check(empty.Heroes.All(x => x.Count == 0 && empty.FormatRow(x).Contains("(0%)")), "Zero percentages without division by zero");
Check(empty.Header.Contains("Unique heroes played: 0"), "Zero played heroes in summary");
Check(report.Header.Contains("Unique heroes played: 8"), "Played hero count excludes zero rows");
Check(report.Heroes.SkipWhile(x => x.Count > 0).All(x => x.Count == 0), "Unplayed heroes at end");
Check(report.Heroes.Single(x => x.Name == "Invoker").Status == SkinStatus.Available &&
    report.Heroes.Single(x => x.Name == "Invoker").Count == 0, "Unplayed hero keeps skin marker");
var aliases = heroes.BuildAliases();
Check(heroes.Heroes.Count == 119, "All active heroes");
Check(aliases["Firecry"] == "SpaceOrc" && aliases["Firefly"] == "SpaceOrc", "Space Orc current and legacy names");
Check(aliases["Rylai Crestfall"] == "CM" && aliases["Crystal Maiden"] == "CM", "Full proper name");
Check(aliases["Darkterror"] == "Void", "Primary proper name");
Check(!aliases.ContainsKey("Batman") && !aliases.ContainsKey("Merlini"), "Exclude rare alternate names");
var renamed = ReplayAnalyzer.Analyze([
    "Replay_2026_12_02_1200_Space Orc_LoD_702c.w3g",
    "Replay_2026_12_02_1201_Firecry_LoD_702c.w3g",
    "Replay_2026_12_02_1202_Firefly_LoD_702c.w3g"
], heroes, skins);
Check(renamed.Total == 3 && renamed.Heroes.Count(x => x.Count > 0) == 1 &&
    renamed.Heroes[0].Name == "Space Orc" &&
    renamed.Heroes[0].Status == SkinStatus.Available, "Merge Space Orc replay names");
var temp = Path.Combine(Path.GetTempPath(), "LoDReplayTest-" + Guid.NewGuid().ToString("N"));
try
{
    var archive = Path.Combine(temp, "Archive", "2024");
    var autosaved = Path.Combine(temp, "Autosaved", "Multiplayer");
    Directory.CreateDirectory(archive);
    Directory.CreateDirectory(autosaved);
    File.WriteAllText(Path.Combine(temp, "Replay_2026_12_02_1200_Invoker_LoD_702c.w3g"), "");
    File.WriteAllText(Path.Combine(archive, "Replay_2024_01_01_1200_Invoker_LoD_690.w3g"), "");
    File.WriteAllText(Path.Combine(autosaved, "Replay_2026_12_02_1201_Invoker_LoD_702c.W3G"), "");
    File.WriteAllText(Path.Combine(archive, "ignored.txt"), "");
    var recursive = ReplayAnalyzer.Analyze(ReplayAnalyzer.EnumerateReplays(temp), heroes, skins);
    Check(recursive.Total == 3 && recursive.Ignored == 0 &&
        recursive.Heroes.Single(x => x.Name == "Invoker").Count == 3, "Recursive archive scan");
}
finally
{
    Directory.Delete(temp, true);
}
var installed = new Version(1, 2, 0, 0);
Check(ReleaseChecker.FindNewerVersion(ReleaseJson("v1.10.0"), installed) == new Version(1, 10, 0), "Numeric version comparison");
Check(ReleaseChecker.FindNewerVersion(ReleaseJson("v1.2.0"), installed) is null, "Current version");
Check(ReleaseChecker.FindNewerVersion(ReleaseJson("v1.1.9"), installed) is null, "Older version");
Check(ReleaseChecker.FindNewerVersion(ReleaseJson("v2.0.0-beta.1", prerelease: true), installed) is null, "Prerelease ignored");
Check(ReleaseChecker.FindNewerVersion(ReleaseJson("v2.0.0", draft: true), installed) is null, "Draft ignored");
Check(ReleaseChecker.FindNewerVersion(ReleaseJson("nightly"), installed) is null, "Invalid release tag");
Check(ReleaseChecker.FindNewerVersion("invalid JSON", installed) is null, "Invalid GitHub response");
Check(ReleaseChecker.FindNewerVersion("[]", installed) is null, "Unexpected response type");
Console.WriteLine("All replay analyzer tests passed.");

static string ReleaseJson(string tag, bool draft = false, bool prerelease = false) =>
    System.Text.Json.JsonSerializer.Serialize(new { tag_name = tag, draft, prerelease });

static string Read(string name)
{
    using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
    using var reader = new StreamReader(stream);
    return reader.ReadToEnd();
}
static void Check(bool condition, string name)
{
    if (!condition) throw new Exception("Test failed: " + name);
}
