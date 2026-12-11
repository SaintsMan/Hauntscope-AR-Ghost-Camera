using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Menu
{
    // The advent calendar of Holiday Nights (GDD 5.45): a grid of windows, the streak toward the star ghost, what the open
    // window holds and the button that takes it.
    public sealed class AdventView : MonoBehaviour
    {
        [SerializeField] private Button _backButton;
        [SerializeField] private TMP_Text _streakLabel;
        [SerializeField] private TMP_Text _rewardLabel;
        [SerializeField] private Button _claimButton;
        [SerializeField] private TMP_Text _claimLabel;
        [SerializeField] private AdventCellView[] _cells;
        [SerializeField] private Sprite _ectoplasmIcon;
        [SerializeField] private Sprite _ghostIcon;
        [SerializeField] private Sprite _gearIcon;

        public event Action BackClicked;

        public event Action ClaimClicked;

        public int CellCount => _cells.Length;

        public Sprite EctoplasmIcon => _ectoplasmIcon;

        public Sprite GhostIcon => _ghostIcon;

        public Sprite GearIcon => _gearIcon;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public AdventCellView Cell(int index)
        {
            return _cells[index];
        }

        public void SetFooter(string streak, string reward, string claim, bool canClaim)
        {
            _streakLabel.text = streak;
            _rewardLabel.text = reward;
            _claimLabel.text = claim;
            _claimButton.interactable = canClaim;
        }

        private void Awake()
        {
            _backButton.onClick.AddListener(OnBackClicked);
            _claimButton.onClick.AddListener(OnClaimClicked);
        }

        private void OnDestroy()
        {
            _backButton.onClick.RemoveListener(OnBackClicked);
            _claimButton.onClick.RemoveListener(OnClaimClicked);
        }

        private void OnBackClicked()
        {
            BackClicked?.Invoke();
        }

        private void OnClaimClicked()
        {
            ClaimClicked?.Invoke();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _backButton = transform.Find("BackButton")?.GetComponent<Button>();
            _streakLabel = transform.Find("Streak")?.GetComponent<TMP_Text>();
            _rewardLabel = transform.Find("Reward")?.GetComponent<TMP_Text>();
            _claimButton = transform.Find("ClaimButton")?.GetComponent<Button>();
            _claimLabel = transform.Find("ClaimButton/Label")?.GetComponent<TMP_Text>();
            _cells = GetComponentsInChildren<AdventCellView>(true);
        }
#endif
    }
}
