using UnityEngine;

namespace Hauntscope.Gameplay.Holiday
{
    // A festive lure standing on the floor (GDD 5.45). Disturbed, it sways and its light flickers; opened (a gift), the
    // lid flies off and the sparkles burst. Pure view: LureField decides when.
    public sealed class LureView : MonoBehaviour, ILureView
    {
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _lid;
        [SerializeField] private Light _glow;
        [SerializeField] private ParticleSystem _sparkles;
        [SerializeField, Min(0f)] private float _swayAngle = 9f;
        [SerializeField, Min(0.1f)] private float _swayFrequency = 7f;
        [SerializeField, Min(0.1f)] private float _swayDecay = 2.4f;
        [SerializeField, Min(0.1f)] private float _lidSpeed = 2.2f;
        [SerializeField, Min(0f)] private float _flicker = 0.6f;

        private float _sway;
        private float _swayTime;
        private float _baseGlow;
        private bool _isOpen;
        private Vector3 _lidVelocity;

        private void Awake()
        {
            if (_glow != null)
                _baseGlow = _glow.intensity;
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (_sway > 0.001f && _body != null)
            {
                _swayTime += deltaTime;
                _sway = Mathf.MoveTowards(_sway, 0f, _swayDecay * deltaTime);
                var angle = Mathf.Sin(_swayTime * _swayFrequency) * _swayAngle * _sway;
                _body.localRotation = Quaternion.Euler(angle, 0f, angle * 0.5f);
                if (_glow != null)
                    _glow.intensity = _baseGlow * (1f - _flicker * _sway * Mathf.Abs(Mathf.Sin(_swayTime * _swayFrequency * 2.3f)));
            }

            if (_isOpen && _lid != null && _lid.gameObject.activeSelf)
            {
                _lidVelocity += Physics.gravity * (deltaTime * 0.35f);
                _lid.position += _lidVelocity * deltaTime;
                _lid.Rotate(220f * deltaTime, 90f * deltaTime, 0f, Space.Self);
                if (_lid.localPosition.y < 0f)
                    _lid.gameObject.SetActive(false);
            }
        }

        public void Disturb()
        {
            _sway = 1f;
            _swayTime = 0f;
        }

        public void Open()
        {
            if (_isOpen)
                return;

            _isOpen = true;
            _lidVelocity = (Vector3.up + transform.right * 0.4f) * _lidSpeed;
            if (_sparkles != null)
                _sparkles.Play();
            Disturb();
        }

        public void Remove()
        {
            if (this != null)
                Destroy(gameObject);
        }

#if UNITY_EDITOR
        private void Reset()
        {
            _body = transform.Find("Body");
            _lid = transform.Find("Body/Lid");
            _glow = GetComponentInChildren<Light>();
            _sparkles = GetComponentInChildren<ParticleSystem>();
        }
#endif
    }
}
