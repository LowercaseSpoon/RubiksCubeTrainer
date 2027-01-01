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
        private readonly VisualElement _topArea;
        private readonly Label _timerLabel;
        private readonly Label _movesLabel;
        private readonly Label _scrambleLabel;
        private readonly Label _statusLabel;
        private readonly VisualElement _recoveryBanner;
        private readonly Label _recoveryLabel;
        private readonly HistoryPanel _historyPanel;
        private readonly MovePadController _movePad;
        private readonly VisualElement _collapsibleBody;
        private readonly Button _collapseBtn;
        private readonly VisualElement _btnRow;
        private bool _historyOpen;
        private bool _hudCollapsed;
        private bool _isLandscape;

        public event System.Action OnBackToMenu;

        public PlaygroundScreen(AppBootstrap bootstrap)
        {
            _bootstrap = bootstrap;

            Root = new VisualElement { name = "screen-playground" };
            Root.style.flexGrow = 1f;
            Root.style.flexDirection = FlexDirection.Column;
            Root.style.justifyContent = Justify.SpaceBetween;
            Root.pickingMode = PickingMode.Ignore;

            _topArea = new VisualElement { name = "playground-top" };
            _topArea.style.flexDirection = FlexDirection.Column;
            _topArea.style.flexShrink = 0f;
            _topArea.pickingMode = PickingMode.Ignore;

            _recoveryBanner = new VisualElement { name = "recovery-banner" };
            _recoveryBanner.style.flexDirection = FlexDirection.Row;
            _recoveryBanner.style.justifyContent = Justify.SpaceBetween;
            _recoveryBanner.style.alignItems = Align.Center;
            _recoveryBanner.style.flexShrink = 0f;
            _recoveryBanner.style.backgroundColor = Theme.SurfaceBannerWarn;
            _recoveryBanner.style.borderTopLeftRadius = Theme.RadiusSm;
            _recoveryBanner.style.borderTopRightRadius = Theme.RadiusSm;
            _recoveryBanner.style.borderBottomLeftRadius = Theme.RadiusSm;
            _recoveryBanner.style.borderBottomRightRadius = Theme.RadiusSm;
            _recoveryBanner.style.paddingLeft = 10f;
            _recoveryBanner.style.paddingRight = 6f;
            _recoveryBanner.style.paddingTop = 4f;
            _recoveryBanner.style.paddingBottom = 4f;
            _recoveryBanner.style.marginBottom = 4f;
            _recoveryBanner.style.display = DisplayStyle.None;

            _recoveryLabel = Theme.CreateLabel(string.Empty, "lbl-recovery-msg", 12f, true, Theme.TextPrimary);
            _recoveryLabel.style.flexGrow = 1f;
            Button dismissBtn = Theme.CreateButton("OK", "btn-dismiss-recovery", Theme.SurfaceButton, 30f);
            dismissBtn.clicked += () => _bootstrap?.DismissRecoveryBanner();
            _recoveryBanner.Add(_recoveryLabel);
            _recoveryBanner.Add(dismissBtn);
            _topArea.Add(_recoveryBanner);

            var header = new VisualElement { name = "playground-header" };
            header.style.flexDirection = FlexDirection.Column;
            header.style.flexShrink = 0f;
            Theme.ApplyCard(header);
            header.style.paddingTop = 6f;
            header.style.paddingBottom = 6f;

            var topRow = new VisualElement();
            topRow.style.flexDirection = FlexDirection.Row;
            topRow.style.flexWrap = Wrap.Wrap;
            topRow.style.justifyContent = Justify.SpaceBetween;
            topRow.style.alignItems = Align.Center;
            topRow.style.flexShrink = 0f;

            _timerLabel = Theme.CreateLabel("00:00.00", "lbl-timer", 22f, true);
            _timerLabel.style.flexShrink = 0f;
            _movesLabel = Theme.CreateLabel("0 moves", "lbl-moves", 12f, false, Theme.TextSecondary);
            _statusLabel = Theme.CreateLabel("Ready", "lbl-status", 12f, true, Theme.SurfaceButtonAccent);

            var rightMeta = new VisualElement();
            rightMeta.style.alignItems = Align.FlexEnd;
            rightMeta.style.flexShrink = 0f;
            rightMeta.Add(_statusLabel);
            rightMeta.Add(_movesLabel);

            var topRightRow = new VisualElement();
            topRightRow.style.flexDirection = FlexDirection.Row;
            topRightRow.style.alignItems = Align.Center;
            topRightRow.style.flexShrink = 0f;

            Button zoomOutBtn = Theme.CreateButton("-", "btn-pg-zoom-out", Theme.SurfaceButton, 30f);
            zoomOutBtn.style.minWidth = 30f;
            zoomOutBtn.style.fontSize = 14f;
            zoomOutBtn.clicked += () => _bootstrap?.ZoomOut();

            Button zoomInBtn = Theme.CreateButton("+", "btn-pg-zoom-in", Theme.SurfaceButton, 30f);
            zoomInBtn.style.minWidth = 30f;
            zoomInBtn.style.fontSize = 14f;
            zoomInBtn.clicked += () => _bootstrap?.ZoomIn();

            _collapseBtn = Theme.CreateButton("Hide", "btn-pg-collapse", Theme.SurfaceButton, 30f);
            _collapseBtn.style.fontSize = 11f;
            _collapseBtn.clicked += () =>
            {
                _hudCollapsed = !_hudCollapsed;
                ApplyCollapseState();
            };

            topRightRow.Add(zoomOutBtn);
            topRightRow.Add(zoomInBtn);
            topRightRow.Add(_collapseBtn);

            topRow.Add(_timerLabel);
            topRow.Add(topRightRow);
            header.Add(topRow);

            _collapsibleBody = new VisualElement { name = "playground-collapsible-body" };
            _collapsibleBody.style.flexDirection = FlexDirection.Column;
            _collapsibleBody.style.flexShrink = 0f;

            rightMeta.style.flexDirection = FlexDirection.Row;
            rightMeta.style.justifyContent = Justify.SpaceBetween;
            rightMeta.style.alignItems = Align.Center;
            _collapsibleBody.Add(rightMeta);

            _scrambleLabel = Theme.CreateLabel("Tap New Scramble to begin", "lbl-scramble", 11f, false, Theme.TextSecondary);
            _scrambleLabel.style.marginTop = 2f;
            _scrambleLabel.style.flexShrink = 0f;
            _collapsibleBody.Add(_scrambleLabel);

            _btnRow = new VisualElement();
            _btnRow.style.flexDirection = FlexDirection.Row;
            _btnRow.style.flexWrap = Wrap.Wrap;
            _btnRow.style.justifyContent = Justify.SpaceBetween;
            _btnRow.style.flexShrink = 0f;
            _btnRow.style.marginTop = 4f;

            Button menuBtn = Theme.CreateButton("Menu", "btn-pg-menu", Theme.SurfaceButton, 34f);
            menuBtn.style.fontSize = 12f;
            menuBtn.clicked += () => OnBackToMenu?.Invoke();

            Button scrambleBtn = Theme.CreateButton("Scramble", "btn-new-scramble", Theme.SurfaceButtonAccent, 34f);
            scrambleBtn.style.flexGrow = 1f;
            scrambleBtn.style.fontSize = 12f;
            scrambleBtn.clicked += () => _bootstrap?.PlaygroundNewScramble();

            Button resetBtn = Theme.CreateButton("Reset", "btn-reset-cube", Theme.SurfaceButton, 34f);
            resetBtn.style.fontSize = 12f;
            resetBtn.clicked += () => _bootstrap?.PlaygroundReset();

            Button resetViewBtn = Theme.CreateButton("View", "btn-reset-view", Theme.SurfaceButton, 34f);
            resetViewBtn.style.fontSize = 12f;
            resetViewBtn.clicked += () => _bootstrap?.ResetView();

            Button historyBtn = Theme.CreateButton("History", "btn-toggle-history", Theme.SurfaceButton, 34f);
            historyBtn.style.fontSize = 12f;
            historyBtn.clicked += () =>
            {
                _historyOpen = !_historyOpen;
                _historyPanel.SetVisible(_historyOpen);
                Refresh();
            };

            _btnRow.Add(menuBtn);
            _btnRow.Add(scrambleBtn);
            _btnRow.Add(resetBtn);
            _btnRow.Add(resetViewBtn);
            _btnRow.Add(historyBtn);
            _collapsibleBody.Add(_btnRow);
            header.Add(_collapsibleBody);
            _topArea.Add(header);

            _historyPanel = new HistoryPanel();
            _historyPanel.OnCloseRequested += () =>
            {
                _historyOpen = false;
                _historyPanel.SetVisible(false);
            };
            _topArea.Add(_historyPanel.Root);

            Root.Add(_topArea);

            var spacer = new VisualElement { name = "cube-viewport-spacer" };
            spacer.style.flexGrow = 1f;
            spacer.style.minHeight = 140f;
            spacer.style.minWidth = 140f;
            spacer.pickingMode = PickingMode.Ignore;
            Root.Add(spacer);

            _movePad = new MovePadController();
            _movePad.OnMovePressed += move => _bootstrap?.RequestMove(move);
            Root.Add(_movePad.Root);
        }

        private void ApplyCollapseState()
        {
            _collapsibleBody.style.display = _hudCollapsed ? DisplayStyle.None : DisplayStyle.Flex;
            _collapseBtn.text = _hudCollapsed ? "Show" : "Hide";
            if (_hudCollapsed)
            {
                _historyOpen = false;
                _historyPanel.SetVisible(false);
            }
            _topArea.style.width = _isLandscape
                ? (_hudCollapsed ? new Length(240f, LengthUnit.Pixel) : new Length(288f, LengthUnit.Pixel))
                : Length.Percent(100);
        }

        public void SetLayoutMode(bool isLandscape)
        {
            if (_isLandscape == isLandscape)
            {
                return;
            }
            _isLandscape = isLandscape;
            Root.style.flexDirection = isLandscape ? FlexDirection.Row : FlexDirection.Column;
            Root.style.alignItems = isLandscape ? Align.Center : Align.Stretch;
            _topArea.style.alignSelf = isLandscape ? Align.FlexStart : Align.Auto;
            ApplyCollapseState();
            _movePad.SetLayoutMode(isLandscape);
            _movePad.Root.style.alignSelf = isLandscape ? Align.Center : Align.Auto;
        }

        public void Refresh()
        {
            if (_bootstrap == null || _bootstrap.Playground == null)
            {
                return;
            }

            PlaygroundSession p = _bootstrap.Playground;
            _timerLabel.text = PlaygroundSession.FormatElapsed(p.ElapsedMs);
            _movesLabel.text = p.MoveCount == 1 ? "1 move" : $"{p.MoveCount} moves";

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
                ? "Tap Scramble to start a timed solve."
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
