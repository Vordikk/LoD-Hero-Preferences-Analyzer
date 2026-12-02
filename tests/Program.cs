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
Check(report.Total == 11 && report.Ignored == 7 && report.Heroes.Length == 8, "Totals");
Check(report.Heroes[0].Name == "Clockwerk Goblin", "Alphabetical tie break");
Check(report.Heroes.Single(x => x.Name == "Dirty Assassin").Count == 2, "Aliases");
Check(report.Heroes.Single(x => x.Name == "Bag Bear").Status == SkinStatus.Available, "Bag Bear");
Check(report.Heroes.Single(x => x.Name == "Lone Druid").Status == SkinStatus.Available, "Lone Druid separate");
Check(report.Heroes.Single(x => x.Name == "New Hero").Status == SkinStatus.Unknown, "Unknown hero");
Check(report.FormatRow(report.Heroes[0]).StartsWith("[-]"), "No skins marker");
Check(report.FormatRow(report.Heroes.Single(x => x.Name == "Morphling")).StartsWith("[+]"), "Available marker");
Check(ReplayAnalyzer.Analyze([], heroes, skins).Total == 0, "Empty input");
Console.WriteLine("All replay analyzer tests passed.");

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
