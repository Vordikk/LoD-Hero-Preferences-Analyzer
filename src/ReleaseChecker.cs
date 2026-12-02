using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace LoDHeroPreferencesAnalyzer;

internal static class ReleaseChecker
{
    private const string ApiUrl =
        "https://api.github.com/repos/Vordikk/LoD-Hero-Preferences-Analyzer/releases/latest";
    public const string DownloadPage =
        "https://github.com/Vordikk/LoD-Hero-Preferences-Analyzer/releases/latest";

    public static Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);

    public static Version? FindNewerVersion(string json, Version installed)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var release = document.RootElement;
            if (release.ValueKind != JsonValueKind.Object ||
                !release.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False ||
                !release.TryGetProperty("prerelease", out var prerelease) || prerelease.ValueKind != JsonValueKind.False ||
                !release.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String)
                return null;

            var name = tag.GetString();
            if (name is null || !name.StartsWith("v", StringComparison.OrdinalIgnoreCase) ||
                !Version.TryParse(name[1..], out var version) ||
                version.Build < 0 || version.Revision >= 0)
                return null;

            // GitHub tags use major.minor.patch; assembly versions add a revision.
            var current = new Version(installed.Major, installed.Minor, Math.Max(0, installed.Build));
            return version > current ? version : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static async Task<Version?> GetLatestAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("LoD-Hero-Preferences-Analyzer");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            var json = await client.GetStringAsync(ApiUrl).ConfigureAwait(false);
            return FindNewerVersion(json, CurrentVersion);
        }
        catch (HttpRequestException) { return null; }
        catch (OperationCanceledException) { return null; }
    }
}
