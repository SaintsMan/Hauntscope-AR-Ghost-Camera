using UnityEngine;

namespace Hauntscope.VirtualRoom
{
    // A festive prop a ghost plays with (GDD 5.45). Disturbed, its swinging parts (tree ornaments, a garland, the rocking
    // chair) sway and its light gutters, then settle again.
    public sealed class VirtualHauntAnchor : MonoBehaviour
    {
        [SerializeField] private Transform[] _swinging = new Transform[0];
        [SerializeField] private Light _light;
        [SerializeField, Min(0f)] private float _swayAngle = 12f;
        [SerializeField, Min(0.1f)] private float _swayFrequency = 6f;
        [SerializeField, Min(0.1f)] private float _decay = 1.6f;
        [SerializeField, Range(0f, 1f)] private float _flicker = 0.55f;
        [SerializeField, Min(0.1f)] private float _flickerFrequency = 17f;
        [SerializeField, Min(0f)] private float _phaseStep = 1.7f;

        private Quaternion[] _rest = new Quaternion[0];
        private float _energy;
        private float _time;
        private float _baseLight;

        private void Awake()
        {
            _rest = new Quaternion[_swinging.Length];
            for (var i = 0; i < _swinging.Length; i++)
                _rest[i] = _swinging[i] != null ? _swinging[i].localRotation : Quaternion.identity;
            if (_light != null)
                _baseLight = _light.intensity;
        }

        private void Update()
        {
            if (_energy <= 0f)
                return;

            _time += Time.deltaTime;
            _energy = Mathf.MoveTowards(_energy, 0f, _decay * Time.deltaTime);
            for (var i = 0; i < _swinging.Length; i++)
            {
                if (_swinging[i] == null)
                    continue;

                // Each part swings a little out of phase, so the ornaments jingle instead of moving as one.
                var angle = Mathf.Sin(_time * _swayFrequency + i * _phaseStep) * _swayAngle * _energy;
                _swinging[i].localRotation = _rest[i] * Quaternion.Euler(angle, 0f, angle * 0.6f);
            }

            if (_light != null)
                _light.intensity = _baseLight * (1f - _flicker * _energy * Mathf.Abs(Mathf.Sin(_time * _flickerFrequency)));
        }

        public void Disturb()
        {
            _energy = 1f;
            _time = 0f;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.82f, 0.4f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
        }
#endif
    }
}
