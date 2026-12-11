using UnityEngine;

namespace Hauntscope.Gameplay.Iap
{
    // «Holiday bundle» of Holiday Nights (GDD 5.45): both HUD skins, ectoplasm and lures, bought once. What it holds is in
    // HolidayConfig, so the event screen can list it next to the price.
    [CreateAssetMenu(fileName = "Iap", menuName = "Hauntscope/IAP/Holiday Bundle")]
    public sealed class HolidayBundleData : IapProductData
    {
        public override bool IsConsumable => false;

        public override void Grant(IapGrant grant)
        {
            grant.UnlockHolidayBundle();
        }
    }
}
