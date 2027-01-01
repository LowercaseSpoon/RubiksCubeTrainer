using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Orbit, pan, and clamped zoom camera around the 3x3 cube.
    /// Canonical default framing looks at F (-Z), U (+Y), and R (+X).
    /// Pure ApplyInput() method is directly testable in EditMode.
    /// </summary>
    public sealed class OrbitCameraController : MonoBehaviour
    {
        public float DefaultYaw = -34f;
        public float DefaultPitch = 26f;
        public float DefaultDistance = 11.2f;
        public Vector3 DefaultPanOffset = new Vector3(0f, -0.1f, 0f);

        public float MinPitch = -80f;
        public float MaxPitch = 80f;
        public float MinDistance = 4.6f;
        public float MaxDistance = 18.0f;
        public float MaxPanRadius = 1.6f;
        public float OrbitSensitivity = 0.25f;
        public float PanSensitivity = 0.006f;
        public float ZoomSensitivity = 0.9f;

        private float _yaw;
        private float _pitch;
        private float _distance;
        private Vector3 _panOffset;
        private ICameraInputSource _inputSource;

        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public float Distance => _distance;
        public Vector3 PanOffset => _panOffset;

        public void Initialize(ICameraInputSource inputSource)
        {
            _inputSource = inputSource;
            ResetView();
        }

        private void Awake()
        {
            ResetView();
        }

        private void LateUpdate()
        {
            if (_inputSource != null)
            {
                CameraInputSample sample = _inputSource.ReadInput();
                ApplyInput(sample);
            }
        }

        public void ApplyInput(CameraInputSample sample)
        {
            if (sample.IsBlockedByUi)
            {
                return;
            }

            _yaw += sample.OrbitDelta.x * OrbitSensitivity;
            _pitch = Mathf.Clamp(_pitch - sample.OrbitDelta.y * OrbitSensitivity, MinPitch, MaxPitch);

            if (sample.PanDelta.sqrMagnitude > 0f)
            {
                Vector3 right = transform.right;
                Vector3 up = transform.up;
                _panOffset -= (right * sample.PanDelta.x + up * sample.PanDelta.y) * PanSensitivity;
                if (_panOffset.magnitude > MaxPanRadius)
                {
                    _panOffset = _panOffset.normalized * MaxPanRadius;
                }
            }

            if (Mathf.Abs(sample.ZoomDelta) > 0f)
            {
                _distance = Mathf.Clamp(_distance - sample.ZoomDelta * ZoomSensitivity, MinDistance, MaxDistance);
            }

            ApplyTransform();
        }

        public void ZoomBy(float zoomInDelta)
        {
            _distance = Mathf.Clamp(_distance - zoomInDelta, MinDistance, MaxDistance);
            ApplyTransform();
        }

        public void ResetView()
        {
            _yaw = DefaultYaw;
            _pitch = DefaultPitch;
            _distance = DefaultDistance;
            _panOffset = DefaultPanOffset;
            ApplyTransform();
        }

        public void ResetViewForAspect(bool isLandscape)
        {
            _yaw = DefaultYaw;
            _pitch = DefaultPitch;
            _distance = isLandscape ? 11.2f : 12.6f;
            _panOffset = isLandscape ? Vector3.zero : new Vector3(0f, -0.2f, 0f);
            ApplyTransform();
        }

        private void ApplyTransform()
        {
            // Orbit around origin starting from canonical front (-Z) direction.
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -_distance);
            transform.position = _panOffset + offset;
            transform.rotation = rot;
        }
    }
}
