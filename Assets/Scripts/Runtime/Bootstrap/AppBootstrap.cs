using RubiksCubeTrainer.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.Runtime
{
    public sealed class AppBootstrap : MonoBehaviour
    {
        public CubeVisualConfig VisualConfig;
        public CubeView CubeView;
        public OrbitCameraController OrbitCamera;
        public UIDocument UiDocument;

        private void Awake()
        {
            if (CubeView != null && VisualConfig != null)
            {
                CubeView.Initialize(VisualConfig, CubeState.CreateSolved());
            }

            if (OrbitCamera != null)
            {
                OrbitCamera.Initialize(new InputSystemCameraSource(UiDocument));
            }
        }

        public void RequestMove(MoveToken move)
        {
            if (CubeView != null)
            {
                CubeView.EnqueueMove(move);
            }
        }

        public void ResetView()
        {
            if (OrbitCamera != null)
            {
                OrbitCamera.ResetView();
            }
        }
    }
}
