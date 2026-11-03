namespace Hauntscope.Core.Services
{
    public interface IInstalledApps
    {
        // Whether another app is on this device. The answer is only true to the OS for packages listed in the manifest's
        // <queries>; when the platform cannot tell, it answers true, so nothing is advertised on a guess.
        bool IsInstalled(string packageName);
    }
}
