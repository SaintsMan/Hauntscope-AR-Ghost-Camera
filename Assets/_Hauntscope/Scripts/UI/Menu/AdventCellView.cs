using DG.Tweening;
using Hauntscope.Gameplay.Holiday;
using Hauntscope.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Menu
{
    // One window of the advent calendar (GDD 5.45): its day, what it holds, and whether it is open, waiting, missed or
    // still shut.
    public sealed class AdventCellView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Graphic _frame;
        [SerializeField] private Graphic _glow;
        [SerializeField] private TMP_Text _day;
        [SerializeField] private Image _icon;
        [SerializeField] private RectTransform _check;
        [SerializeField] private Color _claimableColor = new Color(1f, 0.82f, 0.4f, 1f);
        [SerializeField] private Color _claimedColor = new Color(0.24f, 1f, 0.43f, 1f);
        [SerializeField] private Color _lockedColor = new Color(0.49f, 0.55f, 0.6f, 1f);
        [SerializeField] private Color _missedColor = new Color(0.32f, 0.36f, 0.41f, 1f);
        [SerializeField, Range(0f, 1f)] private float _claimedAlpha = 0.55f;
        [SerializeField, Range(0f, 1f)] private float _missedAlpha = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _lockedIconAlpha = 0.35f;

        public void SetContent(string day, Sprite icon, Color iconColor, AdventDayState state)
        {
            _day.text = day;
            _icon.sprite = icon;
            _icon.gameObject.SetActive(icon != null);
            var color = state == AdventDayState.Claimable ? _claimableColor : state == AdventDayState.Claimed ? _claimedColor
                : state == AdventDayState.Missed ? _missedColor : _lockedColor;
            _frame.color = color;
            _day.color = color;
            var tint = iconColor;
            if (state == AdventDayState.Locked)
                tint.a *= _lockedIconAlpha;
            _icon.color = tint;
            _glow.gameObject.SetActive(state == AdventDayState.Claimable);
            _group.alpha = state == AdventDayState.Claimed ? _claimedAlpha : state == AdventDayState.Missed ? _missedAlpha : 1f;
            _check.gameObject.SetActive(state == AdventDayState.Claimed);
        }

        public void PlayClaimed()
        {
            _check.DOKill();
            _check.localScale = Vector3.one * 2f;
            _check.DOScale(1f, 0.35f).SetEase(Ease.OutBack).Ui(gameObject);
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * 0.18f, 0.45f, 6).Ui(gameObject);
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _group = GetComponent<CanvasGroup>();
            _frame = transform.Find("Frame")?.GetComponent<Graphic>();
            _glow = transform.Find("Glow")?.GetComponent<Graphic>();
            _day = transform.Find("Day")?.GetComponent<TMP_Text>();
            _icon = transform.Find("Icon")?.GetComponent<Image>();
            _check = transform.Find("Check") as RectTransform;
        }
#endif
    }
}
