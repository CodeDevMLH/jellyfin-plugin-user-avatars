using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Jellyfin.Plugin.UserAvatars.Model;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.UserAvatars.Services
{
    /// <summary>
    /// Service for discovering and importing community avatar packs from GitHub.
    /// </summary>
    public class OnlinePackService
    {
        private const string GitHubReleaseApiUrl = "https://api.github.com/repos/cedev-1/jellyfin-avatars/releases/latest";

        public static readonly Dictionary<string, string> PackDisplayNames = new(StringComparer.OrdinalIgnoreCase)
        {
            { "dp", "Disney Plus" },
            { "nf", "Netflix" },
            { "one", "Xbox One" },
            { "playstation", "PlayStation" },
            { "pp", "Paramount Plus" },
            { "pv", "Prime Video" },
            { "sonny", "Sonny Angels" },
            { "steam", "Steam" }
        };

        private static readonly List<OnlinePackInfo> DefaultPacks = new()
        {
            new OnlinePackInfo
            {
                Id = "dp",
                Name = "Disney Plus",
                Description = "Curated Disney Plus avatar collection with popular animated & franchise characters.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/dp.zip",
                SizeBytes = 59160000,
                Category = "Disney Plus"
            },
            new OnlinePackInfo
            {
                Id = "nf",
                Name = "Netflix",
                Description = "High-quality profile avatars from Netflix series, movies, and originals.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/nf.zip",
                SizeBytes = 122700000,
                Category = "Netflix"
            },
            new OnlinePackInfo
            {
                Id = "one",
                Name = "Xbox One",
                Description = "Classic gamer pictures and gamerpics from Xbox One and Xbox Series.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/one.zip",
                SizeBytes = 12100000,
                Category = "Xbox One"
            },
            new OnlinePackInfo
            {
                Id = "playstation",
                Name = "PlayStation",
                Description = "Official PSN gamer avatars and PlayStation console icon art.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/playstation.zip",
                SizeBytes = 9050000,
                Category = "PlayStation"
            },
            new OnlinePackInfo
            {
                Id = "pp",
                Name = "Paramount Plus",
                Description = "Avatar collection featuring characters from Paramount Plus shows and movies.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/pp.zip",
                SizeBytes = 85200000,
                Category = "Paramount Plus"
            },
            new OnlinePackInfo
            {
                Id = "pv",
                Name = "Prime Video",
                Description = "Profile icons and avatars from Amazon Prime Video originals and series.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/pv.zip",
                SizeBytes = 15700000,
                Category = "Prime Video"
            },
            new OnlinePackInfo
            {
                Id = "sonny",
                Name = "Sonny Angels",
                Description = "Cute Sonny Angel mini figure avatars in high resolution.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/sonny.zip",
                SizeBytes = 591568,
                Category = "Sonny Angels"
            },
            new OnlinePackInfo
            {
                Id = "steam",
                Name = "Steam",
                Description = "Massive collection of gaming avatars, profile icons, and game art from Steam.",
                DownloadUrl = "https://github.com/cedev-1/jellyfin-avatars/releases/download/v1.0/Steam.zip",
                SizeBytes = 958257135,
                Category = "Steam"
            }
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AvatarService _avatarService;
        private readonly ILogger<OnlinePackService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="OnlinePackService"/> class.
        /// </summary>
        /// <param name="httpClientFactory">The HTTP client factory.</param>
        /// <param name="avatarService">The avatar service.</param>
        /// <param name="logger">The logger instance.</param>
        public OnlinePackService(
            IHttpClientFactory httpClientFactory,
            AvatarService avatarService,
            ILogger<OnlinePackService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _avatarService = avatarService;
            _logger = logger;
        }

        /// <summary>
        /// Fetches available avatar packs from GitHub releases, with built-in fallbacks.
        /// </summary>
        /// <returns>A list of online packs.</returns>
        public async Task<List<OnlinePackInfo>> GetAvailablePacksAsync()
        {
            var existingCategories = _avatarService.GetAvailableAvatars()
                .Select(a => a.Category)
                .Where(c => !string.IsNullOrEmpty(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var installedPackIds = (UserAvatarsPlugin.Config.InstalledPacks ?? new List<string>())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            bool CheckIsInstalled(string id, string category, string name)
            {
                if (installedPackIds.Contains(id)) return true;
                if (!string.IsNullOrEmpty(category) && existingCategories.Contains(category)) return true;
                if (existingCategories.Contains(id)) return true;
                if (!string.IsNullOrEmpty(name) && existingCategories.Contains(name)) return true;
                return false;
            }

            var packsDict = new Dictionary<string, OnlinePackInfo>(StringComparer.OrdinalIgnoreCase);

            // Seed with known default curated packs
            foreach (var def in DefaultPacks)
            {
                packsDict[def.Id] = new OnlinePackInfo
                {
                    Id = def.Id,
                    Name = def.Name,
                    Description = def.Description,
                    DownloadUrl = def.DownloadUrl,
                    SizeBytes = def.SizeBytes,
                    Category = def.Category,
                    IsInstalled = CheckIsInstalled(def.Id, def.Category, def.Name)
                };
            }

            try
            {
                using var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Add("User-Agent", "Jellyfin-Plugin-UserAvatars");
                client.Timeout = TimeSpan.FromSeconds(10);

                var response = await client.GetAsync(GitHubReleaseApiUrl).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var asset in assets.EnumerateArray())
                        {
                            var name = asset.GetProperty("name").GetString() ?? string.Empty;
                            var downloadUrl = asset.GetProperty("browser_download_url").GetString() ?? string.Empty;
                            var size = asset.GetProperty("size").GetInt64();

                            if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            var baseName = Path.GetFileNameWithoutExtension(name).ToLowerInvariant();
                            var displayName = PackDisplayNames.TryGetValue(baseName, out var display)
                                ? display
                                : char.ToUpper(baseName[0]) + baseName[1..];

                            var isInstalled = CheckIsInstalled(baseName, displayName, displayName);

                            packsDict[baseName] = new OnlinePackInfo
                            {
                                Id = baseName,
                                Name = displayName,
                                Description = packsDict.TryGetValue(baseName, out var existing) ? existing.Description : $"Collection of avatars from {displayName}",
                                DownloadUrl = downloadUrl,
                                SizeBytes = size,
                                Category = displayName,
                                IsInstalled = isInstalled
                            };
                        }
                    }
                }
                else
                {
                    _logger.LogWarning("GitHub API responded with status {StatusCode} when fetching packs. Using built-in pack catalog.", response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to retrieve dynamic online avatar packs from GitHub API. Falling back to built-in catalog.");
            }

            return packsDict.Values.OrderBy(p => p.Name).ToList();
        }

        /// <summary>
        /// Downloads and imports an online avatar pack by its download URL and category.
        /// </summary>
        /// <param name="packUrl">The pack download URL.</param>
        /// <param name="category">Category name.</param>
        /// <returns>Extraction summary with count, duplicate count, and categories.</returns>
        public async Task<(int Count, int Duplicates, List<string> Categories)> ImportPackAsync(string packUrl, string category)
        {
            using var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("User-Agent", "Jellyfin-Plugin-UserAvatars");
            client.Timeout = TimeSpan.FromMinutes(10);

            _logger.LogInformation("Downloading online pack from {Url}", packUrl);
            var response = await client.GetAsync(packUrl).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            return await _avatarService.ExtractAndSaveZipAsync(stream, category).ConfigureAwait(false);
        }
    }
}
