using System;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class MainMenuScreen
    {
        public readonly VisualElement Root;
        private readonly AppBootstrap _bootstrap;
        private readonly VisualElement _recoveryBanner;
        private readonly Label _recoveryLabel;
        private readonly Label _summaryLabel;
        private readonly Button _learnBtn;
        private readonly Label _recBadge;

        public event Action OnOpenPlayground;
        public event Action<string> OnOpenLearn;
        public event Action OnOpenSettings;

        public MainMenuScreen(AppBootstrap bootstrap)
        {
            _bootstrap = bootstrap;

            Root = new VisualElement { name = "screen-main-menu" };
            Root.style.flexGrow = 1f;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = Theme.SurfaceDark;

            var card = new VisualElement { name = "menu-card" };
            card.style.flexDirection = FlexDirection.Column;
            card.style.paddingLeft = 18f;
            card.style.paddingRight = 18f;
            card.style.paddingTop = 20f;
            card.style.paddingBottom = 20f;
            Theme.ApplyCard(card);

            _recoveryBanner = new VisualElement { name = "menu-recovery-banner" };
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
            _recoveryBanner.style.paddingTop = 6f;
            _recoveryBanner.style.paddingBottom = 6f;
            _recoveryBanner.style.marginBottom = 12f;
            _recoveryBanner.style.display = DisplayStyle.None;

            _recoveryLabel = Theme.CreateLabel(string.Empty, "lbl-menu-recovery", 12f, true);
            _recoveryLabel.style.flexGrow = 1f;
            Button dismissBtn = Theme.CreateButton("OK", "btn-menu-dismiss-recovery", Theme.SurfaceButton, 30f);
            dismissBtn.clicked += () => _bootstrap?.DismissRecoveryBanner();
            _recoveryBanner.Add(_recoveryLabel);
            _recoveryBanner.Add(dismissBtn);
            card.Add(_recoveryBanner);

            card.Add(Theme.CreateLabel("3x3 Cube Trainer", "lbl-menu-title", 26f, true));
            _recBadge = Theme.CreateLabel("Recommended: Beginner Method", "lbl-menu-rec", 13f, true, Theme.SurfaceButtonHighlight);
            _recBadge.style.marginTop = 4f;
            _recBadge.style.marginBottom = 14f;
            card.Add(_recBadge);

            Button playBtn = Theme.CreateButton("Playground", "btn-menu-playground", Theme.SurfaceButtonAccent, 52f);
            playBtn.style.fontSize = 16f;
            playBtn.style.marginBottom = 8f;
            playBtn.clicked += () => OnOpenPlayground?.Invoke();
            card.Add(playBtn);

            _learnBtn = Theme.CreateButton("Learn Algorithms", "btn-menu-learn", Theme.SurfaceButtonSuccess, 52f);
            _learnBtn.style.fontSize = 16f;
            _learnBtn.style.marginBottom = 8f;
            _learnBtn.clicked += () =>
            {
                string rec = _bootstrap?.SaveRepo?.Data?.preferences?.recommendedSetId ?? "beginner";
                OnOpenLearn?.Invoke(rec);
            };
            card.Add(_learnBtn);

            Button settingsBtn = Theme.CreateButton("Settings & Preferences", "btn-menu-settings", Theme.SurfaceButton, 44f);
            settingsBtn.style.marginBottom = 14f;
            settingsBtn.clicked += () => OnOpenSettings?.Invoke();
            card.Add(settingsBtn);

            _summaryLabel = Theme.CreateLabel("No solves yet", "lbl-menu-summary", 13f, false, Theme.TextSecondary);
            card.Add(_summaryLabel);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.Add(card);
            Root.Add(scroll);
        }

        public void Refresh()
        {
            string recovery = _bootstrap?.SaveRepo?.RecoveryBannerMessage ?? string.Empty;
            if (!string.IsNullOrEmpty(recovery))
            {
                _recoveryLabel.text = recovery;
                _recoveryBanner.style.display = DisplayStyle.Flex;
            }
            else
            {
                _recoveryBanner.style.display = DisplayStyle.None;
            }

            UserPreferencesDto prefs = _bootstrap?.SaveRepo?.Data?.preferences;
            string recSet = prefs?.recommendedSetId ?? "beginner";
            _recBadge.text = $"Recommended: {OnboardingPolicy.GetSetDisplayLabel(recSet)}  •  {prefs?.guidanceLevel ?? "Guided"}";

            AttemptStats stats = StatsCalculator.Compute(_bootstrap?.SaveRepo?.Data?.records);
            if (stats.TotalCount == 0)
            {
                _summaryLabel.text = "No solves yet — try Playground or Learn Algorithms!";
            }
            else
            {
                string best = stats.HasCleanBest
                    ? PlaygroundSession.FormatElapsed(stats.CleanBestMs)
                    : $"{PlaygroundSession.FormatElapsed(stats.BestMs)} (hint)";
                _summaryLabel.text = $"Total attempts: {stats.TotalCount}  •  Best: {best}";
            }
        }
    }
}
