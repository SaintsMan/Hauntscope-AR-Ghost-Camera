using Hauntscope.Core.Services;

namespace Hauntscope.Infrastructure.PlayStore
{
    // The Editor has no other apps, so a card that is switched on can be seen there.
    public sealed class NullInstalledApps : IInstalledApps
    {
        public bool IsInstalled(string packageName)
        {
            return false;
        }
    }
}
