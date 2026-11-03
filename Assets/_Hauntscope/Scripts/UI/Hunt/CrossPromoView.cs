using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Hunt
{
    // The studio's own card on the catch screen: an icon, one line, a button and a cross. It only ever appears with the
    // result, stays put, and can simply be ignored.
    public sealed class CrossPromoView : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _lineLabel;
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;

        public event Action OpenClicked;

        public event Action CloseClicked;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void SetOffer(Sprite icon, string line)
        {
            _icon.sprite = icon;
            _lineLabel.text = line;
        }

        private void Awake()
        {
            _openButton.onClick.AddListener(OnOpenClicked);
            _closeButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnDestroy()
        {
            _openButton.onClick.RemoveListener(OnOpenClicked);
            _closeButton.onClick.RemoveListener(OnCloseClicked);
        }

        private void OnOpenClicked()
        {
            OpenClicked?.Invoke();
        }

        private void OnCloseClicked()
        {
            CloseClicked?.Invoke();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _icon = Find<Image>("Icon");
            _lineLabel = Find<TMP_Text>("Line");
            _openButton = Find<Button>("OpenButton");
            _closeButton = Find<Button>("CloseButton");
        }

        private T Find<T>(string path) where T : Component
        {
            var child = transform.Find(path);
            return child != null ? child.GetComponent<T>() : null;
        }
#endif
    }
}
