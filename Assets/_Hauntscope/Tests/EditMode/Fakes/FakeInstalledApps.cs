using System.Collections.Generic;
using Hauntscope.Core.Services;

namespace Hauntscope.Tests.EditMode.Fakes
{
    public sealed class FakeInstalledApps : IInstalledApps
    {
        public HashSet<string> Packages { get; } = new HashSet<string>();

        public bool Throws { get; set; }

        public bool IsInstalled(string packageName)
        {
            if (Throws)
                throw new System.InvalidOperationException("no package manager");

            return Packages.Contains(packageName);
        }
    }
}
