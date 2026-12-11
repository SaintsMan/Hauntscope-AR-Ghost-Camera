using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Menu
{
    // The Holiday Nights screen (GDD 5.45): days left, winter catches toward the host of the parlor, the way into the
    // parlor, the advent calendar, and one shelf for the bundle, lures, camera filters and HUD skins.
    public sealed class HolidayView : MonoBehaviour
    {
        [SerializeField] private Button _backButton;
        [SerializeField] private TMP_Text _daysLabel;
        [SerializeField] private TMP_Text _progressLabel;
        [SerializeField] private TMP_Text _hostLabel;
        [SerializeField] private Image _progressFill;
        [SerializeField] private Button _enterButton;
        [SerializeField] private Button _adventButton;
        [SerializeField] private GameObject _adventBadge;
        [SerializeField] private SkinRowView[] _rows;
        [SerializeField] private Sprite _adIcon;

        private Action[] _rowHandlers;

        public event Action BackClicked;

        public event Action EnterClicked;

        public event Action AdventClicked;

        public event Action<int> RowClicked;

        public int RowCount => _rows.Length;

        public Sprite AdIcon => _adIcon;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public SkinRowView Row(int index)
        {
            return _rows[index];
        }

        public void SetHeader(string days, string progress, float progress01, string host, bool adventBadge)
        {
            _daysLabel.text = days;
            _progressLabel.text = progress;
            _hostLabel.text = host;
            if (_progressFill != null)
                _progressFill.fillAmount = Mathf.Clamp01(progress01);
            if (_adventBadge != null)
                _adventBadge.SetActive(adventBadge);
        }

        private void Awake()
        {
            _backButton.onClick.AddListener(OnBackClicked);
            _enterButton.onClick.AddListener(OnEnterClicked);
            _adventButton.onClick.AddListener(OnAdventClicked);
            _rowHandlers = new Action[_rows.Length];
            for (var i = 0; i < _rows.Length; i++)
            {
                var index = i;
                _rowHandlers[i] = () => RowClicked?.Invoke(index);
                _rows[i].Clicked += _rowHandlers[i];
            }
        }

        private void OnDestroy()
        {
            _backButton.onClick.RemoveListener(OnBackClicked);
            _enterButton.onClick.RemoveListener(OnEnterClicked);
            _adventButton.onClick.RemoveListener(OnAdventClicked);
            if (_rowHandlers == null)
                return;

            for (var i = 0; i < _rows.Length; i++)
                _rows[i].Clicked -= _rowHandlers[i];
        }

        private void OnBackClicked()
        {
            BackClicked?.Invoke();
        }

        private void OnEnterClicked()
        {
            EnterClicked?.Invoke();
        }

        private void OnAdventClicked()
        {
            AdventClicked?.Invoke();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _backButton = transform.Find("BackButton")?.GetComponent<Button>();
            _daysLabel = transform.Find("Days")?.GetComponent<TMP_Text>();
            _progressLabel = transform.Find("Goal/Label")?.GetComponent<TMP_Text>();
            _hostLabel = transform.Find("Goal/Host")?.GetComponent<TMP_Text>();
            _progressFill = transform.Find("Goal/Bar/Fill")?.GetComponent<Image>();
            _enterButton = transform.Find("EnterButton")?.GetComponent<Button>();
            _adventButton = transform.Find("AdventButton")?.GetComponent<Button>();
            _adventBadge = transform.Find("AdventButton/Badge")?.gameObject;
            _rows = GetComponentsInChildren<SkinRowView>(true);
        }
#endif
    }
}
