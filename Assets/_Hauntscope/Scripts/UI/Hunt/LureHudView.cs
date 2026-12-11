using System;
using DG.Tweening;
using Hauntscope.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Hunt
{
    // The lure button of an AR hunt in Holiday Nights (GDD 5.45): how many lures are in the kit, and a small tray of the
    // kinds owned that sets the chosen one on the floor ahead.
    public sealed class LureHudView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _count;
        [SerializeField] private GameObject _tray;
        [SerializeField] private Button[] _options;
        [SerializeField] private Image[] _optionIcons;
        [SerializeField] private TMP_Text[] _optionCounts;

        private Action[] _optionHandlers;

        public event Action Clicked;

        public event Action<int> OptionClicked;

        public int OptionCount => _options.Length;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void SetCount(int count, bool interactable)
        {
            _count.text = count.ToString();
            _button.interactable = interactable;
        }

        public void SetTrayOpen(bool open)
        {
            _tray.SetActive(open);
        }

        public bool IsTrayOpen => _tray.activeSelf;

        public void SetOption(int index, Sprite icon, string count, bool shown)
        {
            _options[index].gameObject.SetActive(shown);
            _optionIcons[index].sprite = icon;
            _optionCounts[index].text = count;
        }

        public void PlayPlaced()
        {
            _button.transform.DOKill(true);
            _button.transform.DOPunchScale(Vector3.one * 0.2f, 0.4f, 6).Ui(gameObject);
        }

        private void Awake()
        {
            _button.onClick.AddListener(OnClicked);
            _optionHandlers = new Action[_options.Length];
            for (var i = 0; i < _options.Length; i++)
            {
                var index = i;
                _optionHandlers[i] = () => OptionClicked?.Invoke(index);
                _options[i].onClick.AddListener(_optionHandlers[i].Invoke);
            }
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(OnClicked);
            if (_optionHandlers == null)
                return;

            for (var i = 0; i < _options.Length; i++)
                _options[i].onClick.RemoveAllListeners();
        }

        private void OnClicked()
        {
            Clicked?.Invoke();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _button = transform.Find("Button")?.GetComponent<Button>();
            _count = transform.Find("Button/Count")?.GetComponent<TMP_Text>();
            _tray = transform.Find("Tray")?.gameObject;
        }
#endif
    }
}
