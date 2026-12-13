using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace DropResize
{
    public class UpdateCheckService
    {
        private const string ReleasesUrl = "https://api.github.com/repos/Weegley/Drop-Resize/releases";
        private const string LatestReleaseApiUrl = ReleasesUrl + "/latest";
        private const string UpdateApiUrlOverrideVariable = "DROPRESIZE_UPDATE_API_URL";
        private static readonly HttpClient Client = CreateClient();

        public async Task<UpdateInfo> CheckForUpdateAsync(CancellationToken cancellationToken)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var installed = Installation.IsInstalled(Assembly.GetExecutingAssembly().Location);
            var url = installed ? LatestReleaseApiUrl : GetLatestReleaseApiUrl();
            var latest = ParseLatestRelease(await GetJsonAsync(url, cancellationToken).ConfigureAwait(false), installed);
            var current = GetCurrentVersion();
            // GitHub may expose a release before both assets have finished uploading.
            if (latest.Version <= current || latest.DownloadUrl == null) return null;

            var history = new Dictionary<Version, string> { [latest.Version] = latest.ReleaseNotes };
            if (url == LatestReleaseApiUrl)
            {
                try
                {
                    for (int page = 1; ; page++)
                    {
                        var json = await GetJsonAsync(ReleasesUrl + "?per_page=100&page=" + page, cancellationToken)
                            .ConfigureAwait(false);
                        var count = AddReleases(history, json);
                        if (count < 100 || history.ContainsKey(current)) break;
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException ||
                    ex is ArgumentException || ex is InvalidOperationException)
                {
                    // History is optional. Keep the verified update and its own description.
                    cancellationToken.ThrowIfCancellationRequested();
                    latest.ReleaseNotes = UiText.PartialNotes + "\n\n" +
                        ChangesSince(new Dictionary<Version, string> { [latest.Version] = latest.ReleaseNotes }, current, latest.Version);
                    return latest;
                }
            }
            latest.ReleaseNotes = ChangesSince(history, current, latest.Version);
            return latest;
        }

        private static async Task<string> GetJsonAsync(string url, CancellationToken cancellationToken)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.TryAddWithoutValidation("User-Agent", "DropResize");
                request.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");

                using (var response = await Client.SendAsync(request, cancellationToken).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();

                    return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
        }

        internal static int AddReleases(Dictionary<Version, string> history, string json)
        {
            var releases = new JavaScriptSerializer().Deserialize<Release[]>(json) ?? new Release[0];
            foreach (var release in releases)
            {
                Version version;
                if (!release.draft && !release.prerelease &&
                    Version.TryParse(release.tag_name?.TrimStart('v', 'V'), out version))
                    history[version] = release.body;
            }
            return releases.Length;
        }

        internal static string ChangesSince(Dictionary<Version, string> history, Version current, Version latest)
        {
            // Builds of the same base version can repeat earlier changelog bullets.
            // Read oldest first to attribute each change to the first build that shipped it.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var sections = new List<string>();
            string previousBase = null;
            foreach (var version in history.Keys.Where(v => v <= latest && v.Build >= 0).OrderBy(v => v))
            {
                var baseVersion = version.ToString(3);
                if (previousBase != baseVersion) seen.Clear();
                previousBase = baseVersion;
                var lines = new List<string>();
                int skipHeadingLevel = 0;
                foreach (var line in (history[version] ?? "").Split('\n').Select(s => s.TrimEnd()))
                {
                    // Older GitHub bodies may mix website notes and generated PR lists with app changes.
                    if (line.StartsWith("#"))
                    {
                        int level = line.TakeWhile(c => c == '#').Count();
                        if (skipHeadingLevel != 0 && level > skipHeadingLevel) continue;
                        skipHeadingLevel = Regex.IsMatch(line, @"^#+\s+(Web(site)?|GitHub Pages|SEO|Site|Сайт|What's Changed)\b",
                            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? level : 0;
                    }
                    if (skipHeadingLevel != 0) continue;
                    if (Regex.IsMatch(line, @"^#{1,6}\s+(v?\d+(\.\d+){1,3}|Changes|What's Changed)\s*$") ||
                        line.StartsWith("**Full Changelog**")) continue;
                    if (Regex.IsMatch(line, @"^[-*] ") && !seen.Add(line)) continue;
                    if (version > current) lines.Add(line);
                }
                var body = string.Join("\n", lines).Trim();
                if (body.Length > 0) sections.Add("v" + version + "\n" + body);
            }
            sections.Reverse();
            return string.Join("\n\n", sections);
        }

        private static HttpClient CreateClient()
        {
            return new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
        }

        private static string GetLatestReleaseApiUrl()
        {
            var overrideUrl = Environment.GetEnvironmentVariable(UpdateApiUrlOverrideVariable);
            return string.IsNullOrWhiteSpace(overrideUrl) ? LatestReleaseApiUrl : overrideUrl;
        }

        private static Version GetCurrentVersion()
        {
            var location = Assembly.GetExecutingAssembly().Location;
            var fileVersion = FileVersionInfo.GetVersionInfo(location).FileVersion;
            Version version;
            return Version.TryParse(fileVersion, out version)
                ? version
                : Assembly.GetExecutingAssembly().GetName().Version;
        }

        private sealed class Release
        {
            public string tag_name { get; set; }
            public string html_url { get; set; }
            public string body { get; set; }
            public bool draft { get; set; }
            public bool prerelease { get; set; }
            public Asset[] assets { get; set; }
        }

        private sealed class Asset
        {
            public string browser_download_url { get; set; }
            public string digest { get; set; }
        }

        internal static UpdateInfo ParseLatestRelease(string json, bool installed)
        {
            var release = new JavaScriptSerializer().Deserialize<Release>(json);
            Version version;
            if (!Version.TryParse(release?.tag_name?.TrimStart('v', 'V'), out version))
                throw new InvalidOperationException(UiText.InvalidRelease);

            var package = installed ? Installation.SetupName : Installation.PortableName;
            var asset = Array.Find(release.assets ?? new Asset[0], item =>
                item.browser_download_url?.EndsWith("/" + package, StringComparison.OrdinalIgnoreCase) == true);
            if (installed && asset != null && asset.browser_download_url !=
                "https://github.com/Weegley/Drop-Resize/releases/download/v" + version + "/" + package)
                throw new InvalidOperationException(UiText.InvalidUrl);

            return new UpdateInfo
            {
                Version = version,
                VersionText = version.ToString(),
                ReleaseUrl = release.html_url,
                ReleaseNotes = release.body,
                DownloadUrl = asset?.browser_download_url,
                UseInstaller = installed,
                InstallerDigest = installed ? asset?.digest : null
            };
        }
    }
}
