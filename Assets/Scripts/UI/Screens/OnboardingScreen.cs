using System;
using RubiksCubeTrainer.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class OnboardingScreen
    {
        public readonly VisualElement Root;
        private readonly VisualElement _skillRow;
        private readonly VisualElement _goalRow;
        private readonly Label _previewLabel;

        private string _selectedSkill = "CompleteBeginner";
        private string _selectedGoal = "SolveFirstCube";

        public event Action<UserPreferencesDto> OnCompleted;

        public OnboardingScreen()
        {
            Root = new VisualElement { name = "screen-onboarding" };
            Root.style.flexGrow = 1f;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = Theme.SurfaceDark;

            var card = new VisualElement { name = "onboarding-card" };
            card.style.flexDirection = FlexDirection.Column;
            card.style.paddingLeft = 16f;
            card.style.paddingRight = 16f;
            card.style.paddingTop = 18f;
            card.style.paddingBottom = 18f;
            Theme.ApplyCard(card);

            card.Add(Theme.CreateLabel("Welcome to 3x3 Cube Trainer", "lbl-onboard-title", 22f, true));
            Label sub = Theme.CreateLabel("Tell us your level and goal so we can tailor recommendations and guidance.", "lbl-onboard-sub", 13f, false, Theme.TextSecondary);
            sub.style.marginTop = 4f;
            sub.style.marginBottom = 14f;
            card.Add(sub);

            card.Add(Theme.CreateLabel("1. Skill Level", "lbl-onboard-skill", 14f, true));
            _skillRow = new VisualElement { name = "onboard-skill-options" };
            _skillRow.style.flexDirection = FlexDirection.Column;
            _skillRow.style.marginTop = 4f;
            _skillRow.style.marginBottom = 12f;
            card.Add(_skillRow);

            card.Add(Theme.CreateLabel("2. Goal", "lbl-onboard-goal", 14f, true));
            _goalRow = new VisualElement { name = "onboard-goal-options" };
            _goalRow.style.flexDirection = FlexDirection.Column;
            _goalRow.style.marginTop = 4f;
            _goalRow.style.marginBottom = 12f;
            card.Add(_goalRow);

            _previewLabel = Theme.CreateLabel(string.Empty, "lbl-onboard-preview", 13f, true, Theme.SurfaceButtonHighlight);
            _previewLabel.style.marginBottom = 14f;
            card.Add(_previewLabel);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.Add(card);

            var btnRow = new VisualElement();
            btnRow.style.flexDirection = FlexDirection.Row;
            btnRow.style.justifyContent = Justify.SpaceBetween;

            Button skipBtn = Theme.CreateButton("Skip", "btn-onboard-skip", Theme.SurfaceButton, 44f);
            skipBtn.style.flexGrow = 1f;
            skipBtn.clicked += () => OnCompleted?.Invoke(OnboardingPolicy.BuildSkipDefaults());

            Button startBtn = Theme.CreateButton("Start Learning", "btn-onboard-start", Theme.SurfaceButtonAccent, 44f);
            startBtn.style.flexGrow = 2f;
            startBtn.clicked += () => OnCompleted?.Invoke(OnboardingPolicy.BuildPreferences(_selectedSkill, _selectedGoal, true));

            btnRow.Add(skipBtn);
            btnRow.Add(startBtn);
            card.Add(btnRow);

            Root.Add(scroll);
            RebuildOptions();
        }

        private void RebuildOptions()
        {
            _skillRow.Clear();
            foreach (string skill in OnboardingPolicy.SkillLevels)
            {
                bool active = skill == _selectedSkill;
                Button b = Theme.CreateButton(
                    OnboardingPolicy.GetSkillLabel(skill),
                    $"btn-skill-{skill}",
                    active ? Theme.SurfaceButtonAccent : Theme.SurfaceButton,
                    40f);
                b.clicked += () =>
                {
                    _selectedSkill = skill;
                    _selectedGoal = OnboardingPolicy.SkillToDefaultGoal(skill);
                    RebuildOptions();
                };
                _skillRow.Add(b);
            }

            _goalRow.Clear();
            foreach (string goal in OnboardingPolicy.LearningGoals)
            {
                bool active = goal == _selectedGoal;
                Button b = Theme.CreateButton(
                    OnboardingPolicy.GetGoalLabel(goal),
                    $"btn-goal-{goal}",
                    active ? Theme.SurfaceButtonAccent : Theme.SurfaceButton,
                    40f);
                b.clicked += () =>
                {
                    _selectedGoal = goal;
                    RebuildOptions();
                };
                _goalRow.Add(b);
            }

            UserPreferencesDto preview = OnboardingPolicy.BuildPreferences(_selectedSkill, _selectedGoal, true);
            string hl = preview.highlightEnabled ? "ON" : "OFF";
            _previewLabel.text = $"Recommended: {OnboardingPolicy.GetSetDisplayLabel(preview.recommendedSetId)}  •  Guidance: {preview.guidanceLevel}  •  Highlight: {hl}";
        }
    }
}
