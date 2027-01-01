using RubiksCubeTrainer.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public sealed class AppUiController : MonoBehaviour
    {
        public UIDocument UiDocument;
        public AppBootstrap Bootstrap;

        private MovePadController _movePad;

        private void OnEnable()
        {
            BuildUi();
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
            root.style.flexDirection = FlexDirection.Column;
            root.style.justifyContent = Justify.SpaceBetween;
            root.style.paddingLeft = 10f;
            root.style.paddingRight = 10f;
            root.style.paddingTop = 12f;
            root.style.paddingBottom = 12f;

            // Header bar (compact, non-blocking for 3D cube center area)
            var header = new VisualElement { name = "stage1-header" };
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            Theme.ApplyCard(header);

            header.Add(Theme.CreateLabel("3x3 Cube Trainer", "lbl-title", 18f, true));

            Button resetViewBtn = Theme.CreateButton("Reset View", "btn-reset-view", Theme.SurfaceButtonAccent, 38f);
            resetViewBtn.clicked += () => Bootstrap?.ResetView();
            header.Add(resetViewBtn);
            root.Add(header);

            // Transparent center spacer so pointer/touch reaches the 3D cube orbit controller.
            var spacer = new VisualElement { name = "cube-viewport-spacer" };
            spacer.style.flexGrow = 1f;
            spacer.pickingMode = PickingMode.Ignore;
            root.Add(spacer);

            // Bottom move pad (18 outer-layer buttons).
            _movePad = new MovePadController();
            _movePad.OnMovePressed += move => Bootstrap?.RequestMove(move);
            root.Add(_movePad.Root);
        }
    }
}
