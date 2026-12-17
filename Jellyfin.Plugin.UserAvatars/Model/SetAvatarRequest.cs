using System;

namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Request payload for setting a user avatar.
    /// </summary>
    public class SetAvatarRequest
    {
        /// <summary>
        /// Gets or sets the ID of the avatar to set.
        /// </summary>
        public string AvatarId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the target user ID (optional; if omitted, sets for currently authenticated user).
        /// </summary>
        public Guid? UserId { get; set; }
    }
}
