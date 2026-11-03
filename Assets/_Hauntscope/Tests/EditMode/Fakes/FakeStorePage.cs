using System.Collections.Generic;
using Hauntscope.Core.Services;

namespace Hauntscope.Tests.EditMode.Fakes
{
    public sealed class FakeStorePage : IStorePage
    {
        public List<string> Opened { get; } = new List<string>();

        public void Open(string marketUrl, string webUrl)
        {
            Opened.Add(marketUrl);
        }
    }
}
