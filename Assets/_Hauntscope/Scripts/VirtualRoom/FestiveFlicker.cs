using UnityEngine;

namespace Hauntscope.VirtualRoom
{
    // The living light of the festive parlor (GDD 5.45): the fire breathes and the tree bulbs twinkle out of step. Pure view:
    // it drives a light's intensity and an emissive renderer through a property block, nothing else.
    public sealed class FestiveFlicker : MonoBehaviour
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Light _light;
        [SerializeField] private Renderer[] _glows = new Renderer[0];
        [SerializeField] private Color _glowColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float _depth = 0.25f;
        [SerializeField, Min(0.01f)] private float _speed = 1.3f;
        [SerializeField] private float _seed;

        private MaterialPropertyBlock _block;
        private float _baseIntensity;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (_light != null)
                _baseIntensity = _light.intensity;
        }

        private void Update()
        {
            var time = Time.time * _speed + _seed;
            // Two incommensurate noises: slow breathing plus a quick crackle, never a visible loop.
            var noise = Mathf.PerlinNoise(time, _seed) * 0.7f + Mathf.PerlinNoise(time * 3.7f, _seed + 9f) * 0.3f;
            var level = 1f - _depth + _depth * 2f * noise;
            if (_light != null)
                _light.intensity = _baseIntensity * level;

            if (_glows.Length == 0)
                return;

            _block.SetColor(EmissionColor, _glowColor * level);
            for (var i = 0; i < _glows.Length; i++)
            {
                if (_glows[i] != null)
                    _glows[i].SetPropertyBlock(_block);
            }
        }
    }
}
