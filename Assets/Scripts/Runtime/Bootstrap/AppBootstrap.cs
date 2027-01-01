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
        public LearnSession Learn { get; private set; }
        public AlgorithmCatalog Catalog { get; private set; }
        public string CatalogLoadError { get; private set; } = string.Empty;
        public TurnArrowView TurnArrow { get; private set; }

        public bool IsLearnModeActive { get; private set; }
        public bool IsTimerPaused { get; set; }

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

            var serializer = new UnityJsonSerializer();
            string saveDir = string.IsNullOrEmpty(customSaveDir) ? Application.persistentDataPath : customSaveDir;
            SaveRepo = new SaveRepository(new LocalFileStore(saveDir), serializer);
            SaveRepo.Load();

            Catalog = CatalogLoader.LoadAllFromResources(serializer, out string loadErr);
            CatalogLoadError = loadErr;

            Playground = new PlaygroundSession();
            Playground.OnSolveCompleted += record =>
            {
                CubeView?.ClearPendingQueue();
                SaveRepo.AddRecord(record);
                OnStateChanged?.Invoke();
            };

            Learn = new LearnSession();
            Learn.OnAttemptCompleted += record =>
            {
                CubeView?.ClearPendingQueue();
                SaveRepo.AddRecord(record);
                TurnArrow?.Hide();
                UpdateLearnVisuals();
                OnStateChanged?.Invoke();
            };

            if (CubeView != null && VisualConfig != null)
            {
                CubeView.Initialize(VisualConfig, CubeState.CreateSolved());
                CubeView.OnMoveCommitted += move =>
                {
                    if (IsLearnModeActive)
                    {
                        Learn.NotifyUserMove(move, CubeView.State);
                        UpdateLearnVisuals();
                    }
                    else
                    {
                        Playground.NotifyUserMove(CubeView.State);
                    }
                    OnStateChanged?.Invoke();
                };

                var arrowGo = new GameObject("TurnArrow");
                arrowGo.transform.SetParent(CubeView.transform, false);
                TurnArrow = arrowGo.AddComponent<TurnArrowView>();
                TurnArrow.Initialize(VisualConfig.ArrowMaterial);
            }

            if (OrbitCamera != null)
            {
                OrbitCamera.Initialize(new InputSystemCameraSource(UiDocument));
            }
        }

        private void Update()
        {
            if (IsTimerPaused)
            {
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (IsLearnModeActive)
            {
                Learn?.Tick(dt);
            }
            else if (Playground != null && Playground.Status == PlaygroundState.Running)
            {
                Playground.Tick(dt);
            }
        }

        public void HideLearnVisuals()
        {
            CubeView?.CancelAnimationAndClearQueue();
            TurnArrow?.Hide();
            CubeView?.ClearHighlightMask();
        }

        public void SetLearnModeActive(bool learnActive)
        {
            // Always cancel queued moves on any screen/mode transition so moves never leak.
            CubeView?.CancelAnimationAndClearQueue();
            TurnArrow?.Hide();

            if (IsLearnModeActive == learnActive)
            {
                return;
            }
            IsLearnModeActive = learnActive;
            if (!learnActive)
            {
                CubeView?.ClearHighlightMask();
                CubeView?.ApplyImmediate(CubeState.CreateSolved());
                Playground?.ResetToSolved();
            }
            else
            {
                UpdateLearnVisuals();
            }
            OnStateChanged?.Invoke();
        }

        public void RequestMove(MoveToken move)
        {
            CubeView?.EnqueueMove(move);
        }

        public void PlaygroundNewScramble(System.Random rng = null)
        {
            if (Playground == null || CubeView == null) return;
            IsLearnModeActive = false;
            TurnArrow?.Hide();
            CubeView.ClearHighlightMask();
            CubeState scrambled = Playground.StartNewScramble(ScrambleGenerator.DefaultLength, rng);
            CubeView.ApplyImmediate(scrambled);
            OnStateChanged?.Invoke();
        }

        public void PlaygroundReset()
        {
            if (Playground == null || CubeView == null) return;
            TurnArrow?.Hide();
            CubeView.ClearHighlightMask();
            CubeState solved = Playground.ResetToSolved();
            CubeView.ApplyImmediate(solved);
            OnStateChanged?.Invoke();
        }

        public void LearnLoadCase(AlgorithmEntryDto entry)
        {
            if (Learn == null || CubeView == null || entry == null) return;
            IsLearnModeActive = true;
            bool defaultHighlight = SaveRepo?.Data?.preferences?.highlightEnabled ?? true;
            CubeState setup = Learn.LoadCase(entry, defaultHighlight);
            CubeView.ApplyImmediate(setup);
            UpdateLearnVisuals();
            OnStateChanged?.Invoke();
        }

        public void LearnResetCase()
        {
            if (Learn == null || CubeView == null) return;
            CubeState setup = Learn.ResetCase();
            CubeView.ApplyImmediate(setup);
            TurnArrow?.Hide();
            UpdateLearnVisuals();
            OnStateChanged?.Invoke();
        }

        public void LearnSetHighlightEnabled(bool enabled)
        {
            if (Learn == null) return;
            Learn.HighlightEnabled = enabled;
            UpdateLearnVisuals();
            OnStateChanged?.Invoke();
        }

        public void LearnRevealNextStep()
        {
            if (Learn == null) return;
            Learn.RevealNextStep();
            UpdateLearnVisuals();
            OnStateChanged?.Invoke();
        }

        public void LearnUndoLast()
        {
            if (Learn == null || CubeView == null) return;
            CubeView.CancelAnimationAndClearQueue();
            if (Learn.TryUndoLast(out MoveToken inverse))
            {
                CubeState updated = CubeView.State.Clone();
                updated.Apply(inverse);
                CubeView.ApplyImmediate(updated);
                UpdateLearnVisuals();
                OnStateChanged?.Invoke();
            }
        }

        public void DismissRecoveryBanner()
        {
            SaveRepo?.DismissRecoveryBanner();
            OnStateChanged?.Invoke();
        }

        public void SavePreferences(UserPreferencesDto prefs)
        {
            SaveRepo?.UpdatePreferences(prefs);
            OnStateChanged?.Invoke();
        }

        public void ResetLocalData()
        {
            SaveRepo?.ResetLocalData();
            TurnArrow?.Hide();
            CubeView?.ClearHighlightMask();
            Playground?.ResetToSolved();
            CubeView?.ApplyImmediate(CubeState.CreateSolved());
            IsLearnModeActive = false;
            OnStateChanged?.Invoke();
        }

        public void ResetView()
        {
            OrbitCamera?.ResetViewForAspect(Screen.width > Screen.height);
        }

        public void ZoomIn()
        {
            OrbitCamera?.ZoomBy(1.25f);
        }

        public void ZoomOut()
        {
            OrbitCamera?.ZoomBy(-1.25f);
        }

        private void UpdateLearnVisuals()
        {
            if (CubeView == null || Learn == null || Learn.ActiveEntry == null)
            {
                TurnArrow?.Hide();
                return;
            }

            HintInfo? hint = Learn.ActiveHint;
            if (hint.HasValue && hint.Value.HasHint && !Learn.IsCompleted)
            {
                if (hint.Value.TargetMove.QuarterTurns != 0)
                {
                    TurnArrow?.ShowMove(hint.Value.TargetMove);
                }
                else
                {
                    TurnArrow?.Hide();
                }
                if (hint.Value.LayerHighlightMask != null)
                {
                    CubeView.SetHighlightMask(hint.Value.LayerHighlightMask);
                }
                else
                {
                    CubeView.ClearHighlightMask();
                }
                return;
            }

            TurnArrow?.Hide();
            if (Learn.HighlightEnabled && !Learn.IsCompleted)
            {
                CubeView.SetHighlightMask(HighlightMasks.Build(Learn.ActiveEntry.highlightMode));
            }
            else
            {
                CubeView.ClearHighlightMask();
            }
        }
    }
}
