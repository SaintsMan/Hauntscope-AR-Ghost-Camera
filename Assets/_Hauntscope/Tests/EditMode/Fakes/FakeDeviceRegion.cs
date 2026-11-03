using Hauntscope.Core.Services;

namespace Hauntscope.Tests.EditMode.Fakes
{
    public sealed class FakeDeviceRegion : IDeviceRegion
    {
        public string CountryCode { get; set; } = string.Empty;
    }
}
