namespace Hauntscope.Core.Services
{
    public interface IStorePage
    {
        // Opens a store page in the store app; a device without it gets the web page instead.
        void Open(string marketUrl, string webUrl);
    }
}
