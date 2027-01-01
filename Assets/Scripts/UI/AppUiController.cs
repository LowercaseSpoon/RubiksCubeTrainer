using RubiksCubeTrainer.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class AppUiController : MonoBehaviour
    {
        public UIDocument UiDocument;
        public AppBootstrap Bootstrap;

        private VisualElement _navBar;
        private PlaygroundScreen _playground;
        private LearnScreen _learn;
        private bool _inLearn;

        private void OnEnable()
        {
            if (Bootstrap != null)
            {
                Bootstrap.InitializeIfNeeded();
                Bootstrap.OnStateChanged += RefreshAll;
            }
            BuildUi();
            RefreshAll();
        }

        private void OnDisable()
        {
            if (Bootstrap != null)
            {
                Bootstrap.OnStateChanged -= RefreshAll;
            }
        }

        private void Update()
        {
            if (_inLearn)
            {
                _learn?.UpdateTimerOnly();
            }
            else
            {
                _playground?.UpdateTimerOnly();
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
            root.style.paddingLeft = 10f;
            root.style.paddingRight = 10f;
            root.style.paddingTop = 10f;
            root.style.paddingBottom = 10f;

            _navBar = new VisualElement { name = "stage3-nav" };
            _navBar.style.flexDirection = FlexDirection.Row;
            _navBar.style.marginBottom = 6f;

            Button pgBtn = Theme.CreateButton("Playground", "btn-nav-playground", Theme.SurfaceButtonAccent, 34f);
            pgBtn.style.flexGrow = 1f;
            pgBtn.clicked += ShowPlayground;

            Button learnBtn = Theme.CreateButton("Learn Algorithms", "btn-nav-learn", Theme.SurfaceButton, 34f);
            learnBtn.style.flexGrow = 1f;
            learnBtn.clicked += () => ShowLearn("beginner");

            _navBar.Add(pgBtn);
            _navBar.Add(learnBtn);
            root.Add(_navBar);

            _playground = new PlaygroundScreen(Bootstrap);
            _learn = new LearnScreen(Bootstrap);
            _learn.OnBackToMenu += ShowPlayground;
            _learn.Root.style.display = DisplayStyle.None;

            root.Add(_playground.Root);
            root.Add(_learn.Root);
        }

        private void ShowPlayground()
        {
            _inLearn = false;
            Bootstrap?.SetLearnModeActive(false);
            _playground.Root.style.display = DisplayStyle.Flex;
            _learn.Root.style.display = DisplayStyle.None;
            RefreshAll();
        }

        private void ShowLearn(string setId)
        {
            _inLearn = true;
            Bootstrap?.SetLearnModeActive(true);
            _playground.Root.style.display = DisplayStyle.None;
            _learn.Root.style.display = DisplayStyle.Flex;
            _learn.OpenSet(setId);
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (_inLearn)
            {
                _learn?.Refresh();
            }
            else
            {
                _playground?.Refresh();
            }
        }
    }
}
