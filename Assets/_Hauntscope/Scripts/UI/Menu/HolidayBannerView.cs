using System;
using DG.Tweening;
using Hauntscope.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Menu
{
    // The Holiday Nights card on the main menu (GDD 5.45): the tree emblem, the event name with the days it has left,
    // the winter catches toward the host, and a gift badge while an advent window waits.
    public sealed class HolidayBannerView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _days;
        [SerializeField] private TMP_Text _progress;
        [SerializeField] private RectTransform _emblem;
        [SerializeField] private GameObject _badge;
        [SerializeField, Min(1f)] private float _pulseScale = 1.08f;
        [SerializeField, Min(0.1f)] private float _pulsePeriod = 1.6f;

        public event Action Clicked;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        public void SetContent(string title, string days, string progress, bool badge)
        {
            _title.text = title;
            _days.text = days;
            _progress.text = progress;
            if (_badge != null)
                _badge.SetActive(badge);
        }

        private void OnEnable()
        {
            _emblem.DOKill();
            _emblem.localScale = Vector3.one;
            _emblem.DOScale(_pulseScale, _pulsePeriod * 0.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).Ui(gameObject);
        }

        private void Awake()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        private void OnClicked()
        {
            Clicked?.Invoke();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _button = GetComponent<Button>();
            _title = transform.Find("Text/Title")?.GetComponent<TMP_Text>();
            _days = transform.Find("Text/Days")?.GetComponent<TMP_Text>();
            _progress = transform.Find("Progress")?.GetComponent<TMP_Text>();
            _emblem = transform.Find("Emblem") as RectTransform;
            _badge = transform.Find("Badge")?.gameObject;
        }
#endif
    }
}
