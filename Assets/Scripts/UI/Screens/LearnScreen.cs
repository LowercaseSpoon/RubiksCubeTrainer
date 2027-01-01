using System;
using System.Collections.Generic;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class LearnScreen
    {
        public readonly VisualElement Root;
        private readonly AppBootstrap _bootstrap;

        private readonly VisualElement _catalogView;
        private readonly VisualElement _practiceView;

        private readonly VisualElement _setTabsRow;
        private readonly TextField _searchField;
        private readonly VisualElement _stageChipsRow;
        private readonly ScrollView _caseList;

        private readonly Label _caseTitle;
        private readonly Label _caseDesc;
        private readonly Label _timerLabel;
        private readonly Label _statusLabel;
        private readonly Label _hintLabel;
        private readonly Label _algLabel;
        private readonly Toggle _highlightToggle;
        private readonly Button _youtubeBtn;
        private readonly HistoryPanel _historyPanel;
        private readonly MovePadController _movePad;

        private string _activeSetId = "beginner";
        private string _activeStageFilter = string.Empty;
        private bool _historyOpen;

        public event Action OnBackToMenu;

        public LearnScreen(AppBootstrap bootstrap)
        {
            _bootstrap = bootstrap;

            Root = new VisualElement { name = "screen-learn" };
            Root.style.flexGrow = 1f;
            Root.style.flexDirection = FlexDirection.Column;
            Root.style.justifyContent = Justify.SpaceBetween;
            Root.pickingMode = PickingMode.Ignore;

            // --- CATALOG SUB-VIEW ---
            _catalogView = new VisualElement { name = "learn-catalog-view" };
            _catalogView.style.flexGrow = 1f;
            _catalogView.style.flexDirection = FlexDirection.Column;
            Theme.ApplyCard(_catalogView);

            var catHeader = new VisualElement();
            catHeader.style.flexDirection = FlexDirection.Row;
            catHeader.style.justifyContent = Justify.SpaceBetween;
            catHeader.style.alignItems = Align.Center;
            catHeader.style.marginBottom = 6f;

            catHeader.Add(Theme.CreateLabel("Learn Algorithms", "lbl-learn-title", 18f, true));
            Button backBtn = Theme.CreateButton("Menu", "btn-learn-menu", Theme.SurfaceButton, 34f);
            backBtn.clicked += () => OnBackToMenu?.Invoke();
            catHeader.Add(backBtn);
            _catalogView.Add(catHeader);

            _setTabsRow = new VisualElement { name = "learn-set-tabs" };
            _setTabsRow.style.flexDirection = FlexDirection.Row;
            _setTabsRow.style.marginBottom = 6f;
            _catalogView.Add(_setTabsRow);

            _searchField = new TextField { name = "learn-search" };
            _searchField.style.marginBottom = 6f;
            _searchField.RegisterValueChangedCallback(_ => RefreshCatalogList());
            _catalogView.Add(_searchField);

            _stageChipsRow = new VisualElement { name = "learn-stage-chips" };
            _stageChipsRow.style.flexDirection = FlexDirection.Row;
            _stageChipsRow.style.flexWrap = Wrap.Wrap;
            _stageChipsRow.style.marginBottom = 6f;
            _catalogView.Add(_stageChipsRow);

            _caseList = new ScrollView(ScrollViewMode.Vertical) { name = "learn-case-list" };
            _caseList.style.flexGrow = 1f;
            _catalogView.Add(_caseList);

            Root.Add(_catalogView);

            // --- PRACTICE SUB-VIEW ---
            _practiceView = new VisualElement { name = "learn-practice-view" };
            _practiceView.style.flexGrow = 1f;
            _practiceView.style.flexDirection = FlexDirection.Column;
            _practiceView.style.justifyContent = Justify.SpaceBetween;
            _practiceView.style.display = DisplayStyle.None;
            _practiceView.pickingMode = PickingMode.Ignore;

            var topArea = new VisualElement();
            topArea.style.flexDirection = FlexDirection.Column;
            topArea.pickingMode = PickingMode.Ignore;

            var card = new VisualElement();
            Theme.ApplyCard(card);

            var topRow = new VisualElement();
            topRow.style.flexDirection = FlexDirection.Row;
            topRow.style.justifyContent = Justify.SpaceBetween;
            topRow.style.alignItems = Align.Center;

            Button toCatalogBtn = Theme.CreateButton("Cases", "btn-learn-cases", Theme.SurfaceButton, 34f);
            toCatalogBtn.clicked += ShowCatalog;
            _timerLabel = Theme.CreateLabel("00:00.00", "lbl-learn-timer", 18f, true);
            Button viewBtn = Theme.CreateButton("View", "btn-learn-view", Theme.SurfaceButton, 34f);
            viewBtn.clicked += () => _bootstrap?.ResetView();

            topRow.Add(toCatalogBtn);
            topRow.Add(_timerLabel);
            topRow.Add(viewBtn);
            card.Add(topRow);

            _caseTitle = Theme.CreateLabel("Case", "lbl-case-title", 16f, true);
            _caseTitle.style.marginTop = 4f;
            _caseDesc = Theme.CreateLabel(string.Empty, "lbl-case-desc", 12f, false, Theme.TextSecondary);
            _statusLabel = Theme.CreateLabel("Ready", "lbl-learn-status", 12f, true, Theme.SurfaceButtonAccent);
            _algLabel = Theme.CreateLabel(string.Empty, "lbl-learn-alg", 12f, false, Theme.TextSecondary);
            _hintLabel = Theme.CreateLabel(string.Empty, "lbl-learn-hint", 13f, true, Theme.SurfaceButtonHighlight);
            _hintLabel.style.display = DisplayStyle.None;

            card.Add(_caseTitle);
            card.Add(_caseDesc);
            card.Add(_statusLabel);
            card.Add(_algLabel);
            card.Add(_hintLabel);

            _highlightToggle = new Toggle("Highlight relevant section?") { name = "toggle-highlight" };
            _highlightToggle.style.color = Theme.TextPrimary;
            _highlightToggle.style.marginTop = 4f;
            _highlightToggle.RegisterValueChangedCallback(evt => _bootstrap?.LearnSetHighlightEnabled(evt.newValue));
            card.Add(_highlightToggle);

            var actionRow = new VisualElement();
            actionRow.style.flexDirection = FlexDirection.Row;
            actionRow.style.flexWrap = Wrap.Wrap;
            actionRow.style.marginTop = 6f;

            Button hintBtn = Theme.CreateButton("Reveal Next Step", "btn-reveal-hint", Theme.SurfaceButtonHighlight, 36f);
            hintBtn.style.flexGrow = 1f;
            hintBtn.clicked += () => _bootstrap?.LearnRevealNextStep();

            Button undoBtn = Theme.CreateButton("Undo Last", "btn-undo-last", Theme.SurfaceButton, 36f);
            undoBtn.clicked += () => _bootstrap?.LearnUndoLast();

            Button resetBtn = Theme.CreateButton("Reset Case", "btn-reset-case", Theme.SurfaceButton, 36f);
            resetBtn.clicked += () => _bootstrap?.LearnResetCase();

            Button histBtn = Theme.CreateButton("Stats", "btn-learn-history", Theme.SurfaceButton, 36f);
            histBtn.clicked += () =>
            {
                _historyOpen = !_historyOpen;
                _historyPanel.SetVisible(_historyOpen);
                RefreshPractice();
            };

            _youtubeBtn = Theme.CreateButton("YouTube Walkthrough", "btn-youtube-link", Theme.SurfaceButtonDanger, 36f);
            _youtubeBtn.style.display = DisplayStyle.None;
            _youtubeBtn.clicked += () =>
            {
                string url = _bootstrap?.Learn?.ActiveEntry?.youtubeUrl;
                ExternalLinkHandler.TryOpen(url);
            };

            actionRow.Add(hintBtn);
            actionRow.Add(undoBtn);
            actionRow.Add(resetBtn);
            actionRow.Add(histBtn);
            actionRow.Add(_youtubeBtn);
            card.Add(actionRow);

            topArea.Add(card);

            _historyPanel = new HistoryPanel();
            _historyPanel.OnCloseRequested += () =>
            {
                _historyOpen = false;
                _historyPanel.SetVisible(false);
            };
            topArea.Add(_historyPanel.Root);
            _practiceView.Add(topArea);

            var spacer = new VisualElement { name = "learn-cube-spacer" };
            spacer.style.flexGrow = 1f;
            spacer.pickingMode = PickingMode.Ignore;
            _practiceView.Add(spacer);

            _movePad = new MovePadController();
            _movePad.OnMovePressed += move => _bootstrap?.RequestMove(move);
            _practiceView.Add(_movePad.Root);

            Root.Add(_practiceView);
        }

        public void OpenSet(string setId)
        {
            _activeSetId = string.IsNullOrEmpty(setId) ? "beginner" : setId;
            _activeStageFilter = string.Empty;
            ShowCatalog();
        }

        public void ShowCatalog()
        {
            _catalogView.style.display = DisplayStyle.Flex;
            _practiceView.style.display = DisplayStyle.None;
            if (_bootstrap != null)
            {
                _bootstrap.IsTimerPaused = true;
                _bootstrap.HideLearnVisuals();
            }
            RebuildSetTabs();
            RebuildStageChips();
            RefreshCatalogList();
        }

        public void Refresh()
        {
            if (_practiceView.style.display == DisplayStyle.Flex)
            {
                RefreshPractice();
            }
            else
            {
                RefreshCatalogList();
            }
        }

        public void UpdateTimerOnly()
        {
            if (_practiceView.style.display == DisplayStyle.Flex &&
                _bootstrap?.Learn != null &&
                _bootstrap.Learn.HasStartedTimer &&
                !_bootstrap.Learn.IsCompleted)
            {
                _timerLabel.text = PlaygroundSession.FormatElapsed(_bootstrap.Learn.ElapsedMs);
            }
        }

        private void RebuildSetTabs()
        {
            _setTabsRow.Clear();
            string[] sets = { "beginner", "f2l", "oll", "pll" };
            string[] labels = { "Beginner", "F2L", "OLL", "PLL" };

            for (int i = 0; i < sets.Length; i++)
            {
                string sid = sets[i];
                int count = _bootstrap?.Catalog?.GetSet(sid)?.Count ?? 0;
                Color bg = sid == _activeSetId ? Theme.SurfaceButtonAccent : Theme.SurfaceButton;
                Button tab = Theme.CreateButton($"{labels[i]} ({count})", $"btn-set-{sid}", bg, 34f);
                tab.style.flexGrow = 1f;
                tab.style.fontSize = 12f;
                tab.clicked += () =>
                {
                    _activeSetId = sid;
                    _activeStageFilter = string.Empty;
                    RebuildSetTabs();
                    RebuildStageChips();
                    RefreshCatalogList();
                };
                _setTabsRow.Add(tab);
            }
        }

        private void RebuildStageChips()
        {
            _stageChipsRow.Clear();
            if (_bootstrap?.Catalog == null) return;

            Button allChip = Theme.CreateButton(
                "All",
                "btn-stage-all",
                string.IsNullOrEmpty(_activeStageFilter) ? Theme.SurfaceButtonAccent : Theme.SurfaceButton,
                28f);
            allChip.style.fontSize = 11f;
            allChip.clicked += () =>
            {
                _activeStageFilter = string.Empty;
                RebuildStageChips();
                RefreshCatalogList();
            };
            _stageChipsRow.Add(allChip);

            List<string> stages = _bootstrap.Catalog.GetStages(_activeSetId);
            for (int i = 0; i < stages.Count; i++)
            {
                string stage = stages[i];
                bool selected = string.Equals(stage, _activeStageFilter, StringComparison.OrdinalIgnoreCase);
                Button chip = Theme.CreateButton(stage, $"btn-stage-{i}", selected ? Theme.SurfaceButtonAccent : Theme.SurfaceButton, 28f);
                chip.style.fontSize = 11f;
                chip.clicked += () =>
                {
                    _activeStageFilter = stage;
                    RebuildStageChips();
                    RefreshCatalogList();
                };
                _stageChipsRow.Add(chip);
            }
        }

        private void RefreshCatalogList()
        {
            _caseList.Clear();
            if (!string.IsNullOrEmpty(_bootstrap?.CatalogLoadError))
            {
                _caseList.Add(Theme.CreateLabel(_bootstrap.CatalogLoadError, "lbl-catalog-error", 13f, true, Theme.SurfaceButtonDanger));
                return;
            }

            List<AlgorithmEntryDto> entries = _bootstrap?.Catalog?.Filter(_activeSetId, _activeStageFilter, _searchField.value) ?? new List<AlgorithmEntryDto>();
            if (entries.Count == 0)
            {
                _caseList.Add(Theme.CreateLabel("No cases match your filter.", "lbl-catalog-empty", 13f, false, Theme.TextSecondary));
                return;
            }

            IReadOnlyList<PracticeRecordDto> records = _bootstrap?.SaveRepo?.Data?.records;
            for (int i = 0; i < entries.Count; i++)
            {
                AlgorithmEntryDto entry = entries[i];
                AttemptStats stats = StatsCalculator.Compute(records, "learn", entry.id);
                string meta = stats.TotalCount == 0
                    ? "No attempts yet"
                    : (stats.HasCleanBest
                        ? $"Best: {PlaygroundSession.FormatElapsed(stats.CleanBestMs)} ({stats.TotalCount})"
                        : $"Best (hint): {PlaygroundSession.FormatElapsed(stats.BestMs)} ({stats.TotalCount})");

                Button row = Theme.CreateButton($"{entry.name}  —  {entry.stage}\n{meta}", $"btn-case-{entry.id}", Theme.SurfaceButton, 48f);
                row.style.unityTextAlign = TextAnchor.MiddleLeft;
                row.style.fontSize = 12f;
                row.clicked += () => OpenPractice(entry);
                _caseList.Add(row);
            }
        }

        private void OpenPractice(AlgorithmEntryDto entry)
        {
            _catalogView.style.display = DisplayStyle.None;
            _practiceView.style.display = DisplayStyle.Flex;
            _historyOpen = false;
            _historyPanel.SetVisible(false);

            List<string> extras = AlgorithmCatalog.GetRequiredExtraControlGroups(entry);
            _movePad.SetContextualExtras(extras);

            if (_bootstrap != null)
            {
                _bootstrap.IsTimerPaused = false;
                _bootstrap.LearnLoadCase(entry);
            }
            RefreshPractice();
        }

        private void RefreshPractice()
        {
            LearnSession l = _bootstrap?.Learn;
            if (l == null || l.ActiveEntry == null)
            {
                return;
            }

            _caseTitle.text = $"{l.ActiveEntry.name} ({l.ActiveEntry.stage})";
            _caseDesc.text = l.ActiveEntry.description;
            _timerLabel.text = PlaygroundSession.FormatElapsed(l.ElapsedMs);
            _highlightToggle.SetValueWithoutNotify(l.HighlightEnabled);

            string guidance = _bootstrap?.SaveRepo?.Data?.preferences?.guidanceLevel ?? "Guided";
            if (guidance == "Minimal" && !l.UsedHint && !l.IsCompleted)
            {
                _algLabel.text = "Algorithm hidden (tap Reveal Next Step for help)";
            }
            else
            {
                _algLabel.text = $"Algorithm: {l.ActiveEntry.solutionMoves}";
            }

            if (l.IsCompleted)
            {
                string hintTag = l.UsedHint ? "with hint" : "clean";
                _statusLabel.text = $"Completed ({hintTag}) in {l.MoveCount} moves!";
                _statusLabel.style.color = Theme.SurfaceButtonSuccess;
                _hintLabel.style.display = DisplayStyle.None;
                _movePad.SetHighlightedMove(null);
            }
            else if (l.IsOffPath)
            {
                _statusLabel.text = $"Off path ({l.OffPathCount}) — use Undo Last or Reveal Next Step";
                _statusLabel.style.color = Theme.SurfaceButtonHighlight;
            }
            else
            {
                _statusLabel.text = $"Step {l.ExpectedIndex}/{l.TotalSteps}  •  Moves: {l.MoveCount}";
                _statusLabel.style.color = Theme.SurfaceButtonAccent;
            }

            if (l.ActiveHint.HasValue && l.ActiveHint.Value.HasHint && !l.IsCompleted)
            {
                _hintLabel.text = l.ActiveHint.Value.Message;
                _hintLabel.style.display = DisplayStyle.Flex;
                _movePad.SetHighlightedMove(l.ActiveHint.Value.TargetMove.QuarterTurns != 0 ? l.ActiveHint.Value.TargetMove : (MoveToken?)null);
            }
            else
            {
                _hintLabel.style.display = DisplayStyle.None;
                _movePad.SetHighlightedMove(null);
            }

            // Strictly hide YouTube button unless URL passes fail-closed allowlist.
            bool showYt = ExternalLinkHandler.CanOpen(l.ActiveEntry.youtubeUrl);
            _youtubeBtn.style.display = showYt ? DisplayStyle.Flex : DisplayStyle.None;

            if (_historyOpen)
            {
                _historyPanel.Refresh(
                    _bootstrap.SaveRepo?.Data?.records,
                    "learn",
                    l.ActiveEntry.id,
                    "No attempts for this case yet.");
            }
        }
    }
}
