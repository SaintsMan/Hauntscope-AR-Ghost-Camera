namespace Hauntscope.Core.Services
{
    public interface IDeviceRegion
    {
        // ISO 3166 two-letter country of this device in any case; empty when the platform does not say.
        string CountryCode { get; }
    }
}
