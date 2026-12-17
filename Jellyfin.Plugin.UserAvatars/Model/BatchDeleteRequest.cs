using System.Collections.Generic;

namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Request payload for batch deleting avatars.
    /// </summary>
    public class BatchDeleteRequest
    {
        /// <summary>
        /// Gets or sets the list of avatar IDs to delete.
        /// </summary>
        public List<string> AvatarIds { get; set; } = new();
    }
}
