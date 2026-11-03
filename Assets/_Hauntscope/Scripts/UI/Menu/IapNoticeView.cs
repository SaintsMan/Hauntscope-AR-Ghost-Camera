using DG.Tweening;
using Hauntscope.UI.Common;
using TMPro;
using UnityEngine;

namespace Hauntscope.UI.Menu
{
    // A line over everything in the menu that says why a purchase did not happen; it never takes a tap.
    public sealed class IapNoticeView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TMP_Text _label;
        [SerializeField, Min(0.5f)] private float _holdTime = 4f;
        [SerializeField, Min(0.05f)] private float _fadeTime = 0.3f;

        public void Hide()
        {
            _group.DOKill();
            _group.alpha = 0f;
        }

        public void Show(string text)
        {
            _label.text = text;
            _group.DOKill();
            _group.alpha = 1f;
            _group.DOFade(0f, _fadeTime).SetDelay(_holdTime).Ui(gameObject);
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _group = GetComponent<CanvasGroup>();
            _label = GetComponentInChildren<TMP_Text>(true);
        }
#endif
    }
}
