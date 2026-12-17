using System;

namespace Jellyfin.Plugin.UserAvatars.Configuration
{
    /// <summary>
    /// Represents information about an avatar in the collection.
    /// </summary>
    public class AvatarInfo
    {
        /// <summary>
        /// Gets or sets the unique identifier for the avatar.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name of the avatar.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the physical file name of the avatar image.
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date and time when the avatar was added.
        /// </summary>
        public DateTime DateAdded { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the category of the avatar.
        /// </summary>
        public string Category { get; set; } = string.Empty;
    }
}
