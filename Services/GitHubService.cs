using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EbonholdAddonUpdater.Services;

public class UpdateCheckResult
{
    public required string Ref { get; init; }          // tag name or commit sha - used to detect "already installed"
    public required string DisplayName { get; init; }   // shown in the UI
    public required string DownloadUrl { get; init; }   // zip to download for the update
}

public class GitHubService
{
    private readonly HttpClient _http;

    public GitHubService(string? token)
    {
        _http = new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("EbonholdAddonUpdater/1.0");
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        if (!string.IsNullOrWhiteSpace(token))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    // Accepts a full GitHub URL or an "owner/repo" slug.
    public static (string Owner, string Repo) ParseRepo(string urlOrSlug)
    {
        var input = urlOrSlug.Trim().TrimEnd('/');
        var match = Regex.Match(input, @"github\.com[:/]+(?<owner>[^/]+)/(?<repo>[^/]+?)(\.git)?$", RegexOptions.IgnoreCase);
        if (match.Success)
            return (match.Groups["owner"].Value, match.Groups["repo"].Value);

        var parts = input.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return (parts[^2], parts[^1].Replace(".git", ""));

        throw new ArgumentException($"Could not parse a GitHub owner/repo from '{urlOrSlug}'.");
    }

    public async Task<UpdateCheckResult> GetLatestAsync(string owner, string repo)
    {
        var release = await TryGetLatestReleaseAsync(owner, repo);
        if (release != null) return release;

        return await GetLatestCommitAsync(owner, repo);
    }

    private async Task<UpdateCheckResult?> TryGetLatestReleaseAsync(string owner, string repo)
    {
        using var resp = await _http.GetAsync($"https://api.github.com/repos/{owner}/{repo}/releases/latest");
        ThrowIfRateLimited(resp);
        if (!resp.IsSuccessStatusCode) return null; // 404 = no releases published, fall back to commits

        using var stream = await resp.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        var root = doc.RootElement;

        var tagName = root.GetProperty("tag_name").GetString() ?? "";

        // Prefer a .zip asset if the maintainer packaged one; otherwise use the auto-generated source zip.
        string? assetUrl = null;
        if (root.TryGetProperty("assets", out var assets))
        {
            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString() ?? "";
                if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    assetUrl = asset.GetProperty("browser_download_url").GetString();
                    break;
                }
            }
        }

        var downloadUrl = assetUrl ?? root.GetProperty("zipball_url").GetString()
            ?? $"https://github.com/{owner}/{repo}/archive/refs/tags/{tagName}.zip";

        return new UpdateCheckResult
        {
            Ref = tagName,
            DisplayName = tagName,
            DownloadUrl = downloadUrl
        };
    }

    private async Task<UpdateCheckResult> GetLatestCommitAsync(string owner, string repo)
    {
        using var repoResp = await _http.GetAsync($"https://api.github.com/repos/{owner}/{repo}");
        ThrowIfRateLimited(repoResp);
        repoResp.EnsureSuccessStatusCode();
        using var repoStream = await repoResp.Content.ReadAsStreamAsync();
        using var repoDoc = await JsonDocument.ParseAsync(repoStream);
        var defaultBranch = repoDoc.RootElement.GetProperty("default_branch").GetString() ?? "main";

        using var commitResp = await _http.GetAsync(
            $"https://api.github.com/repos/{owner}/{repo}/commits/{defaultBranch}");
        ThrowIfRateLimited(commitResp);
        commitResp.EnsureSuccessStatusCode();
        using var commitStream = await commitResp.Content.ReadAsStreamAsync();
        using var commitDoc = await JsonDocument.ParseAsync(commitStream);
        var sha = commitDoc.RootElement.GetProperty("sha").GetString() ?? "";

        return new UpdateCheckResult
        {
            Ref = sha,
            DisplayName = $"{defaultBranch}@{sha[..Math.Min(7, sha.Length)]}",
            DownloadUrl = $"https://github.com/{owner}/{repo}/archive/{sha}.zip"
        };
    }

    public async Task<string?> GetRepoDescriptionAsync(string owner, string repo)
    {
        using var resp = await _http.GetAsync($"https://api.github.com/repos/{owner}/{repo}");
        if (!resp.IsSuccessStatusCode) return null;

        using var stream = await resp.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        return doc.RootElement.TryGetProperty("description", out var d) && d.ValueKind == JsonValueKind.String
            ? d.GetString()
            : null;
    }

    private static void ThrowIfRateLimited(HttpResponseMessage resp)
    {
        if (resp.StatusCode == System.Net.HttpStatusCode.Forbidden
            && resp.Headers.TryGetValues("X-RateLimit-Remaining", out var values)
            && values.FirstOrDefault() == "0")
        {
            throw new InvalidOperationException(
                "GitHub API rate limit exceeded. Add a personal access token in the GitHub token field " +
                "(raises the limit from 60/hr to 5000/hr), or wait an hour and try again.");
        }
    }

    public HttpClient HttpClient => _http;
}
