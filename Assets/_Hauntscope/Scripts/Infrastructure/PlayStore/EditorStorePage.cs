using Hauntscope.Core.Services;
using UnityEngine;

namespace Hauntscope.Infrastructure.PlayStore
{
    // Leaves a trace of the link instead of opening a browser from under the Editor.
    public sealed class EditorStorePage : IStorePage
    {
        public void Open(string marketUrl, string webUrl)
        {
            Debug.Log($"Hauntscope: store page {marketUrl}");
        }
    }
}
