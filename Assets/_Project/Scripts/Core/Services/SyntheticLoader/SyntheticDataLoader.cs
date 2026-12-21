using Core.Models;
using VContainer.Unity;

namespace Polymer.Services.SyntheticLoader
{
    public class SyntheticDataLoader : IInitializable
    {
        private readonly SyntheticNetworkConfig _config;
        private readonly ApplicationData _appData;

        public SyntheticDataLoader(SyntheticNetworkConfig config, ApplicationData appData)
        {
            _config = config;
            _appData = appData;
        }

        public void Initialize()
        {
            _appData.LoadError = null;
            _config.Generate(_appData);
        }
    }
}
