using TMPro;
using UnityEngine;

namespace Hauntscope.UI.Hunt
{
    // The festive postcard frame of Holiday Nights (GDD 5.45): a garland border, the ghost name and the date, laid over
    // the shot for exactly the frame that becomes the postcard. Like the photo frame, it replaces the HUD for that frame.
    public sealed class PostcardFrameView : MonoBehaviour
    {
        [SerializeField] private Canvas _hud;
        [SerializeField] private GameObject _frame;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _ghost;
        [SerializeField] private TMP_Text _date;

        public void Show(string title, string ghost, string date)
        {
            _title.text = title;
            _ghost.text = ghost;
            _date.text = date;
            _hud.enabled = false;
            _frame.SetActive(true);
        }

        public void Hide()
        {
            _frame.SetActive(false);
            _hud.enabled = true;
        }

#if UNITY_EDITOR
        private void Reset()
        {
            var frame = transform.Find("Postcard");
            if (frame == null)
                return;

            _frame = frame.gameObject;
            _title = frame.Find("Title")?.GetComponent<TMP_Text>();
            _ghost = frame.Find("Ghost")?.GetComponent<TMP_Text>();
            _date = frame.Find("Date")?.GetComponent<TMP_Text>();
        }
#endif
    }
}
