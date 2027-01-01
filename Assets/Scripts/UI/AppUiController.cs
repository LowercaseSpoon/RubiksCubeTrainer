using RubiksCubeTrainer.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class AppUiController : MonoBehaviour
    {
        public UIDocument UiDocument;
        public AppBootstrap Bootstrap;

        private PlaygroundScreen _playground;

        private void OnEnable()
        {
            BuildUi();
            if (Bootstrap != null)
            {
                Bootstrap.InitializeIfNeeded();
                Bootstrap.OnStateChanged += RefreshAll;
                RefreshAll();
            }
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
            _playground?.UpdateTimerOnly();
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
            root.style.paddingTop = 12f;
            root.style.paddingBottom = 12f;

            _playground = new PlaygroundScreen(Bootstrap);
            root.Add(_playground.Root);
        }

        private void RefreshAll()
        {
            _playground?.Refresh();
        }
    }
}
