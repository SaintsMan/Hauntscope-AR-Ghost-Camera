using Hauntscope.Gameplay.Engagement;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.Gameplay.Store;

namespace Hauntscope.Gameplay.Iap
{
    // What a paid product may hand out. Products talk to this, not to the wallet, inventory and history one by one.
    public sealed class IapGrant
    {
        private readonly RewardGranter _granter;
        private readonly PlayerInventory _inventory;
        private readonly InventoryRepository _inventoryRepository;
        private readonly PurchaseHistory _history;
        private readonly HolidayCollection _holiday;

        public IapGrant(RewardGranter granter, PlayerInventory inventory, InventoryRepository inventoryRepository, PurchaseHistory history)
            : this(granter, inventory, inventoryRepository, history, null)
        {
        }

        public IapGrant(RewardGranter granter, PlayerInventory inventory, InventoryRepository inventoryRepository, PurchaseHistory history,
            HolidayCollection holiday)
        {
            _holiday = holiday;
            _granter = granter;
            _inventory = inventory;
            _inventoryRepository = inventoryRepository;
            _history = history;
        }

        public void AddEctoplasm(int amount)
        {
            if (amount > 0)
                _granter.Grant(new RewardBundle(amount));
        }

        // Gear past its stack limit turns into ectoplasm, like any other reward.
        public void Add(RewardBundle bundle)
        {
            if (bundle.Ectoplasm > 0 || bundle.Items.Count > 0)
                _granter.Grant(bundle);
        }

        // A bought laser goes straight into the agent's hands, as one bought for ectoplasm does.
        public void UnlockLaser(LaserData laser)
        {
            if (laser == null || _inventory.OwnsLaser(laser.Id))
                return;

            _inventory.AddLaser(laser.Id);
            _inventory.EquipLaser(laser.Id);
            _inventoryRepository.Save(_inventory);
        }

        // The «Holiday bundle»: HUD skins, lures and ectoplasm of Holiday Nights (GDD 5.45).
        public void UnlockHolidayBundle()
        {
            _holiday?.GrantBundle();
        }

        public void UnlockPremium()
        {
            _history.SetPremium();
        }
    }
}
