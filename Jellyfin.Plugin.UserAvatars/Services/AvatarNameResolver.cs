using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MediaBrowser.Common.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.UserAvatars.Services
{
    /// <summary>
    /// Service for resolving avatar filenames and IDs into friendly, human-readable character and series names.
    /// Supports embedded curated mapping, external custom JSON mappings, and intelligent heuristics.
    /// </summary>
    public class AvatarNameResolver
    {
        private readonly IApplicationPaths _appPaths;
        private readonly ILogger<AvatarNameResolver> _logger;
        private readonly ConcurrentDictionary<string, string> _mappings = new(StringComparer.OrdinalIgnoreCase);

        private static readonly Regex CamelCaseRegex = new(@"([a-z])([A-Z])", RegexOptions.Compiled);
        private static readonly Regex TrailingNumbersRegex = new(@"[-_]\d+$", RegexOptions.Compiled);
        private static readonly Regex MultiSpaceRegex = new(@"\s+", RegexOptions.Compiled);

        /// <summary>
        /// Initializes a new instance of the <see cref="AvatarNameResolver"/> class.
        /// </summary>
        /// <param name="appPaths">The Jellyfin application paths.</param>
        /// <param name="logger">The logger instance.</param>
        public AvatarNameResolver(IApplicationPaths appPaths, ILogger<AvatarNameResolver> logger)
        {
            _appPaths = appPaths;
            _logger = logger;

            LoadMappings();
        }

        /// <summary>
        /// Gets the total number of loaded avatar name mappings.
        /// </summary>
        public int MappingCount => _mappings.Count;

        /// <summary>
        /// Loads embedded and custom avatar name mappings.
        /// </summary>
        public void LoadMappings()
        {
            _mappings.Clear();

            // Load embedded curated mappings
            try
            {
                var assembly = typeof(UserAvatarsPlugin).Assembly;
                const string resourceName = "Jellyfin.Plugin.UserAvatars.Resources.avatar_names.json";
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream != null)
                {
                    using var reader = new StreamReader(stream, Encoding.UTF8);
                    var json = reader.ReadToEnd();
                    var embeddedDict = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                    if (embeddedDict != null)
                    {
                        foreach (var kvp in embeddedDict)
                        {
                            if (!string.IsNullOrWhiteSpace(kvp.Key) && !string.IsNullOrWhiteSpace(kvp.Value))
                            {
                                _mappings[kvp.Key.Trim()] = kvp.Value.Trim();
                            }
                        }
                    }
                    _logger.LogInformation("Loaded {Count} embedded avatar name mappings.", _mappings.Count);
                }
                else
                {
                    _logger.LogWarning("Embedded resource {Name} was not found.", resourceName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load embedded avatar name mappings.");
            }

            // Load custom user/admin mappings from PluginConfigurationsPath/UserAvatars/avatar_names.json
            try
            {
                var customPath = Path.Combine(_appPaths.PluginConfigurationsPath, "UserAvatars", "avatar_names.json");
                if (File.Exists(customPath))
                {
                    var customJson = File.ReadAllText(customPath, Encoding.UTF8);
                    var customDict = JsonSerializer.Deserialize<Dictionary<string, string>>(customJson);
                    if (customDict != null)
                    {
                        var customCount = 0;
                        foreach (var kvp in customDict)
                        {
                            if (!string.IsNullOrWhiteSpace(kvp.Key) && !string.IsNullOrWhiteSpace(kvp.Value))
                            {
                                _mappings[kvp.Key.Trim()] = kvp.Value.Trim();
                                customCount++;
                            }
                        }
                        _logger.LogInformation("Loaded {Count} custom avatar name overrides from {Path}.", customCount, customPath);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load custom avatar names mapping file.");
            }
        }

        /// <summary>
        /// Resolves a friendly name from raw avatar identifiers, filenames, or names.
        /// </summary>
        /// <param name="rawNameOrId">The raw name, filename or id.</param>
        /// <param name="category">Optional category context.</param>
        /// <returns>A friendly display name.</returns>
        public string ResolveName(string? rawNameOrId, string? category = null)
        {
            if (string.IsNullOrWhiteSpace(rawNameOrId))
            {
                return string.Empty;
            }

            if (TryResolveName(rawNameOrId, category, out var resolved))
            {
                return resolved;
            }

            return BeautifyName(rawNameOrId, category);
        }

        /// <summary>
        /// Attempts to resolve a friendly name for an avatar identifier or filename.
        /// </summary>
        /// <param name="rawNameOrId">The raw key or name.</param>
        /// <param name="category">Optional category context.</param>
        /// <param name="resolvedName">The resolved friendly name, or null.</param>
        /// <returns>True if a mapped name was found.</returns>
        public bool TryResolveName(string? rawNameOrId, string? category, out string resolvedName)
        {
            resolvedName = string.Empty;
            if (string.IsNullOrWhiteSpace(rawNameOrId))
            {
                return false;
            }

            var cleanKey = Path.GetFileNameWithoutExtension(rawNameOrId).Trim();

            // Direct match
            if (_mappings.TryGetValue(cleanKey, out var directMatch) && !string.IsNullOrWhiteSpace(directMatch))
            {
                resolvedName = directMatch;
                return true;
            }

            // Normalization: replace underscores with hyphens
            var hyphenKey = cleanKey.Replace('_', '-');
            if (_mappings.TryGetValue(hyphenKey, out var hyphenMatch) && !string.IsNullOrWhiteSpace(hyphenMatch))
            {
                resolvedName = hyphenMatch;
                return true;
            }

            // Check for bracketed ID, e.g. "The Mandalorian (Star Wars) [dp-1]" -> "dp-1"
            var bracketMatch = Regex.Match(cleanKey, @"\[([a-zA-Z0-9_\-]+)\]");
            if (bracketMatch.Success)
            {
                var innerId = bracketMatch.Groups[1].Value.Trim();
                if (_mappings.TryGetValue(innerId, out var bracketMatchResult) && !string.IsNullOrWhiteSpace(bracketMatchResult))
                {
                    resolvedName = bracketMatchResult;
                    return true;
                }
            }

            // Normalization: category prefix if raw key is just a number (e.g. category="Paramount Plus", key="10" -> "pp-10")
            if (int.TryParse(cleanKey, out var number) && !string.IsNullOrWhiteSpace(category))
            {
                var prefix = GetCategoryPrefix(category);
                if (!string.IsNullOrEmpty(prefix))
                {
                    var prefixedKey = $"{prefix}-{number}";
                    if (_mappings.TryGetValue(prefixedKey, out var prefixedMatch) && !string.IsNullOrWhiteSpace(prefixedMatch))
                    {
                        resolvedName = prefixedMatch;
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Smart fallback beautifier for unmapped avatar filenames.
        /// </summary>
        private static string BeautifyName(string rawName, string? category)
        {
            var name = Path.GetFileNameWithoutExtension(rawName).Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            // If it's already a clean multi-word name (e.g. "Iron Man"), preserve it
            if (name.Contains(' ') && !name.Contains('_') && !name.Contains('-'))
            {
                return name;
            }

            // Check if rawName is a prefix-number pattern (e.g. "Steam-12", "one-5", "xbox-10", "playstation-42")
            var numMatch = Regex.Match(name, @"^([a-zA-Z0-9_\s]+?)[-_](\d+)$");
            if (numMatch.Success)
            {
                var prefix = numMatch.Groups[1].Value.Trim();
                var number = numMatch.Groups[2].Value.Trim();
                var cleanPrefix = CamelCaseRegex.Replace(prefix, "$1 $2").Replace('_', ' ').Replace('-', ' ').Trim();
                var textInfo = CultureInfo.InvariantCulture.TextInfo;
                cleanPrefix = textInfo.ToTitleCase(cleanPrefix);

                // If the prefix is a generic pack/category identifier or very short, DO NOT strip the number!
                if (IsGenericPackPrefix(cleanPrefix, category))
                {
                    var displayPrefix = cleanPrefix.Equals("One", StringComparison.OrdinalIgnoreCase) ? "Xbox One" : cleanPrefix;
                    return $"{displayPrefix} #{number} [{name.Replace('_', '-')}]";
                }
            }

            // Remove trailing track/version numbers (e.g. "_0", "-1") for individual character filenames
            name = TrailingNumbersRegex.Replace(name, string.Empty);

            // Split CamelCase if present (e.g. "ClarissaMao" -> "Clarissa Mao")
            name = CamelCaseRegex.Replace(name, "$1 $2");

            // Replace dashes and underscores with spaces
            name = name.Replace('_', ' ').Replace('-', ' ');

            // Clean multiple spaces
            name = MultiSpaceRegex.Replace(name, " ").Trim();

            // Title case formatting
            var textInfoFormatted = CultureInfo.InvariantCulture.TextInfo;
            name = textInfoFormatted.ToTitleCase(name);

            return name;
        }

        private static bool IsGenericPackPrefix(string prefix, string? category)
        {
            if (string.IsNullOrWhiteSpace(prefix)) return true;

            if (prefix.Length <= 3) return true;

            if (string.Equals(prefix, "Steam", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(prefix, "One", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(prefix, "Xbox", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(prefix, "Playstation", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(prefix, "Avatar", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(prefix, "Icon", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(category) && category.Contains(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private static string GetCategoryPrefix(string category)
        {
            if (category.Contains("Disney", StringComparison.OrdinalIgnoreCase)) return "dp";
            if (category.Contains("Netflix", StringComparison.OrdinalIgnoreCase)) return "nf";
            if (category.Contains("Paramount", StringComparison.OrdinalIgnoreCase)) return "pp";
            if (category.Contains("Prime", StringComparison.OrdinalIgnoreCase)) return "pv";
            if (category.Contains("PlayStation", StringComparison.OrdinalIgnoreCase)) return "playstation";
            if (category.Contains("Xbox", StringComparison.OrdinalIgnoreCase)) return "one";
            if (category.Contains("Steam", StringComparison.OrdinalIgnoreCase)) return "Steam";
            if (category.Contains("Sonny", StringComparison.OrdinalIgnoreCase)) return "sonny";
            return string.Empty;
        }
    }
}

