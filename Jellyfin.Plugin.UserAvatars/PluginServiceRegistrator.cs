using Jellyfin.Plugin.UserAvatars.Services;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.UserAvatars
{
    /// <summary>
    /// Service registrator for the UserAvatars plugin.
    /// Registers AvatarService, OnlinePackService, and HttpClient for dependency injection.
    /// </summary>
    public class PluginServiceRegistrator : IPluginServiceRegistrator
    {
        /// <inheritdoc />
        public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
        {
            serviceCollection.AddHttpClient();
            serviceCollection.AddSingleton<AvatarNameResolver>();
            serviceCollection.AddSingleton<AvatarService>();
            serviceCollection.AddSingleton<OnlinePackService>();
        }
    }
}
