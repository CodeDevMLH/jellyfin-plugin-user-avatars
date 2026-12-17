using System;
using System.Text;
using Jellyfin.Plugin.UserAvatars.Model;

namespace Jellyfin.Plugin.UserAvatars.Helpers
{
    /// <summary>
    /// File transformation patch handlers for fallback web injection.
    /// </summary>
    public static class TransformationPatches
    {
        /// <summary>
        /// Transforms index.html content to inject UserAvatars scripts and styles.
        /// </summary>
        /// <param name="payload">The patch request payload.</param>
        /// <returns>Modified HTML content.</returns>
        public static string IndexHtml(PatchRequestPayload payload)
        {
            string? originalContents = payload?.Contents;

            if (string.IsNullOrEmpty(originalContents))
            {
                return originalContents ?? string.Empty;
            }

            try
            {
                if (UserAvatarsPlugin.Instance?.Configuration?.IsEnabled != true)
                {
                    return originalContents;
                }

                var builder = new StringBuilder(originalContents);

                if (!originalContents.Contains(ScriptInjector.ScriptTag, StringComparison.Ordinal))
                {
                    var scriptIndex = originalContents.LastIndexOf(ScriptInjector.ScriptMarker, StringComparison.OrdinalIgnoreCase);
                    if (scriptIndex != -1)
                    {
                        builder.Insert(scriptIndex, ScriptInjector.ScriptTag + Environment.NewLine);
                    }
                }

                if (!originalContents.Contains(ScriptInjector.CssTag, StringComparison.Ordinal))
                {
                    var cssIndex = originalContents.LastIndexOf(ScriptInjector.CssMarker, StringComparison.OrdinalIgnoreCase);
                    if (cssIndex != -1)
                    {
                        builder.Insert(cssIndex, ScriptInjector.CssTag + Environment.NewLine);
                    }
                }

                return builder.ToString();
            }
            catch
            {
                return originalContents;
            }
        }
    }
}
