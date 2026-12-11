using UnityEngine;
using UnityEngine.UI;

namespace Hauntscope.UI.Hunt
{
    // The winter looks of the viewfinder (GDD 5.45): a camera filter laid over the shot (frost creeping from the corners,
    // snow falling through the frame, a festive garland frame) and a HUD skin frame («Frosty», «Garland»). Overlays only:
    // they never take a tap.
    public sealed class HolidayHudView : MonoBehaviour
    {
        [SerializeField] private Image[] _frostCorners;
        [SerializeField] private RawImage _snow;
        [SerializeField] private GameObject _festiveFrame;
        [SerializeField] private Image[] _skinFrame;
        [SerializeField] private Vector2 _snowSpeed = new Vector2(0.02f, -0.09f);
        [SerializeField, Min(0.1f)] private float _snowTiles = 2.2f;

        private bool _isSnowing;
        private Rect _snowUv = new Rect(0f, 0f, 1f, 1f);

        public void SetFilter(Sprite frost, Texture snow, bool festiveFrame)
        {
            foreach (var corner in _frostCorners)
            {
                corner.gameObject.SetActive(frost != null);
                if (frost != null)
                    corner.sprite = frost;
            }

            _isSnowing = snow != null;
            _snow.gameObject.SetActive(_isSnowing);
            if (_isSnowing)
            {
                _snow.texture = snow;
                var rect = ((RectTransform)_snow.transform).rect;
                var aspect = rect.height > 0f ? rect.width / rect.height : 0.5f;
                _snowUv = new Rect(0f, 0f, _snowTiles * aspect, _snowTiles);
                _snow.uvRect = _snowUv;
            }

            _festiveFrame.SetActive(festiveFrame);
        }

        public void SetSkin(Sprite frame, Color tint, bool shown)
        {
            foreach (var image in _skinFrame)
            {
                image.gameObject.SetActive(shown && frame != null);
                if (!shown || frame == null)
                    continue;

                image.sprite = frame;
                image.color = tint;
            }
        }

        private void Update()
        {
            if (!_isSnowing)
                return;

            _snowUv.position += _snowSpeed * Time.deltaTime;
            _snow.uvRect = _snowUv;
        }
    }
}
