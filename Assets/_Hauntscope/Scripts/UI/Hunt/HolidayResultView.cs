using System;
using DG.Tweening;
using Hauntscope.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Hunt
{
    // The festive strip of the result card (GDD 5.45): what the winter catch brought (progress toward the host, the bonus,
    // the gift), «×2 gift» for a rewarded ad, and «Postcard» to share the moment of the catch.
    public sealed class HolidayResultView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _line;
        [SerializeField] private Button _doubleButton;
        [SerializeField] private TMP_Text _doubleLabel;
        [SerializeField] private Button _postcardButton;

        public event Action DoubleClicked;

        public event Action PostcardClicked;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void SetLine(string text)
        {
            _line.text = text;
            _line.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void SetDouble(bool visible, bool interactable, string label)
        {
            _doubleButton.gameObject.SetActive(visible);
            _doubleButton.interactable = interactable;
            _doubleLabel.text = label;
        }

        public void SetPostcard(bool visible)
        {
            _postcardButton.gameObject.SetActive(visible);
        }

        public void PlayDoubled()
        {
            _line.transform.DOKill(true);
            _line.transform.DOPunchScale(Vector3.one * 0.12f, 0.45f, 6).Ui(gameObject);
        }

        private void Awake()
        {
            _doubleButton.onClick.AddListener(OnDoubleClicked);
            _postcardButton.onClick.AddListener(OnPostcardClicked);
        }

        private void OnDestroy()
        {
            _doubleButton.onClick.RemoveListener(OnDoubleClicked);
            _postcardButton.onClick.RemoveListener(OnPostcardClicked);
        }

        private void OnDoubleClicked()
        {
            DoubleClicked?.Invoke();
        }

        private void OnPostcardClicked()
        {
            PostcardClicked?.Invoke();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _line = transform.Find("Line")?.GetComponent<TMP_Text>();
            _doubleButton = transform.Find("DoubleButton")?.GetComponent<Button>();
            _doubleLabel = transform.Find("DoubleButton/Label")?.GetComponent<TMP_Text>();
            _postcardButton = transform.Find("PostcardButton")?.GetComponent<Button>();
        }
#endif
    }
}
