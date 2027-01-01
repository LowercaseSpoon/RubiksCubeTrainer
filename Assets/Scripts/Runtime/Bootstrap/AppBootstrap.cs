using System;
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

        public SaveRepository SaveRepo { get; private set; }
        public PlaygroundSession Playground { get; private set; }

        public event Action OnStateChanged;

        private bool _initialized;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded(string customSaveDir = null)
        {
            if (_initialized)
            {
                return;
            }
            _initialized = true;

            string saveDir = string.IsNullOrEmpty(customSaveDir) ? Application.persistentDataPath : customSaveDir;
            SaveRepo = new SaveRepository(new LocalFileStore(saveDir), new UnityJsonSerializer());
            SaveRepo.Load();

            Playground = new PlaygroundSession();
            Playground.OnSolveCompleted += record =>
            {
                SaveRepo.AddRecord(record);
                OnStateChanged?.Invoke();
            };

            if (CubeView != null && VisualConfig != null)
            {
                CubeView.Initialize(VisualConfig, CubeState.CreateSolved());
                CubeView.OnMoveCommitted += _ =>
                {
                    Playground.NotifyUserMove(CubeView.State);
                    OnStateChanged?.Invoke();
                };
            }

            if (OrbitCamera != null)
            {
                OrbitCamera.Initialize(new InputSystemCameraSource(UiDocument));
            }
        }

        private void Update()
        {
            if (Playground != null && Playground.Status == PlaygroundState.Running)
            {
                Playground.Tick(Time.unscaledDeltaTime);
            }
        }

        public void RequestMove(MoveToken move)
        {
            if (CubeView != null)
            {
                CubeView.EnqueueMove(move);
            }
        }

        public void PlaygroundNewScramble(System.Random rng = null)
        {
            if (Playground == null || CubeView == null)
            {
                return;
            }
            CubeState scrambled = Playground.StartNewScramble(ScrambleGenerator.DefaultLength, rng);
            CubeView.ApplyImmediate(scrambled);
            OnStateChanged?.Invoke();
        }

        public void PlaygroundReset()
        {
            if (Playground == null || CubeView == null)
            {
                return;
            }
            CubeState solved = Playground.ResetToSolved();
            CubeView.ApplyImmediate(solved);
            OnStateChanged?.Invoke();
        }

        public void DismissRecoveryBanner()
        {
            SaveRepo?.DismissRecoveryBanner();
            OnStateChanged?.Invoke();
        }

        public void ResetView()
        {
            OrbitCamera?.ResetView();
        }
    }
}
