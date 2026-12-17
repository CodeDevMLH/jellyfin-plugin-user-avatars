using System.Collections.Generic;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.UserAvatars.Configuration
{
    /// <summary>
    /// Configuration settings for the User Avatars plugin.
    /// </summary>
    public class PluginConfiguration : BasePluginConfiguration
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PluginConfiguration"/> class.
        /// </summary>
        public PluginConfiguration()
        {
            IsEnabled = true;
            EnableAutoAssign = false;
            AllowUserUploads = true;
            AvailableAvatars = new List<AvatarInfo>();
            UserAvatars = new List<UserAvatarMapping>();
            InstalledPacks = new List<string>();
        }

        /// <summary>
        /// Gets or sets the list of installed online pack IDs.
        /// </summary>
        public List<string> InstalledPacks { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the plugin is enabled.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether new users without an avatar automatically receive a random one.
        /// </summary>
        public bool EnableAutoAssign { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether standard non-admin users can upload their own avatars.
        /// </summary>
        public bool AllowUserUploads { get; set; }

        /// <summary>
        /// Gets or sets the list of available avatars in the pool.
        /// </summary>
        public List<AvatarInfo> AvailableAvatars { get; set; }

        /// <summary>
        /// Gets or sets the list of user-avatar assignments.
        /// </summary>
        public List<UserAvatarMapping> UserAvatars { get; set; }
    }
}
