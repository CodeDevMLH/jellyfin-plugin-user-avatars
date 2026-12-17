using System.Collections.Generic;

namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Request payload for importing online packs.
    /// </summary>
    public class ImportOnlinePacksRequest
    {
        /// <summary>
        /// Gets or sets the list of pack IDs to import.
        /// </summary>
        public List<string> PackIds { get; set; } = new List<string>();
    }
}
