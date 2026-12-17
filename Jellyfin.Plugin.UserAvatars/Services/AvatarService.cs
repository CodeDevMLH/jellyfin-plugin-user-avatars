using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Plugin.UserAvatars.Configuration;
using Jellyfin.Plugin.UserAvatars.Model;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.UserAvatars.Services
{
    /// <summary>
    /// Core service for managing avatars, image files, archives, and Jellyfin user profile images.
    /// </summary>
    public class AvatarService
    {
        private readonly IUserManager _userManager;
        private readonly IProviderManager _providerManager;
        private readonly IApplicationPaths _appPaths;
        private readonly ILogger<AvatarService> _logger;
        private readonly IServerConfigurationManager _serverConfigurationManager;
        private readonly AvatarNameResolver _avatarNameResolver;
        private readonly string _avatarDirectory;

        private static readonly HashSet<string> SupportedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif"
        };

        /// <summary>
        /// Initializes a new instance of the <see cref="AvatarService"/> class.
        /// </summary>
        /// <param name="userManager">The Jellyfin user manager.</param>
        /// <param name="providerManager">The Jellyfin provider manager.</param>
        /// <param name="appPaths">The application paths.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="serverConfigurationManager">The server configuration manager.</param>
        /// <param name="avatarNameResolver">The avatar name resolver.</param>
        public AvatarService(
            IUserManager userManager,
            IProviderManager providerManager,
            IApplicationPaths appPaths,
            ILogger<AvatarService> logger,
            IServerConfigurationManager serverConfigurationManager,
            AvatarNameResolver avatarNameResolver)
        {
            _userManager = userManager;
            _providerManager = providerManager;
            _appPaths = appPaths;
            _logger = logger;
            _serverConfigurationManager = serverConfigurationManager;
            _avatarNameResolver = avatarNameResolver;

            _avatarDirectory = Path.Combine(_appPaths.PluginConfigurationsPath, "UserAvatars", "avatars");

            try
            {
                if (!Directory.Exists(_avatarDirectory))
                {
                    Directory.CreateDirectory(_avatarDirectory);
                    _logger.LogInformation("Created avatar directory at {Path}", _avatarDirectory);
                }

                DeduplicateAvatars();
                EnrichAllAvatarNames();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize avatar directory at {Path}", _avatarDirectory);
            }
        }

        /// <summary>
        /// Gets the local directory where avatar images are saved.
        /// </summary>
        public string AvatarDirectory => _avatarDirectory;

        /// <summary>
        /// Gets all currently available avatars.
        /// </summary>
        /// <returns>A list of avatar information.</returns>
        public List<AvatarInfo> GetAvailableAvatars()
        {
            var config = UserAvatarsPlugin.Config;
            return config.AvailableAvatars ?? new List<AvatarInfo>();
        }

        /// <summary>
        /// Gets the local absolute path for an avatar ID.
        /// </summary>
        /// <param name="avatarId">The avatar ID.</param>
        /// <returns>The file path, or null if not found.</returns>
        public string? GetAvatarPath(string avatarId)
        {
            var config = UserAvatarsPlugin.Config;
            var avatar = config.AvailableAvatars?.FirstOrDefault(a => a.Id == avatarId);
            if (avatar == null || string.IsNullOrWhiteSpace(avatar.FileName))
            {
                return null;
            }

            var fullPath = Path.Combine(_avatarDirectory, avatar.FileName);
            return File.Exists(fullPath) ? fullPath : null;
        }

        /// <summary>
        /// Computes SHA256 hex string for given byte array.
        /// </summary>
        public static string ComputeHash(byte[] data)
        {
            using var sha256 = SHA256.Create();
            var hash = sha256.ComputeHash(data);
            return Convert.ToHexString(hash);
        }

        /// <summary>
        /// Scans all existing avatars and computes mapping of SHA256 hashes to AvatarInfo.
        /// </summary>
        public Dictionary<string, AvatarInfo> GetExistingAvatarHashes()
        {
            var dict = new Dictionary<string, AvatarInfo>(StringComparer.OrdinalIgnoreCase);
            var config = UserAvatarsPlugin.Config;
            var avatars = config.AvailableAvatars ?? new List<AvatarInfo>();

            foreach (var avatar in avatars)
            {
                if (avatar == null || string.IsNullOrWhiteSpace(avatar.FileName))
                {
                    continue;
                }

                var fullPath = Path.Combine(_avatarDirectory, avatar.FileName);
                if (!File.Exists(fullPath))
                {
                    continue;
                }

                try
                {
                    var bytes = File.ReadAllBytes(fullPath);
                    var hash = ComputeHash(bytes);
                    dict.TryAdd(hash, avatar);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to compute hash for {File}", fullPath);
                }
            }

            return dict;
        }

        /// <summary>
        /// Deduplicates existing avatars based on file hash and cleans up orphaned or duplicate files.
        /// </summary>
        /// <returns>Number of duplicates removed.</returns>
        public int DeduplicateAvatars()
        {
            var config = UserAvatarsPlugin.Config;
            if (config.AvailableAvatars == null || config.AvailableAvatars.Count == 0)
            {
                return 0;
            }

            var removedCount = 0;
            var seenHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var keptAvatars = new List<AvatarInfo>();

            foreach (var avatar in config.AvailableAvatars)
            {
                if (avatar == null || string.IsNullOrWhiteSpace(avatar.FileName))
                {
                    removedCount++;
                    continue;
                }

                var fullPath = Path.Combine(_avatarDirectory, avatar.FileName);
                if (!File.Exists(fullPath))
                {
                    _logger.LogInformation("Removing avatar entry whose file is missing: {Id} ({FileName})", avatar.Id, avatar.FileName);
                    removedCount++;
                    continue;
                }

                try
                {
                    var bytes = File.ReadAllBytes(fullPath);
                    var hash = ComputeHash(bytes);

                    if (seenHashes.Contains(hash))
                    {
                        _logger.LogInformation("Removing duplicate avatar: {Name} ({FileName}) with hash {Hash}", avatar.Name, avatar.FileName, hash);
                        try
                        {
                            if (File.Exists(fullPath) && !keptAvatars.Any(k => string.Equals(k.FileName, avatar.FileName, StringComparison.OrdinalIgnoreCase)))
                            {
                                File.Delete(fullPath);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not delete duplicate file {Path}", fullPath);
                        }

                        removedCount++;
                    }
                    else
                    {
                        seenHashes.Add(hash);
                        keptAvatars.Add(avatar);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to read avatar file {Path}, keeping entry", fullPath);
                    keptAvatars.Add(avatar);
                }
            }

            if (removedCount > 0)
            {
                config.AvailableAvatars = keptAvatars;
                UserAvatarsPlugin.Instance?.SaveConfiguration();
                _logger.LogInformation("Deduplication complete: removed {Count} duplicate/orphaned avatars.", removedCount);
            }

            return removedCount;
        }

        /// <summary>
        /// Saves a single avatar from an incoming stream with duplicate prevention.
        /// </summary>
        /// <param name="stream">The image data stream.</param>
        /// <param name="originalFileName">Original file name.</param>
        /// <param name="category">Avatar category (optional).</param>
        /// <returns>The created or existing AvatarInfo object.</returns>
        public async Task<AvatarInfo> SaveAvatarAsync(Stream stream, string originalFileName, string category = "")
        {
            var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
            if (!SupportedImageExtensions.Contains(ext))
            {
                throw new ArgumentException($"Unsupported image extension '{ext}'");
            }

            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream).ConfigureAwait(false);
            var bytes = memoryStream.ToArray();
            var hash = ComputeHash(bytes);

            var existingMap = GetExistingAvatarHashes();
            if (existingMap.TryGetValue(hash, out var existingAvatar))
            {
                _logger.LogInformation("Avatar already exists (hash {Hash}), skipping duplicate for {Name}", hash, originalFileName);
                return existingAvatar;
            }

            var id = Guid.NewGuid().ToString("N");
            var sanitizedName = Path.GetFileNameWithoutExtension(originalFileName).Trim();
            var resolvedName = _avatarNameResolver.ResolveName(sanitizedName, category);
            var avatarName = string.IsNullOrWhiteSpace(resolvedName) ? (string.IsNullOrWhiteSpace(sanitizedName) ? id : sanitizedName) : resolvedName;
            var fileName = $"{id}{ext}";
            var destinationPath = Path.Combine(_avatarDirectory, fileName);

            await File.WriteAllBytesAsync(destinationPath, bytes).ConfigureAwait(false);

            var avatar = new AvatarInfo
            {
                Id = id,
                Name = avatarName,
                FileName = fileName,
                DateAdded = DateTime.UtcNow,
                Category = (category ?? string.Empty).Trim()
            };

            var config = UserAvatarsPlugin.Config;
            config.AvailableAvatars ??= new List<AvatarInfo>();
            config.AvailableAvatars.Add(avatar);

            UserAvatarsPlugin.Instance?.SaveConfiguration();
            _logger.LogInformation("Saved avatar {Name} ({Id}) in category '{Category}'", avatar.Name, avatar.Id, avatar.Category);

            return avatar;
        }

        /// <summary>
        /// Extracts and saves multiple avatars from a ZIP archive with duplicate prevention.
        /// Subfolders inside the zip are automatically treated as categories.
        /// </summary>
        /// <param name="zipStream">The zip file stream.</param>
        /// <param name="defaultCategory">Default fallback category if none detected in zip.</param>
        /// <returns>Extraction summary with count, duplicate count, and categories.</returns>
        public async Task<(int Count, int Duplicates, List<string> Categories)> ExtractAndSaveZipAsync(Stream zipStream, string defaultCategory = "")
        {
            var addedAvatars = new List<AvatarInfo>();
            var detectedCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var existingHashes = GetExistingAvatarHashes().Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var duplicateCount = 0;

            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: false);

            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name) ||
                    entry.FullName.Contains("__MACOSX", StringComparison.OrdinalIgnoreCase) ||
                    entry.Name.StartsWith("._", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var ext = Path.GetExtension(entry.Name).ToLowerInvariant();
                if (!SupportedImageExtensions.Contains(ext))
                {
                    continue;
                }

                var category = defaultCategory;
                var directoryName = Path.GetDirectoryName(entry.FullName)?.Replace('\\', '/').Trim();
                if (!string.IsNullOrEmpty(directoryName))
                {
                    var folderParts = directoryName.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    if (folderParts.Length > 0)
                    {
                        var rawFolder = folderParts[0].Trim();
                        if (OnlinePackService.PackDisplayNames.TryGetValue(rawFolder, out var mappedFolder))
                        {
                            category = mappedFolder;
                        }
                        else
                        {
                            category = rawFolder;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(category))
                {
                    category = string.IsNullOrWhiteSpace(defaultCategory) ? string.Empty : defaultCategory.Trim();
                }
                else if (!string.IsNullOrWhiteSpace(defaultCategory))
                {
                    if (string.Equals(category, defaultCategory, StringComparison.OrdinalIgnoreCase) ||
                        (OnlinePackService.PackDisplayNames.TryGetValue(category, out var mapped) && string.Equals(mapped, defaultCategory, StringComparison.OrdinalIgnoreCase)))
                    {
                        category = defaultCategory.Trim();
                    }
                }

                if (!string.IsNullOrEmpty(category))
                {
                    detectedCategories.Add(category);
                }

                byte[] fileBytes;
                using (var entryStream = entry.Open())
                using (var ms = new MemoryStream())
                {
                    await entryStream.CopyToAsync(ms).ConfigureAwait(false);
                    fileBytes = ms.ToArray();
                }

                if (fileBytes.Length == 0)
                {
                    continue;
                }

                var hash = ComputeHash(fileBytes);
                if (existingHashes.Contains(hash))
                {
                    duplicateCount++;
                    _logger.LogDebug("Skipping duplicate entry in ZIP: {Name} (Hash: {Hash})", entry.Name, hash);
                    continue;
                }

                var id = Guid.NewGuid().ToString("N");
                var sanitizedName = Path.GetFileNameWithoutExtension(entry.Name).Trim();
                var resolvedName = _avatarNameResolver.ResolveName(sanitizedName, category);
                var avatarName = string.IsNullOrWhiteSpace(resolvedName) ? (string.IsNullOrWhiteSpace(sanitizedName) ? id : sanitizedName) : resolvedName;
                var storedFileName = $"{id}{ext}";
                var destinationPath = Path.Combine(_avatarDirectory, storedFileName);

                var fullDestinationPath = Path.GetFullPath(destinationPath);
                if (!fullDestinationPath.StartsWith(Path.GetFullPath(_avatarDirectory), StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning("Zip Slip attempt detected for entry {Entry}", entry.FullName);
                    continue;
                }

                await File.WriteAllBytesAsync(fullDestinationPath, fileBytes).ConfigureAwait(false);
                existingHashes.Add(hash);

                addedAvatars.Add(new AvatarInfo
                {
                    Id = id,
                    Name = avatarName,
                    FileName = storedFileName,
                    DateAdded = DateTime.UtcNow,
                    Category = category
                });
            }

            if (addedAvatars.Count > 0)
            {
                var config = UserAvatarsPlugin.Config;
                config.AvailableAvatars ??= new List<AvatarInfo>();
                config.AvailableAvatars.AddRange(addedAvatars);
                UserAvatarsPlugin.Instance?.SaveConfiguration();

                _logger.LogInformation("Imported {Count} avatars from ZIP with {CatCount} categories ({Dupes} duplicates skipped).", addedAvatars.Count, detectedCategories.Count, duplicateCount);
            }

            return (addedAvatars.Count, duplicateCount, detectedCategories.ToList());
        }

        /// <summary>
        /// Deletes an avatar from the pool.
        /// </summary>
        /// <param name="avatarId">The avatar ID.</param>
        /// <returns>True if deleted; otherwise false.</returns>
        public bool DeleteAvatar(string avatarId)
        {
            try
            {
                var config = UserAvatarsPlugin.Config;
                var avatar = config.AvailableAvatars?.FirstOrDefault(a => string.Equals(a.Id, avatarId, StringComparison.OrdinalIgnoreCase));
                if (avatar == null)
                {
                    return false;
                }

                var fullPath = Path.Combine(_avatarDirectory, avatar.FileName);
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }

                config.AvailableAvatars?.Remove(avatar);
                config.UserAvatars?.RemoveAll(u => string.Equals(u.AvatarId, avatarId, StringComparison.OrdinalIgnoreCase));
                UserAvatarsPlugin.Instance?.SaveConfiguration();

                _logger.LogInformation("Deleted avatar {Id} ({Name})", avatarId, avatar.Name);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete avatar {Id}", avatarId);
                return false;
            }
        }

        /// <summary>
        /// Deletes multiple avatars by their IDs.
        /// </summary>
        /// <param name="avatarIds">List of avatar IDs.</param>
        /// <returns>Number of successfully deleted avatars.</returns>
        public int DeleteAvatars(IEnumerable<string> avatarIds)
        {
            if (avatarIds == null) return 0;
            var deletedCount = 0;
            var idSet = new HashSet<string>(avatarIds, StringComparer.OrdinalIgnoreCase);

            var config = UserAvatarsPlugin.Config;
            if (config.AvailableAvatars == null) return 0;

            var avatarsToRemove = config.AvailableAvatars.Where(a => idSet.Contains(a.Id)).ToList();
            foreach (var avatar in avatarsToRemove)
            {
                var fullPath = Path.Combine(_avatarDirectory, avatar.FileName);
                if (File.Exists(fullPath))
                {
                    try { File.Delete(fullPath); } catch (Exception ex) { _logger.LogWarning(ex, "Failed to delete file {Path}", fullPath); }
                }
                config.AvailableAvatars.Remove(avatar);
                deletedCount++;
            }

            if (deletedCount > 0)
            {
                config.UserAvatars?.RemoveAll(u => idSet.Contains(u.AvatarId));
                UserAvatarsPlugin.Instance?.SaveConfiguration();
                _logger.LogInformation("Batch deleted {Count} avatars.", deletedCount);
            }

            return deletedCount;
        }

        /// <summary>
        /// Deletes all avatars belonging to a category.
        /// </summary>
        /// <param name="category">The category name.</param>
        /// <returns>Number of deleted avatars.</returns>
        public int DeleteCategory(string category)
        {
            var config = UserAvatarsPlugin.Config;
            if (config.AvailableAvatars == null) return 0;

            var avatarsInCategory = config.AvailableAvatars
                .Where(a => string.Equals(a.Category, category, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (avatarsInCategory.Count == 0) return 0;

            var deleted = DeleteAvatars(avatarsInCategory.Select(a => a.Id));

            if (config.InstalledPacks != null && config.InstalledPacks.Count > 0)
            {
                config.InstalledPacks.RemoveAll(p =>
                    string.Equals(p, category, StringComparison.OrdinalIgnoreCase) ||
                    (OnlinePackService.PackDisplayNames.TryGetValue(p, out var disp) && string.Equals(disp, category, StringComparison.OrdinalIgnoreCase)));
                UserAvatarsPlugin.Instance?.SaveConfiguration();
            }

            return deleted;
        }

        /// <summary>
        /// Updates the metadata of an avatar.
        /// </summary>
        /// <param name="avatarId">The avatar ID.</param>
        /// <param name="newName">The new name (optional).</param>
        /// <param name="newCategory">The new category (optional).</param>
        /// <returns>The updated AvatarInfo, or null if not found.</returns>
        public AvatarInfo? UpdateAvatar(string avatarId, string? newName, string? newCategory)
        {
            var config = UserAvatarsPlugin.Config;
            var avatar = config.AvailableAvatars?.FirstOrDefault(a => string.Equals(a.Id, avatarId, StringComparison.OrdinalIgnoreCase));
            if (avatar == null) return null;

            if (!string.IsNullOrWhiteSpace(newName))
            {
                avatar.Name = newName.Trim();
            }

            if (newCategory != null)
            {
                avatar.Category = newCategory.Trim();
            }

            UserAvatarsPlugin.Instance?.SaveConfiguration();
            _logger.LogInformation("Updated avatar {Id}: Name='{Name}', Category='{Category}'", avatarId, avatar.Name, avatar.Category);
            return avatar;
        }

        /// <summary>
        /// Renames a category across all avatars belonging to it.
        /// </summary>
        /// <param name="oldCategory">The old category name.</param>
        /// <param name="newCategory">The new category name.</param>
        /// <returns>Number of avatars updated.</returns>
        public int RenameCategory(string oldCategory, string newCategory)
        {
            var config = UserAvatarsPlugin.Config;
            if (config.AvailableAvatars == null) return 0;

            var avatars = config.AvailableAvatars
                .Where(a => string.Equals(a.Category, oldCategory, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var trimmedNew = (newCategory ?? string.Empty).Trim();
            foreach (var a in avatars)
            {
                a.Category = trimmedNew;
            }

            if (avatars.Count > 0)
            {
                UserAvatarsPlugin.Instance?.SaveConfiguration();
                _logger.LogInformation("Renamed category '{Old}' to '{New}' for {Count} avatars.", oldCategory, trimmedNew, avatars.Count);
            }

            return avatars.Count;
        }

        /// <summary>
        /// Enriches existing avatar names using the AvatarNameResolver mappings.
        /// </summary>
        /// <returns>Number of avatars whose names were updated.</returns>
        public int EnrichAllAvatarNames()
        {
            var config = UserAvatarsPlugin.Config;
            if (config.AvailableAvatars == null || config.AvailableAvatars.Count == 0)
            {
                return 0;
            }

            var enrichedCount = 0;
            foreach (var avatar in config.AvailableAvatars)
            {
                if (avatar == null) continue;

                var currentName = avatar.Name ?? string.Empty;
                var fileNameKey = Path.GetFileNameWithoutExtension(avatar.FileName ?? string.Empty);
                var idKey = avatar.Id ?? string.Empty;

                var candidates = new[] { currentName, fileNameKey, idKey };
                foreach (var candidate in candidates)
                {
                    if (string.IsNullOrWhiteSpace(candidate)) continue;

                    if (_avatarNameResolver.TryResolveName(candidate, avatar.Category, out var resolvedName))
                    {
                        if (!string.Equals(avatar.Name, resolvedName, StringComparison.Ordinal))
                        {
                            avatar.Name = resolvedName;
                            enrichedCount++;
                            break;
                        }
                    }
                }
            }

            if (enrichedCount > 0)
            {
                UserAvatarsPlugin.Instance?.SaveConfiguration();
                _logger.LogInformation("Enriched {Count} avatar names using avatar_names mapping.", enrichedCount);
            }

            return enrichedCount;
        }

        /// <summary>
        /// Sets the chosen avatar as the profile picture for a given Jellyfin user.
        /// </summary>
        /// <param name="userId">The user ID.</param>
        /// <param name="avatarId">The chosen avatar ID.</param>
        public async Task SetUserAvatarAsync(Guid userId, string avatarId)
        {
            var avatarPath = GetAvatarPath(avatarId);
            if (string.IsNullOrEmpty(avatarPath) || !File.Exists(avatarPath))
            {
                throw new FileNotFoundException($"Avatar image not found for id '{avatarId}'");
            }

            var user = _userManager.GetUserById(userId);
            if (user == null)
            {
                throw new KeyNotFoundException($"User with ID '{userId}' not found");
            }

            var extension = Path.GetExtension(avatarPath).ToLowerInvariant();
            var mimeType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                _ => "image/jpeg"
            };

            var userDataPath = Path.Combine(
                _serverConfigurationManager.ApplicationPaths.UserConfigurationDirectoryPath,
                user.Username);

            Directory.CreateDirectory(userDataPath);
            var profileImagePath = Path.Combine(userDataPath, "profile" + extension);

            if (user.ProfileImage is not null)
            {
                await _userManager.ClearProfileImageAsync(user).ConfigureAwait(false);
            }

            user.ProfileImage = new ImageInfo(profileImagePath);

            await using (var stream = File.OpenRead(avatarPath))
            {
                await _providerManager.SaveImage(stream, mimeType, profileImagePath).ConfigureAwait(false);
            }

            await _userManager.UpdateUserAsync(user).ConfigureAwait(false);

            // Record assignment in plugin configuration
            var config = UserAvatarsPlugin.Config;
            config.UserAvatars ??= new List<UserAvatarMapping>();
            var existingMapping = config.UserAvatars.FirstOrDefault(x => x.UserId == userId.ToString());
            if (existingMapping != null)
            {
                existingMapping.AvatarId = avatarId;
            }
            else
            {
                config.UserAvatars.Add(new UserAvatarMapping
                {
                    UserId = userId.ToString(),
                    AvatarId = avatarId
                });
            }

            UserAvatarsPlugin.Instance?.SaveConfiguration();
            _logger.LogInformation("Set avatar {AvatarId} for user {User}", avatarId, user.Username);
        }

        /// <summary>
        /// Assigns random avatars to users who currently have no profile picture if AutoAssign is enabled.
        /// </summary>
        public async Task<int> AssignRandomAvatarsToNewUsersAsync()
        {
            var config = UserAvatarsPlugin.Config;
            if (!config.EnableAutoAssign || config.AvailableAvatars == null || config.AvailableAvatars.Count == 0)
            {
                return 0;
            }

            var users = GetAllUsers().ToList();
            var assignedCount = 0;
            var random = new Random();

            foreach (var user in users)
            {
                if (user.ProfileImage == null)
                {
                    try
                    {
                        var randomAvatar = config.AvailableAvatars[random.Next(config.AvailableAvatars.Count)];
                        await SetUserAvatarAsync(user.Id, randomAvatar.Id).ConfigureAwait(false);
                        assignedCount++;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed auto-assigning avatar to user {User}", user.Username);
                    }
                }
            }

            return assignedCount;
        }

        /// <summary>
        /// Gets all currently available avatars, optionally filtered by category and query.
        /// </summary>
        public List<AvatarInfo> GetAvailableAvatars(string? category = null, string? query = null)
        {
            var avatars = GetAvailableAvatars().AsEnumerable();
            if (!string.IsNullOrWhiteSpace(category))
            {
                avatars = avatars.Where(a => string.Equals(a.Category, category, StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(query))
            {
                avatars = avatars.Where(a => (!string.IsNullOrEmpty(a.Name) && a.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                                          || (!string.IsNullOrEmpty(a.Category) && a.Category.Contains(query, StringComparison.OrdinalIgnoreCase)));
            }
            return avatars.ToList();
        }

        /// <summary>
        /// Gets all avatar categories with item counts.
        /// </summary>
        public List<CategoryCountInfo> GetCategories()
        {
            var avatars = GetAvailableAvatars();
            return avatars
                .GroupBy(a => string.IsNullOrWhiteSpace(a.Category) ? "Uncategorized" : a.Category.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => new CategoryCountInfo
                {
                    Name = g.Key,
                    Count = g.Count()
                })
                .OrderBy(c => c.Name)
                .ToList();
        }

        /// <summary>
        /// Gets the avatar file path by avatar ID.
        /// </summary>
        public string? GetAvatarFilePath(string avatarId) => GetAvatarPath(avatarId);

        /// <summary>
        /// Sets a user's avatar.
        /// </summary>
        public async Task<bool> AssignAvatarToUserAsync(Guid userId, string avatarId)
        {
            try
            {
                await SetUserAvatarAsync(userId, avatarId).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set avatar {AvatarId} for user {UserId}", avatarId, userId);
                return false;
            }
        }

        /// <summary>
        /// Removes a user's profile avatar.
        /// </summary>
        public async Task<bool> RemoveUserAvatarAsync(Guid userId)
        {
            try
            {
                var user = _userManager.GetUserById(userId);
                if (user == null) return false;

                if (user.ProfileImage is not null)
                {
                    await _userManager.ClearProfileImageAsync(user).ConfigureAwait(false);
                    user.ProfileImage = null;
                    await _userManager.UpdateUserAsync(user).ConfigureAwait(false);
                }

                var config = UserAvatarsPlugin.Config;
                config.UserAvatars?.RemoveAll(x => x.UserId == userId.ToString());
                UserAvatarsPlugin.Instance?.SaveConfiguration();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove avatar for user {UserId}", userId);
                return false;
            }
        }

        private IEnumerable<Jellyfin.Database.Implementations.Entities.User> GetAllUsers()
        {
            var managerObj = (object)_userManager;
            var getUsersMethod = managerObj.GetType().GetMethod("GetUsers", Type.EmptyTypes);
            if (getUsersMethod != null)
            {
                return (IEnumerable<Jellyfin.Database.Implementations.Entities.User>)(getUsersMethod.Invoke(_userManager, null) ?? Enumerable.Empty<Jellyfin.Database.Implementations.Entities.User>());
            }

            var usersProperty = managerObj.GetType().GetProperty("Users");
            if (usersProperty != null)
            {
                return (IEnumerable<Jellyfin.Database.Implementations.Entities.User>)(usersProperty.GetValue(_userManager) ?? Enumerable.Empty<Jellyfin.Database.Implementations.Entities.User>());
            }

            return Enumerable.Empty<Jellyfin.Database.Implementations.Entities.User>();
        }
    }
}
