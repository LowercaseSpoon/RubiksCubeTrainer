using System;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class SettingsScreen
    {
        public readonly VisualElement Root;
        private readonly AppBootstrap _bootstrap;
        private readonly VisualElement _skillRow;
        private readonly VisualElement _goalRow;
        private readonly Toggle _highlightToggle;
        private readonly VisualElement _resetConfirmRow;
        private readonly Button _resetStartBtn;

        private string _skill = "CompleteBeginner";
        private string _goal = "SolveFirstCube";

        public event Action OnBackToMenu;
        public event Action OnDataReset;

        public SettingsScreen(AppBootstrap bootstrap)
        {
            _bootstrap = bootstrap;

            Root = new VisualElement { name = "screen-settings" };
            Root.style.flexGrow = 1f;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = Theme.SurfaceDark;

            var card = new VisualElement { name = "settings-card" };
            card.style.flexDirection = FlexDirection.Column;
            card.style.paddingLeft = 16f;
            card.style.paddingRight = 16f;
            card.style.paddingTop = 18f;
            card.style.paddingBottom = 18f;
            Theme.ApplyCard(card);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            header.style.marginBottom = 10f;
            header.Add(Theme.CreateLabel("Settings", "lbl-settings-title", 20f, true));
            Button backBtn = Theme.CreateButton("Back", "btn-settings-back", Theme.SurfaceButton, 36f);
            backBtn.clicked += () => OnBackToMenu?.Invoke();
            header.Add(backBtn);
            card.Add(header);

            card.Add(Theme.CreateLabel("Skill Level (Guidance)", "lbl-settings-skill", 13f, true));
            _skillRow = new VisualElement { name = "settings-skill-row" };
            _skillRow.style.flexDirection = FlexDirection.Column;
            _skillRow.style.marginBottom = 10f;
            card.Add(_skillRow);

            card.Add(Theme.CreateLabel("Goal (Recommended Set)", "lbl-settings-goal", 13f, true));
            _goalRow = new VisualElement { name = "settings-goal-row" };
            _goalRow.style.flexDirection = FlexDirection.Column;
            _goalRow.style.marginBottom = 10f;
            card.Add(_goalRow);

            _highlightToggle = new Toggle("Highlight relevant section by default") { name = "toggle-settings-highlight" };
            _highlightToggle.style.color = Theme.TextPrimary;
            _highlightToggle.style.marginBottom = 12f;
            card.Add(_highlightToggle);

            Button saveBtn = Theme.CreateButton("Save Preferences", "btn-settings-save", Theme.SurfaceButtonAccent, 44f);
            saveBtn.style.marginBottom = 14f;
            saveBtn.clicked += () =>
            {
                UserPreferencesDto updated = OnboardingPolicy.BuildPreferences(_skill, _goal, true);
                updated.highlightEnabled = _highlightToggle.value;
                _bootstrap?.SavePreferences(updated);
                OnBackToMenu?.Invoke();
            };
            card.Add(saveBtn);

            _resetStartBtn = Theme.CreateButton("Reset Local Data", "btn-reset-data", Theme.SurfaceButtonDanger, 40f);
            _resetStartBtn.clicked += () =>
            {
                _resetStartBtn.style.display = DisplayStyle.None;
                _resetConfirmRow.style.display = DisplayStyle.Flex;
            };
            card.Add(_resetStartBtn);

            _resetConfirmRow = new VisualElement { name = "reset-confirm-row" };
            _resetConfirmRow.style.flexDirection = FlexDirection.Row;
            _resetConfirmRow.style.display = DisplayStyle.None;

            Button cancelResetBtn = Theme.CreateButton("Cancel", "btn-reset-cancel", Theme.SurfaceButton, 40f);
            cancelResetBtn.style.flexGrow = 1f;
            cancelResetBtn.clicked += () =>
            {
                _resetConfirmRow.style.display = DisplayStyle.None;
                _resetStartBtn.style.display = DisplayStyle.Flex;
            };

            Button confirmResetBtn = Theme.CreateButton("Confirm Reset", "btn-reset-confirm", Theme.SurfaceButtonDanger, 40f);
            confirmResetBtn.style.flexGrow = 1f;
            confirmResetBtn.clicked += () =>
            {
                _bootstrap?.ResetLocalData();
                _resetConfirmRow.style.display = DisplayStyle.None;
                _resetStartBtn.style.display = DisplayStyle.Flex;
                OnDataReset?.Invoke();
            };

            _resetConfirmRow.Add(cancelResetBtn);
            _resetConfirmRow.Add(confirmResetBtn);
            card.Add(_resetConfirmRow);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.Add(card);
            Root.Add(scroll);
        }

        public void Refresh()
        {
            UserPreferencesDto prefs = _bootstrap?.SaveRepo?.Data?.preferences ?? new UserPreferencesDto();
            _skill = prefs.skillLevel;
            _goal = prefs.learningGoal;
            _highlightToggle.SetValueWithoutNotify(prefs.highlightEnabled);
            _resetStartBtn.style.display = DisplayStyle.Flex;
            _resetConfirmRow.style.display = DisplayStyle.None;
            RebuildRows();
        }

        private void RebuildRows()
        {
            _skillRow.Clear();
            foreach (string s in OnboardingPolicy.SkillLevels)
            {
                Button b = Theme.CreateButton(
                    OnboardingPolicy.GetSkillLabel(s),
                    $"btn-set-skill-{s}",
                    s == _skill ? Theme.SurfaceButtonAccent : Theme.SurfaceButton,
                    36f);
                b.clicked += () =>
                {
                    _skill = s;
                    _highlightToggle.SetValueWithoutNotify(OnboardingPolicy.SkillToDefaultHighlight(s));
                    RebuildRows();
                };
                _skillRow.Add(b);
            }

            _goalRow.Clear();
            foreach (string g in OnboardingPolicy.LearningGoals)
            {
                Button b = Theme.CreateButton(
                    OnboardingPolicy.GetGoalLabel(g),
                    $"btn-set-goal-{g}",
                    g == _goal ? Theme.SurfaceButtonAccent : Theme.SurfaceButton,
                    36f);
                b.clicked += () =>
                {
                    _goal = g;
                    RebuildRows();
                };
                _goalRow.Add(b);
            }
        }
    }
}
