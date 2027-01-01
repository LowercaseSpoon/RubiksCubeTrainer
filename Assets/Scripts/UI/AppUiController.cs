using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public enum AppScreen
    {
        Onboarding,
        MainMenu,
        Playground,
        Learn,
        Settings
    }

    public sealed class AppUiController : MonoBehaviour
    {
        public UIDocument UiDocument;
        public AppBootstrap Bootstrap;

        private OnboardingScreen _onboarding;
        private MainMenuScreen _menu;
        private PlaygroundScreen _playground;
        private LearnScreen _learn;
        private SettingsScreen _settings;
        private AppScreen _activeScreen;
        private Rect _lastSafeArea;
        private int _lastW;
        private int _lastH;
        private Vector2 _lastPanelSize;
        private bool _hasLayoutOrientation;
        private bool _lastIsLandscape;

        public AppScreen ActiveScreen => _activeScreen;

        private void OnEnable()
        {
            if (Bootstrap != null)
            {
                Bootstrap.InitializeIfNeeded();
                Bootstrap.OnStateChanged += RefreshActive;
            }
            BuildUi();

            bool onboarded = Bootstrap?.SaveRepo?.Data?.preferences?.hasCompletedOnboarding ?? false;
            ShowScreen(onboarded ? AppScreen.MainMenu : AppScreen.Onboarding);
        }

        private void OnDisable()
        {
            if (Bootstrap != null)
            {
                Bootstrap.OnStateChanged -= RefreshActive;
            }
        }

        private void Update()
        {
            Vector2 panelSize = GetCurrentPanelSize();
            bool isLandscape = Screen.width > Screen.height;
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastW ||
                Screen.height != _lastH ||
                panelSize != _lastPanelSize ||
                isLandscape != _lastIsLandscape)
            {
                ApplyResponsiveLayout(isLandscape);
            }

            if (_activeScreen == AppScreen.Playground)
            {
                _playground?.UpdateTimerOnly();
            }
            else if (_activeScreen == AppScreen.Learn)
            {
                _learn?.UpdateTimerOnly();
            }
        }

        private void BuildUi()
        {
            if (UiDocument == null || UiDocument.rootVisualElement == null)
            {
                return;
            }

            VisualElement root = UiDocument.rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1f;
            ApplySafeArea();

            _onboarding = new OnboardingScreen();
            _onboarding.OnCompleted += prefs =>
            {
                Bootstrap?.SavePreferences(prefs);
                ShowScreen(AppScreen.MainMenu);
            };

            _menu = new MainMenuScreen(Bootstrap);
            _menu.OnOpenPlayground += () => ShowScreen(AppScreen.Playground);
            _menu.OnOpenLearn += setId =>
            {
                ShowScreen(AppScreen.Learn);
                _learn.OpenSet(setId);
            };
            _menu.OnOpenSettings += () => ShowScreen(AppScreen.Settings);

            _playground = new PlaygroundScreen(Bootstrap);
            _playground.OnBackToMenu += () => ShowScreen(AppScreen.MainMenu);

            _learn = new LearnScreen(Bootstrap);
            _learn.OnBackToMenu += () => ShowScreen(AppScreen.MainMenu);

            _settings = new SettingsScreen(Bootstrap);
            _settings.OnBackToMenu += () => ShowScreen(AppScreen.MainMenu);
            _settings.OnDataReset += () => ShowScreen(AppScreen.Onboarding);

            root.Add(_onboarding.Root);
            root.Add(_menu.Root);
            root.Add(_playground.Root);
            root.Add(_learn.Root);
            root.Add(_settings.Root);

            ApplyResponsiveLayout(Screen.width > Screen.height);
        }

        public void ShowScreen(AppScreen screen)
        {
            _activeScreen = screen;
            if (_onboarding != null) _onboarding.Root.style.display = screen == AppScreen.Onboarding ? DisplayStyle.Flex : DisplayStyle.None;
            if (_menu != null) _menu.Root.style.display = screen == AppScreen.MainMenu ? DisplayStyle.Flex : DisplayStyle.None;
            if (_playground != null) _playground.Root.style.display = screen == AppScreen.Playground ? DisplayStyle.Flex : DisplayStyle.None;
            if (_learn != null) _learn.Root.style.display = screen == AppScreen.Learn ? DisplayStyle.Flex : DisplayStyle.None;
            if (_settings != null) _settings.Root.style.display = screen == AppScreen.Settings ? DisplayStyle.Flex : DisplayStyle.None;

            if (Bootstrap != null)
            {
                Bootstrap.SetLearnModeActive(screen == AppScreen.Learn);
                Bootstrap.IsTimerPaused = screen != AppScreen.Playground && screen != AppScreen.Learn;
            }

            RefreshActive();
        }

        private void RefreshActive()
        {
            switch (_activeScreen)
            {
                case AppScreen.MainMenu: _menu?.Refresh(); break;
                case AppScreen.Playground: _playground?.Refresh(); break;
                case AppScreen.Learn: _learn?.Refresh(); break;
                case AppScreen.Settings: _settings?.Refresh(); break;
            }
        }

        private Vector2 GetCurrentPanelSize()
        {
            IPanel panel = UiDocument?.rootVisualElement?.panel;
            if (panel != null && panel.visualTree != null)
            {
                return panel.visualTree.layout.size;
            }
            return Vector2.zero;
        }

        private void ApplyResponsiveLayout(bool isLandscape)
        {
            bool orientationChanged = !_hasLayoutOrientation || _lastIsLandscape != isLandscape;
            _hasLayoutOrientation = true;
            _lastIsLandscape = isLandscape;
            ApplySafeArea();
            _playground?.SetLayoutMode(isLandscape);
            _learn?.SetLayoutMode(isLandscape);
            if (orientationChanged)
            {
                Bootstrap?.OrbitCamera?.ResetViewForAspect(isLandscape);
            }
        }

        private void ApplySafeArea()
        {
            if (UiDocument == null || UiDocument.rootVisualElement == null) return;
            _lastSafeArea = Screen.safeArea;
            _lastW = Screen.width;
            _lastH = Screen.height;
            _lastPanelSize = GetCurrentPanelSize();
            SafeAreaHelper.ApplyTo(UiDocument.rootVisualElement, 10f);
        }
    }
}
