using System;
using System.Collections.Generic;
using RubiksCubeTrainer.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class HistoryPanel
    {
        public readonly VisualElement Root;
        private readonly Label _statsLabel;
        private readonly ScrollView _list;

        public event Action OnCloseRequested;

        public HistoryPanel()
        {
            Root = new VisualElement { name = "history-panel" };
            Root.style.flexDirection = FlexDirection.Column;
            Root.style.maxHeight = 260f;
            Root.style.marginTop = 6f;
            Root.style.display = DisplayStyle.None;
            Theme.ApplyCard(Root);

            var header = new VisualElement { name = "history-header" };
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            header.style.marginBottom = 4f;

            header.Add(Theme.CreateLabel("History", "lbl-history-title", 15f, true));
            Button closeBtn = Theme.CreateButton("Close", "btn-history-close", Theme.SurfaceButton, 32f);
            closeBtn.clicked += () => OnCloseRequested?.Invoke();
            header.Add(closeBtn);
            Root.Add(header);

            _statsLabel = Theme.CreateLabel("Best: --  Avg: --", "lbl-history-stats", 12f, false, Theme.TextSecondary);
            _statsLabel.style.marginBottom = 6f;
            Root.Add(_statsLabel);

            _list = new ScrollView(ScrollViewMode.Vertical) { name = "history-scroll" };
            _list.style.flexGrow = 1f;
            Root.Add(_list);
        }

        public void SetVisible(bool visible)
        {
            Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Refresh(IReadOnlyList<PracticeRecordDto> records, string modeFilter, string caseIdFilter, string emptyMessage)
        {
            _list.Clear();

            AttemptStats stats = StatsCalculator.Compute(records, modeFilter, caseIdFilter);
            if (stats.TotalCount == 0)
            {
                _statsLabel.text = "Best: --   Avg: --   Attempts: 0";
                _list.Add(Theme.CreateLabel(emptyMessage, "lbl-history-empty", 13f, false, Theme.TextSecondary));
                return;
            }

            string bestText = stats.HasCleanBest
                ? PlaygroundSession.FormatElapsed(stats.CleanBestMs)
                : $"{PlaygroundSession.FormatElapsed(stats.BestMs)} (hint)";
            string avgSuffix = stats.AverageIncludesHinted ? " (incl. hinted)" : string.Empty;
            _statsLabel.text = $"Best: {bestText}   Avg: {PlaygroundSession.FormatElapsed(stats.AverageMs)}{avgSuffix}   N={stats.TotalCount}";

            int shown = 0;
            for (int i = 0; i < records.Count && shown < 40; i++)
            {
                PracticeRecordDto r = records[i];
                if (r == null) continue;
                if (modeFilter != null && r.mode != modeFilter) continue;
                if (caseIdFilter != null && r.caseId != caseIdFilter) continue;

                string badge = r.usedHint ? "[Hinted]" : "[Clean]";
                string line = $"{PlaygroundSession.FormatElapsed(r.elapsedMs)}  •  {r.moveCount} moves  •  {badge}";
                Color col = r.usedHint ? Theme.SurfaceButtonHighlight : Theme.TextPrimary;
                _list.Add(Theme.CreateLabel(line, $"history-row-{shown}", 12f, false, col));
                shown++;
            }
        }
    }
}
