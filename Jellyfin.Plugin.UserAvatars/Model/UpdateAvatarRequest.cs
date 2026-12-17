namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Request payload for updating avatar metadata.
    /// </summary>
    public class UpdateAvatarRequest
    {
        /// <summary>
        /// Gets or sets the avatar name.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the category name.
        /// </summary>
        public string? Category { get; set; }
    }
}
