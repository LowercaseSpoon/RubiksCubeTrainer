using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class PlaygroundScreen
    {
        public readonly VisualElement Root;
        private readonly AppBootstrap _bootstrap;
        private readonly Label _timerLabel;
        private readonly Label _movesLabel;
        private readonly Label _scrambleLabel;
        private readonly Label _statusLabel;
        private readonly VisualElement _recoveryBanner;
        private readonly Label _recoveryLabel;
        private readonly HistoryPanel _historyPanel;
        private readonly MovePadController _movePad;
        private bool _historyOpen;

        public event System.Action OnBackToMenu;

        public PlaygroundScreen(AppBootstrap bootstrap)
        {
            _bootstrap = bootstrap;

            Root = new VisualElement { name = "screen-playground" };
            Root.style.flexGrow = 1f;
            Root.style.flexDirection = FlexDirection.Column;
            Root.style.justifyContent = Justify.SpaceBetween;
            Root.pickingMode = PickingMode.Ignore;

            // Top container (header + recovery banner + scramble + history drawer)
            var topArea = new VisualElement { name = "playground-top" };
            topArea.style.flexDirection = FlexDirection.Column;
            topArea.pickingMode = PickingMode.Ignore;

            // Recovery banner (hidden unless corrupt save occurred)
            _recoveryBanner = new VisualElement { name = "recovery-banner" };
            _recoveryBanner.style.flexDirection = FlexDirection.Row;
            _recoveryBanner.style.justifyContent = Justify.SpaceBetween;
            _recoveryBanner.style.alignItems = Align.Center;
            _recoveryBanner.style.backgroundColor = Theme.SurfaceBannerWarn;
            _recoveryBanner.style.borderTopLeftRadius = Theme.RadiusSm;
            _recoveryBanner.style.borderTopRightRadius = Theme.RadiusSm;
            _recoveryBanner.style.borderBottomLeftRadius = Theme.RadiusSm;
            _recoveryBanner.style.borderBottomRightRadius = Theme.RadiusSm;
            _recoveryBanner.style.paddingLeft = 10f;
            _recoveryBanner.style.paddingRight = 6f;
            _recoveryBanner.style.paddingTop = 4f;
            _recoveryBanner.style.paddingBottom = 4f;
            _recoveryBanner.style.marginBottom = 6f;
            _recoveryBanner.style.display = DisplayStyle.None;

            _recoveryLabel = Theme.CreateLabel(string.Empty, "lbl-recovery-msg", 12f, true, Theme.TextPrimary);
            _recoveryLabel.style.flexGrow = 1f;
            Button dismissBtn = Theme.CreateButton("OK", "btn-dismiss-recovery", Theme.SurfaceButton, 30f);
            dismissBtn.clicked += () => _bootstrap?.DismissRecoveryBanner();
            _recoveryBanner.Add(_recoveryLabel);
            _recoveryBanner.Add(dismissBtn);
            topArea.Add(_recoveryBanner);

            // Header bar with timer + moves + status
            var header = new VisualElement { name = "playground-header" };
            header.style.flexDirection = FlexDirection.Column;
            Theme.ApplyCard(header);

            var topRow = new VisualElement();
            topRow.style.flexDirection = FlexDirection.Row;
            topRow.style.justifyContent = Justify.SpaceBetween;
            topRow.style.alignItems = Align.Center;

            _timerLabel = Theme.CreateLabel("00:00.00", "lbl-timer", 24f, true);
            _movesLabel = Theme.CreateLabel("0 moves", "lbl-moves", 13f, false, Theme.TextSecondary);
            _statusLabel = Theme.CreateLabel("Ready", "lbl-status", 12f, true, Theme.SurfaceButtonAccent);

            var rightMeta = new VisualElement();
            rightMeta.style.alignItems = Align.FlexEnd;
            rightMeta.Add(_statusLabel);
            rightMeta.Add(_movesLabel);

            topRow.Add(_timerLabel);
            topRow.Add(rightMeta);
            header.Add(topRow);

            _scrambleLabel = Theme.CreateLabel("Tap New Scramble to begin", "lbl-scramble", 12f, false, Theme.TextSecondary);
            _scrambleLabel.style.marginTop = 4f;
            header.Add(_scrambleLabel);

            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.justifyContent = Justify.SpaceBetween;
            btnRow.style.marginTop = 6f;

            Button scrambleBtn = Theme.CreateButton("New Scramble", "btn-new-scramble", Theme.SurfaceButtonAccent, 38f);
            scrambleBtn.style.flexGrow = 1f;
            scrambleBtn.clicked += () => _bootstrap?.PlaygroundNewScramble();

            Button resetBtn = Theme.CreateButton("Reset", "btn-reset-cube", Theme.SurfaceButton, 38f);
            resetBtn.clicked += () => _bootstrap?.PlaygroundReset();

            Button resetViewBtn = Theme.CreateButton("View", "btn-reset-view", Theme.SurfaceButton, 38f);
            resetViewBtn.clicked += () => _bootstrap?.ResetView();

            Button historyBtn = Theme.CreateButton("History", "btn-toggle-history", Theme.SurfaceButton, 38f);
            historyBtn.clicked += () =>
            {
                _historyOpen = !_historyOpen;
                _historyPanel.SetVisible(_historyOpen);
                Refresh();
            };

            Button menuBtn = Theme.CreateButton("Menu", "btn-pg-menu", Theme.SurfaceButton, 38f);
            menuBtn.clicked += () => OnBackToMenu?.Invoke();

            btnRow.Add(menuBtn);
            btnRow.Add(scrambleBtn);
            btnRow.Add(resetBtn);
            btnRow.Add(resetViewBtn);
            btnRow.Add(historyBtn);
            header.Add(btnRow);
            topArea.Add(header);

            _historyPanel = new HistoryPanel();
            _historyPanel.OnCloseRequested += () =>
            {
                _historyOpen = false;
                _historyPanel.SetVisible(false);
            };
            topArea.Add(_historyPanel.Root);

            Root.Add(topArea);

            // Transparent center spacer so orbit/pan/zoom drags hit 3D cube.
            var spacer = new VisualElement { name = "cube-viewport-spacer" };
            spacer.style.flexGrow = 1f;
            spacer.pickingMode = PickingMode.Ignore;
            Root.Add(spacer);

            // Bottom move pad (strictly 18 outer-layer buttons in Playground).
            _movePad = new MovePadController();
            _movePad.OnMovePressed += move => _bootstrap?.RequestMove(move);
            Root.Add(_movePad.Root);
        }

        public void Refresh()
        {
            if (_bootstrap == null || _bootstrap.Playground == null)
            {
                return;
            }

            PlaygroundSession p = _bootstrap.Playground;
            _timerLabel.text = PlaygroundSession.FormatElapsed(p.ElapsedMs);
            _movesLabel.text = $"{p.MoveCount} moves";

            switch (p.Status)
            {
                case PlaygroundState.Idle:
                    _statusLabel.text = "Free Play";
                    _statusLabel.style.color = Theme.TextSecondary;
                    break;
                case PlaygroundState.Scrambled:
                    _statusLabel.text = "Turn to Start";
                    _statusLabel.style.color = Theme.SurfaceButtonHighlight;
                    break;
                case PlaygroundState.Running:
                    _statusLabel.text = "Timing...";
                    _statusLabel.style.color = Theme.SurfaceButtonAccent;
                    break;
                case PlaygroundState.Solved:
                    _statusLabel.text = "Solved!";
                    _statusLabel.style.color = Theme.SurfaceButtonSuccess;
                    break;
            }

            _scrambleLabel.text = string.IsNullOrEmpty(p.CurrentScrambleNotation)
                ? "Tap New Scramble to start a timed solve."
                : $"Scramble: {p.CurrentScrambleNotation}";

            string recovery = _bootstrap.SaveRepo?.RecoveryBannerMessage ?? string.Empty;
            if (!string.IsNullOrEmpty(recovery))
            {
                _recoveryLabel.text = recovery;
                _recoveryBanner.style.display = DisplayStyle.Flex;
            }
            else
            {
                _recoveryBanner.style.display = DisplayStyle.None;
            }

            if (_historyOpen)
            {
                _historyPanel.Refresh(
                    _bootstrap.SaveRepo?.Data?.records,
                    "playground",
                    null,
                    "Complete a scramble to record your first time.");
            }
        }

        public void UpdateTimerOnly()
        {
            if (_bootstrap?.Playground != null && _bootstrap.Playground.Status == PlaygroundState.Running)
            {
                _timerLabel.text = PlaygroundSession.FormatElapsed(_bootstrap.Playground.ElapsedMs);
            }
        }
    }
}
