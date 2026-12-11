using UnityEngine;

namespace Hauntscope.Gameplay.Ghosts.Abilities
{
    [CreateAssetMenu(fileName = "HearthAbility", menuName = "Hauntscope/Abilities/Hearth")]
    public sealed class HearthAbilityConfig : GhostAbilityConfig
    {
        [SerializeField, Min(0.1f)] private float _reach = 1.2f;
        [SerializeField, Min(0.1f)] private float _intervalMin = 2.5f;
        [SerializeField, Min(0.1f)] private float _intervalMax = 4.5f;
        [SerializeField] private bool _knocks = true;

        public override IGhostAbility CreateAbility()
        {
            return new HearthAbility(_reach, _intervalMin, _intervalMax, _knocks);
        }
    }
}
