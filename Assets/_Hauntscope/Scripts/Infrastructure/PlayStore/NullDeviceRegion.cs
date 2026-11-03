using Hauntscope.Core.Services;

namespace Hauntscope.Infrastructure.PlayStore
{
    public sealed class NullDeviceRegion : IDeviceRegion
    {
        public string CountryCode => string.Empty;
    }
}
