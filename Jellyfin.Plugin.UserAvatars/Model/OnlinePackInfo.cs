namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Information about a downloadable online avatar pack.
    /// </summary>
    public class OnlinePackInfo
    {
        /// <summary>
        /// Gets or sets the unique pack identifier.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the human-readable name of the pack.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the pack description.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the direct download URL for the pack zip.
        /// </summary>
        public string DownloadUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the download size in bytes.
        /// </summary>
        public long SizeBytes { get; set; }

        /// <summary>
        /// Gets or sets the estimated number of avatars in this pack.
        /// </summary>
        public int AvatarCount { get; set; }

        /// <summary>
        /// Gets or sets the category name assigned to this pack.
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether this pack is already imported.
        /// </summary>
        public bool IsInstalled { get; set; }
    }
}
