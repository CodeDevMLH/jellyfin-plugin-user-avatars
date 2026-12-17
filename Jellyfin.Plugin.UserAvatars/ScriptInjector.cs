using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Jellyfin.Plugin.UserAvatars.Helpers;
using MediaBrowser.Common.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;

namespace Jellyfin.Plugin.UserAvatars
{
    /// <summary>
    /// Handles injecting the UserAvatars script and stylesheet into the Jellyfin web interface.
    /// </summary>
    public class ScriptInjector
    {
        private readonly IApplicationPaths _appPaths;
        private readonly ILogger<ScriptInjector> _logger;

        /// <summary>
        /// Script tag injected into index.html.
        /// </summary>
        public const string ScriptTag = "<script src=\"../UserAvatars/Resources/userAvatars.js\" defer></script>";

        /// <summary>
        /// CSS tag injected into index.html.
        /// </summary>
        public const string CssTag = "<link rel=\"stylesheet\" href=\"../UserAvatars/Resources/userAvatars.css\" />";

        /// <summary>
        /// Marker where script tag is inserted.
        /// </summary>
        public const string ScriptMarker = "</body>";

        /// <summary>
        /// Marker where CSS tag is inserted.
        /// </summary>
        public const string CssMarker = "</head>";

        private static readonly Guid TransformationId = Guid.Parse("e4f5a32b-98c7-4d1a-b674-852109e43dfa");

        /// <summary>
        /// Initializes a new instance of the <see cref="ScriptInjector"/> class.
        /// </summary>
        /// <param name="appPaths">The application paths.</param>
        /// <param name="logger">The logger instance.</param>
        public ScriptInjector(IApplicationPaths appPaths, ILogger<ScriptInjector> logger)
        {
            _appPaths = appPaths;
            _logger = logger;
        }

        /// <summary>
        /// Injects the script and CSS tags into index.html if not already present.
        /// </summary>
        public void Inject()
        {
            try
            {
                var webPath = GetWebPath();
                if (string.IsNullOrEmpty(webPath))
                {
                    _logger.LogWarning("Could not find Jellyfin web path. Attempting FileTransformation fallback.");
                    RegisterFileTransformation();
                    return;
                }

                var indexPath = Path.Combine(webPath, "index.html");
                if (!File.Exists(indexPath))
                {
                    _logger.LogWarning("index.html not found at {Path}. Attempting FileTransformation fallback.", indexPath);
                    RegisterFileTransformation();
                    return;
                }

                var content = File.ReadAllText(indexPath);
                var modified = false;

                if (!content.Contains(ScriptTag, StringComparison.Ordinal))
                {
                    var index = content.IndexOf(ScriptMarker, StringComparison.OrdinalIgnoreCase);
                    if (index != -1)
                    {
                        content = content.Insert(index, ScriptTag + Environment.NewLine);
                        modified = true;
                    }
                }

                if (!content.Contains(CssTag, StringComparison.Ordinal))
                {
                    var index = content.IndexOf(CssMarker, StringComparison.OrdinalIgnoreCase);
                    if (index != -1)
                    {
                        content = content.Insert(index, CssTag + Environment.NewLine);
                        modified = true;
                    }
                }

                if (modified)
                {
                    File.WriteAllText(indexPath, content);
                    _logger.LogInformation("UserAvatars script and CSS successfully injected into index.html.");
                }
                else
                {
                    _logger.LogInformation("UserAvatars script and CSS already present in index.html.");
                }
            }
            catch (UnauthorizedAccessException)
            {
                _logger.LogWarning("Write access denied for index.html. Registering FileTransformation fallback.");
                RegisterFileTransformation();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error injecting UserAvatars resources. Attempting FileTransformation fallback.");
                RegisterFileTransformation();
            }
        }

        /// <summary>
        /// Removes the script and CSS tags from index.html.
        /// </summary>
        public void Remove()
        {
            UnregisterFileTransformation();

            try
            {
                var webPath = GetWebPath();
                if (string.IsNullOrEmpty(webPath))
                {
                    return;
                }

                var indexPath = Path.Combine(webPath, "index.html");
                if (!File.Exists(indexPath))
                {
                    return;
                }

                var content = File.ReadAllText(indexPath);
                var modified = false;

                if (content.Contains(ScriptTag, StringComparison.Ordinal))
                {
                    content = content.Replace(ScriptTag + Environment.NewLine, string.Empty).Replace(ScriptTag, string.Empty);
                    modified = true;
                }

                if (content.Contains(CssTag, StringComparison.Ordinal))
                {
                    content = content.Replace(CssTag + Environment.NewLine, string.Empty).Replace(CssTag, string.Empty);
                    modified = true;
                }

                if (modified)
                {
                    File.WriteAllText(indexPath, content);
                    _logger.LogInformation("UserAvatars script and CSS removed from index.html.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing UserAvatars script and CSS from index.html.");
            }
        }

        private string? GetWebPath()
        {
            var prop = _appPaths.GetType().GetProperty("WebPath", BindingFlags.Instance | BindingFlags.Public);
            return prop?.GetValue(_appPaths) as string;
        }

        private void RegisterFileTransformation()
        {
            _logger.LogInformation("UserAvatars: Registering file transformation fallback.");

            var payloads = new List<JObject>();
            var payload = new JObject
            {
                ["id"] = TransformationId.ToString(),
                ["fileNamePattern"] = "index.html",
                ["callbackAssembly"] = GetType().Assembly.FullName,
                ["callbackClass"] = typeof(TransformationPatches).FullName,
                ["callbackMethod"] = nameof(TransformationPatches.IndexHtml)
            };
            payloads.Add(payload);

            var fileTransformationAssembly = AssemblyLoadContext.All
                .SelectMany(x => x.Assemblies)
                .FirstOrDefault(x => x.FullName?.Contains(".FileTransformation") ?? false);

            if (fileTransformationAssembly != null)
            {
                var pluginInterfaceType = fileTransformationAssembly.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface");
                if (pluginInterfaceType != null)
                {
                    foreach (var p in payloads)
                    {
                        pluginInterfaceType.GetMethod("RegisterTransformation")?.Invoke(null, new object?[] { p });
                    }

                    _logger.LogInformation("UserAvatars file transformation registered successfully.");
                }
                else
                {
                    _logger.LogWarning("FileTransformation plugin found but PluginInterface missing.");
                }
            }
            else
            {
                _logger.LogWarning("FileTransformation assembly not found. Fallback not active.");
            }
        }

        private void UnregisterFileTransformation()
        {
            try
            {
                var fileTransformationAssembly = AssemblyLoadContext.All
                    .SelectMany(x => x.Assemblies)
                    .FirstOrDefault(x => x.FullName?.Contains(".FileTransformation") ?? false);

                if (fileTransformationAssembly != null)
                {
                    var pluginInterfaceType = fileTransformationAssembly.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface");
                    pluginInterfaceType?.GetMethod("RemoveTransformation")?.Invoke(null, new object?[] { TransformationId });
                    _logger.LogInformation("UserAvatars file transformation unregistered.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error unregistering UserAvatars file transformation.");
            }
        }
    }
}
