using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    public struct CameraInputSample
    {
        public Vector2 OrbitDelta;
        public Vector2 PanDelta;
        public float ZoomDelta;
        public bool IsBlockedByUi;
    }

    public interface ICameraInputSource
    {
        CameraInputSample ReadInput();
    }
}
