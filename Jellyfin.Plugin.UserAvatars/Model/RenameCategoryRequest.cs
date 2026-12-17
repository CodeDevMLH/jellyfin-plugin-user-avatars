namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Request payload for renaming an avatar category.
    /// </summary>
    public class RenameCategoryRequest
    {
        /// <summary>
        /// Gets or sets the original category name.
        /// </summary>
        public string OldCategory { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new category name.
        /// </summary>
        public string NewCategory { get; set; } = string.Empty;
    }
}
