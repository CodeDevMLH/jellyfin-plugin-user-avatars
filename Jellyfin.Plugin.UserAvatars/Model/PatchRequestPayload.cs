namespace Jellyfin.Plugin.UserAvatars.Model
{
    /// <summary>
    /// Payload used when transforming web files via the FileTransformation plugin.
    /// </summary>
    public class PatchRequestPayload
    {
        /// <summary>
        /// Gets or sets the file contents to patch.
        /// </summary>
        public string? Contents { get; set; }
    }
}
