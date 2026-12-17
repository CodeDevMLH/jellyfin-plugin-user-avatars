namespace Jellyfin.Plugin.UserAvatars.Configuration
{
    /// <summary>
    /// Represents a mapping between a Jellyfin user and an assigned avatar.
    /// </summary>
    public class UserAvatarMapping
    {
        /// <summary>
        /// Gets or sets the Jellyfin user ID.
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the avatar ID.
        /// </summary>
        public string AvatarId { get; set; } = string.Empty;
    }
}
