using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hauntscope.Infrastructure.Rendering
{
    // Post-processing on the hunt camera only while the room that carries it is active (GDD 5.45): the festive parlor's
    // bloom and grade cost a full-screen pass, the studio and AR stay without one.
    public sealed class CameraPostSwitch : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        private bool _wasOn;

        private void OnEnable()
        {
            var data = Data();
            if (data == null)
                return;

            _wasOn = data.renderPostProcessing;
            data.renderPostProcessing = true;
        }

        private void OnDisable()
        {
            var data = Data();
            if (data != null)
                data.renderPostProcessing = _wasOn;
        }

        private UniversalAdditionalCameraData Data()
        {
            return _camera != null ? _camera.GetUniversalAdditionalCameraData() : null;
        }
    }
}
