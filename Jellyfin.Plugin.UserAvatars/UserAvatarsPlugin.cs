using System;
using System.Collections.Generic;
using System.Globalization;
using Jellyfin.Plugin.UserAvatars.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.UserAvatars
{
    /// <summary>
    /// The main User Avatars plugin class.
    /// </summary>
    public class UserAvatarsPlugin : BasePlugin<PluginConfiguration>, IHasWebPages
    {
        private readonly ScriptInjector _scriptInjector;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserAvatarsPlugin"/> class.
        /// </summary>
        /// <param name="applicationPaths">Instance of <see cref="IApplicationPaths"/>.</param>
        /// <param name="xmlSerializer">Instance of <see cref="IXmlSerializer"/>.</param>
        /// <param name="loggerFactory">Instance of <see cref="ILoggerFactory"/>.</param>
        public UserAvatarsPlugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer, ILoggerFactory loggerFactory)
            : base(applicationPaths, xmlSerializer)
        {
            Instance = this;
            _scriptInjector = new ScriptInjector(applicationPaths, loggerFactory.CreateLogger<ScriptInjector>());

            if (Configuration.IsEnabled)
            {
                _scriptInjector.Inject();
            }
            else
            {
                _scriptInjector.Remove();
            }
        }

        /// <inheritdoc />
        public override void UpdateConfiguration(BasePluginConfiguration configuration)
        {
            var oldConfig = Configuration;
            base.UpdateConfiguration(configuration);

            if (Configuration.IsEnabled && !oldConfig.IsEnabled)
            {
                _scriptInjector.Inject();
            }
            else if (!Configuration.IsEnabled && oldConfig.IsEnabled)
            {
                _scriptInjector.Remove();
            }
        }

        /// <inheritdoc />
        public override string Name => "User Avatars";

        /// <inheritdoc />
        public override Guid Id => Guid.Parse("e4f5a32b-98c7-4d1a-b674-852109e43dfa");

        /// <summary>
        /// Gets the current plugin instance.
        /// </summary>
        public static UserAvatarsPlugin? Instance { get; private set; }

        /// <summary>
        /// Gets the current plugin configuration.
        /// </summary>
        public static PluginConfiguration Config => Instance?.Configuration ?? new PluginConfiguration();

        /// <inheritdoc />
        public IEnumerable<PluginPageInfo> GetPages()
        {
            return
            [
                new PluginPageInfo
                {
                    Name = Name,
                    DisplayName = "User Avatars",
                    EnableInMainMenu = true,
                    MenuIcon = "switch_account",
                    EmbeddedResourcePath = string.Format(CultureInfo.InvariantCulture, "{0}.Configuration.configPage.html", GetType().Namespace)
                }
            ];
        }
    }
}
