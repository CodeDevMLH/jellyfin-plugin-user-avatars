namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Information about an avatar category and its item count.
    /// </summary>
    public class CategoryCountInfo
    {
        /// <summary>
        /// Gets or sets the category name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of avatars in this category.
        /// </summary>
        public int Count { get; set; }
    }
}
