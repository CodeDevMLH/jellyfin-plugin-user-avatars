using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Jellyfin.Plugin.UserAvatars.Configuration;
using Jellyfin.Plugin.UserAvatars.Model;
using Jellyfin.Plugin.UserAvatars.Services;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.UserAvatars.Api
{
    /// <summary>
    /// Controller for serving UserAvatars resources, configuration, and avatar endpoints.
    /// </summary>
    [ApiController]
    [Route("UserAvatars")]
    public class UserAvatarsController : ControllerBase
    {
        private readonly AvatarService _avatarService;
        private readonly OnlinePackService _onlinePackService;
        private readonly IUserManager _userManager;
        private readonly ILogger<UserAvatarsController> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserAvatarsController"/> class.
        /// </summary>
        /// <param name="avatarService">The avatar service.</param>
        /// <param name="onlinePackService">The online pack service.</param>
        /// <param name="userManager">The user manager.</param>
        /// <param name="logger">The logger instance.</param>
        public UserAvatarsController(
            AvatarService avatarService,
            OnlinePackService onlinePackService,
            IUserManager userManager,
            ILogger<UserAvatarsController> logger)
        {
            _avatarService = avatarService;
            _onlinePackService = onlinePackService;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>
        /// Gets the plugin configuration.
        /// </summary>
        /// <returns>The plugin configuration object.</returns>
        [HttpGet("Config")]
        [AllowAnonymous]
        [Produces("application/json")]
        public ActionResult<PluginConfiguration> GetConfig()
        {
            return UserAvatarsPlugin.Config;
        }

        /// <summary>
        /// Updates the plugin configuration (Admin only).
        /// </summary>
        /// <param name="configuration">Updated configuration.</param>
        /// <returns>Status result.</returns>
        [HttpPost("Config")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult UpdateConfig([FromBody] PluginConfiguration configuration)
        {
            if (configuration == null)
            {
                return BadRequest("Configuration cannot be null");
            }

            var current = UserAvatarsPlugin.Config;
            current.IsEnabled = configuration.IsEnabled;
            current.EnableAutoAssign = configuration.EnableAutoAssign;
            current.AllowUserUploads = configuration.AllowUserUploads;

            UserAvatarsPlugin.Instance?.SaveConfiguration();
            return Ok(current);
        }

        /// <summary>
        /// Serves embedded web resources (JS, CSS, SVGs, images).
        /// </summary>
        /// <param name="path">The resource subpath.</param>
        /// <returns>The file resource stream.</returns>
        [HttpGet("Resources/{*path}")]
        [AllowAnonymous]
        public IActionResult GetResource(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path.Contains("..", StringComparison.Ordinal))
            {
                return BadRequest();
            }

            var assembly = typeof(UserAvatarsPlugin).Assembly;
            var resourcePath = path.TrimStart('/').Replace('/', '.').Replace('\\', '.');
            var resourceName = $"Jellyfin.Plugin.UserAvatars.Web.{resourcePath}";

            var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                return NotFound($"Resource not found: {resourceName}");
            }

            var contentType = GetContentType(path);
            return File(stream, contentType);
        }

        /// <summary>
        /// Gets all available avatars.
        /// </summary>
        /// <param name="category">Optional category filter.</param>
        /// <param name="query">Optional search query.</param>
        /// <returns>List of matching avatars.</returns>
        [HttpGet("Avatars")]
        [AllowAnonymous]
        [Produces("application/json")]
        public ActionResult<List<AvatarInfo>> GetAvatars([FromQuery] string? category = null, [FromQuery] string? query = null)
        {
            var avatars = _avatarService.GetAvailableAvatars(category, query);
            return Ok(avatars);
        }

        /// <summary>
        /// Gets all avatar categories with item counts.
        /// </summary>
        /// <returns>List of categories with counts.</returns>
        [HttpGet("Avatars/Categories")]
        [AllowAnonymous]
        [Produces("application/json")]
        public ActionResult<List<CategoryCountInfo>> GetCategories()
        {
            var categories = _avatarService.GetCategories();
            return Ok(categories);
        }

        /// <summary>
        /// Serves an avatar image file by ID.
        /// </summary>
        /// <param name="avatarId">The avatar ID.</param>
        /// <returns>The image stream.</returns>
        [HttpGet("Image/{avatarId}")]
        [AllowAnonymous]
        public IActionResult GetAvatarImage(string avatarId)
        {
            var filePath = _avatarService.GetAvatarFilePath(avatarId);
            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var contentType = GetContentType(filePath);
            return PhysicalFile(filePath, contentType);
        }

        /// <summary>
        /// Sets a user's profile avatar to a selected avatar or random one.
        /// </summary>
        /// <param name="request">Request containing UserId and AvatarId.</param>
        /// <returns>Result.</returns>
        [HttpPost("User/SetAvatar")]
        [HttpPost("SetAvatar")]
        [Authorize]
        public async Task<IActionResult> SetUserAvatar([FromBody] SetAvatarRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.AvatarId))
            {
                return BadRequest("AvatarId is required");
            }

            var currentUserId = GetCurrentUserId();
            var targetUserId = request.UserId.HasValue && request.UserId.Value != Guid.Empty
                ? request.UserId.Value
                : currentUserId;

            if (targetUserId == Guid.Empty)
            {
                return BadRequest("UserId is required or user is not authenticated");
            }

            var isAdmin = IsUserAdmin();

            if (currentUserId != Guid.Empty && currentUserId != targetUserId && !isAdmin)
            {
                return Forbid();
            }

            var success = await _avatarService.AssignAvatarToUserAsync(targetUserId, request.AvatarId).ConfigureAwait(false);
            if (!success)
            {
                return BadRequest("Failed to set avatar");
            }

            return Ok(new { success = true });
        }

        /// <summary>
        /// Removes a user's avatar.
        /// </summary>
        /// <param name="userId">The user ID.</param>
        /// <returns>Result.</returns>
        [HttpDelete("User/Avatar")]
        [HttpDelete("Avatar")]
        [Authorize]
        public async Task<IActionResult> RemoveUserAvatar([FromQuery] Guid userId)
        {
            if (userId == Guid.Empty)
            {
                return BadRequest("UserId is required");
            }

            var requestingUserId = GetCurrentUserId();
            var isAdmin = IsUserAdmin();

            if (requestingUserId != Guid.Empty && requestingUserId != userId && !isAdmin)
            {
                return Forbid();
            }

            var success = await _avatarService.RemoveUserAvatarAsync(userId).ConfigureAwait(false);
            return Ok(new { success });
        }

        /// <summary>
        /// Uploads one or multiple avatar images or a ZIP archive containing avatars.
        /// Only administrators can upload by default; non-administrators may upload single images if AllowUserUploads is enabled.
        /// </summary>
        /// <param name="category">Optional default category.</param>
        /// <returns>Summary of uploaded avatars.</returns>
        [HttpPost("Upload")]
        [Authorize]
        public async Task<IActionResult> Upload([FromQuery] string? category = null)
        {
            var isAdmin = IsUserAdmin();
            if (!isAdmin && !UserAvatarsPlugin.Config.AllowUserUploads)
            {
                return Forbid();
            }

            if (!Request.HasFormContentType)
            {
                return BadRequest("Invalid form content type");
            }

            var form = await Request.ReadFormAsync().ConfigureAwait(false);
            var files = form.Files;
            if (files == null || files.Count == 0)
            {
                return BadRequest("No files uploaded");
            }

            var totalCount = 0;
            var categories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                foreach (var file in files)
                {
                    if (file.Length == 0) continue;

                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

                    if (ext == ".zip")
                    {
                        if (!isAdmin)
                        {
                            return Forbid();
                        }

                        await using var stream = file.OpenReadStream();
                        var (zipCount, zipDupes, zipCategories) = await _avatarService.ExtractAndSaveZipAsync(stream, category ?? string.Empty).ConfigureAwait(false);
                        totalCount += zipCount;
                        foreach (var cat in zipCategories) categories.Add(cat);
                    }
                    else if (ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".gif")
                    {
                        await using var stream = file.OpenReadStream();
                        var saved = await _avatarService.SaveAvatarAsync(stream, file.FileName, category ?? string.Empty).ConfigureAwait(false);
                        totalCount++;
                        if (!string.IsNullOrEmpty(saved.Category)) categories.Add(saved.Category);
                    }
                    else
                    {
                        return BadRequest($"Unsupported file type '{ext}'. Allowed formats: JPG, PNG, WEBP, GIF{(isAdmin ? ", ZIP" : "")}.");
                    }
                }

                return Ok(new
                {
                    success = true,
                    count = totalCount,
                    categories = categories.ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process upload");
                return StatusCode(500, "Failed to upload avatar(s): " + ex.Message);
            }
        }

        /// <summary>
        /// Deletes an avatar (Admin only).
        /// </summary>
        /// <param name="avatarId">The avatar ID.</param>
        /// <returns>Result.</returns>
        [HttpDelete("Avatars/{avatarId}")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult DeleteAvatar(string avatarId)
        {
            var deleted = _avatarService.DeleteAvatar(avatarId);
            return deleted ? Ok(new { success = true }) : NotFound();
        }

        /// <summary>
        /// Deletes multiple avatars in batch (Admin only).
        /// </summary>
        /// <param name="request">Request containing list of avatar IDs.</param>
        /// <returns>Result with count of deleted avatars.</returns>
        [HttpPost("Avatars/BatchDelete")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult BatchDelete([FromBody] BatchDeleteRequest request)
        {
            if (request == null || request.AvatarIds == null || request.AvatarIds.Count == 0)
            {
                return BadRequest("No avatar IDs provided");
            }

            var deleted = _avatarService.DeleteAvatars(request.AvatarIds);
            return Ok(new { success = true, count = deleted });
        }

        /// <summary>
        /// Deletes an entire category and all its avatars (Admin only).
        /// </summary>
        /// <param name="category">The category name.</param>
        /// <returns>Result with count of deleted avatars.</returns>
        [HttpDelete("Categories/{category}")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult DeleteCategory([FromRoute] string category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return BadRequest("Category name is required");
            }

            var deleted = _avatarService.DeleteCategory(category);
            return Ok(new { success = true, count = deleted });
        }

        /// <summary>
        /// Renames an existing category across all avatars (Admin only).
        /// </summary>
        /// <param name="request">Old and new category names.</param>
        /// <returns>Result with count of updated avatars.</returns>
        [HttpPut("Categories/Rename")]
        [HttpPost("Categories/Rename")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult RenameCategory([FromBody] RenameCategoryRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.OldCategory))
            {
                return BadRequest("Old category name is required");
            }

            var updated = _avatarService.RenameCategory(request.OldCategory, request.NewCategory);
            return Ok(new { success = true, count = updated });
        }

        /// <summary>
        /// Updates avatar name and category metadata (Admin only).
        /// </summary>
        /// <param name="avatarId">The avatar ID.</param>
        /// <param name="request">Updated metadata.</param>
        /// <returns>The updated avatar or 404.</returns>
        [HttpPut("Avatars/{avatarId}")]
        [HttpPost("Avatars/{avatarId}")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult UpdateAvatar([FromRoute] string avatarId, [FromBody] UpdateAvatarRequest request)
        {
            if (string.IsNullOrWhiteSpace(avatarId) || request == null)
            {
                return BadRequest("Avatar ID and request body are required");
            }

            var updated = _avatarService.UpdateAvatar(avatarId, request.Name, request.Category);
            return updated != null ? Ok(updated) : NotFound();
        }

        /// <summary>
        /// Runs deduplication across installed avatars and removes duplicates (Admin only).
        /// </summary>
        /// <returns>Result with count of removed duplicates.</returns>
        [HttpPost("Avatars/Deduplicate")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult Deduplicate()
        {
            var removed = _avatarService.DeduplicateAvatars();
            return Ok(new { success = true, count = removed });
        }

        /// <summary>
        /// Enriches all existing avatar names using the built-in and custom name resolver mappings (Admin only).
        /// </summary>
        /// <returns>Result with count of enriched avatars.</returns>
        [HttpPost("Avatars/EnrichNames")]
        [Authorize(Policy = "RequiresElevation")]
        public IActionResult EnrichAvatarNames()
        {
            var enriched = _avatarService.EnrichAllAvatarNames();
            return Ok(new { success = true, count = enriched });
        }

        /// <summary>
        /// Gets available online avatar packs.
        /// </summary>
        /// <returns>List of online avatar packs.</returns>
        [HttpGet("Packs")]
        [AllowAnonymous]
        public async Task<ActionResult<List<OnlinePackInfo>>> GetOnlinePacks()
        {
            var packs = await _onlinePackService.GetAvailablePacksAsync().ConfigureAwait(false);
            return Ok(packs);
        }

        /// <summary>
        /// Imports an online pack by ID or URL (Admin only).
        /// </summary>
        /// <param name="request">Import request.</param>
        /// <returns>Import summary.</returns>
        [HttpPost("Packs/Import")]
        [Authorize(Policy = "RequiresElevation")]
        public async Task<IActionResult> ImportPack([FromBody] ImportOnlinePacksRequest request)
        {
            if (request == null || request.PackIds == null || request.PackIds.Count == 0)
            {
                return BadRequest("No packs specified for import");
            }

            var availablePacks = await _onlinePackService.GetAvailablePacksAsync().ConfigureAwait(false);
            var totalCount = 0;
            var totalDupes = 0;

            foreach (var packId in request.PackIds)
            {
                var pack = availablePacks.FirstOrDefault(p => string.Equals(p.Id, packId, StringComparison.OrdinalIgnoreCase));
                if (pack != null && !string.IsNullOrEmpty(pack.DownloadUrl))
                {
                    var (count, dupes, _) = await _onlinePackService.ImportPackAsync(pack.DownloadUrl, pack.Category).ConfigureAwait(false);
                    totalCount += count;
                    totalDupes += dupes;

                    var config = UserAvatarsPlugin.Config;
                    config.InstalledPacks ??= new List<string>();
                    if (!config.InstalledPacks.Contains(pack.Id, StringComparer.OrdinalIgnoreCase))
                    {
                        config.InstalledPacks.Add(pack.Id);
                    }
                    UserAvatarsPlugin.Instance?.SaveConfiguration();
                }
            }

            return Ok(new { success = true, count = totalCount, duplicates = totalDupes });
        }

        private bool IsUserAdmin()
        {
            if (User.IsInRole("Administrator")
                || (User.Identity?.IsAuthenticated == true && User.HasClaim("IsAdministrator", "true"))
                || User.HasClaim(ClaimTypes.Role, "Administrator")
                || User.HasClaim("role", "Administrator"))
            {
                return true;
            }

            var userId = GetCurrentUserId();
            if (userId != Guid.Empty)
            {
                var user = _userManager.GetUserById(userId);
                if (user != null)
                {
                    // Check HasPermission via reflection if available
                    var hasPermissionMethod = user.GetType().GetMethod("HasPermission");
                    if (hasPermissionMethod != null)
                    {
                        var paramType = hasPermissionMethod.GetParameters()[0].ParameterType;
                        if (Enum.TryParse(paramType, "IsAdministrator", true, out var enumVal))
                        {
                            var result = hasPermissionMethod.Invoke(user, new[] { enumVal });
                            if (result is true) return true;
                        }
                    }

                    // Check Permissions collection if available
                    var permissionsProp = user.GetType().GetProperty("Permissions");
                    if (permissionsProp != null)
                    {
                        if (permissionsProp.GetValue(user) is System.Collections.IEnumerable perms)
                        {
                            foreach (var p in perms)
                            {
                                var kind = p.GetType().GetProperty("Kind")?.GetValue(p)?.ToString();
                                var val = p.GetType().GetProperty("Value")?.GetValue(p);
                                if (string.Equals(kind, "IsAdministrator", StringComparison.OrdinalIgnoreCase) && val is true)
                                {
                                    return true;
                                }
                            }
                        }
                    }

                    // Check Policy.IsAdministrator if available
                    var policyProp = user.GetType().GetProperty("Policy");
                    if (policyProp != null)
                    {
                        var policy = policyProp.GetValue(user);
                        if (policy != null)
                        {
                            var isAdm = policy.GetType().GetProperty("IsAdministrator")?.GetValue(policy);
                            if (isAdm is true) return true;
                        }
                    }
                }
            }

            return false;
        }

        private Guid GetCurrentUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("UserId")?.Value
                ?? User.FindFirst("userId")?.Value
                ?? User.FindFirst("sub")?.Value;

            if (Guid.TryParse(claim, out var id) && id != Guid.Empty)
            {
                return id;
            }

            var usernameClaim = User.FindFirst(ClaimTypes.Name)?.Value
                ?? User.FindFirst("name")?.Value
                ?? User.Identity?.Name;

            if (!string.IsNullOrWhiteSpace(usernameClaim))
            {
                var user = _userManager.GetUserByName(usernameClaim);
                if (user != null)
                {
                    return user.Id;
                }
            }

            return Guid.Empty;
        }

        private static string GetContentType(string path)
        {
            if (path.EndsWith(".js", StringComparison.OrdinalIgnoreCase)) return "application/javascript";
            if (path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)) return "text/css";
            if (path.EndsWith(".html", StringComparison.OrdinalIgnoreCase)) return "text/html";
            if (path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)) return "image/svg+xml";
            if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return "image/png";
            if (path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)) return "image/jpeg";
            if (path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)) return "image/webp";
            if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) return "image/gif";
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return "application/json";
            return "application/octet-stream";
        }
    }
}
