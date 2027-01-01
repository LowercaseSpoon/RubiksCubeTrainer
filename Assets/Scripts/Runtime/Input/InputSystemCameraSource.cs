using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Programmatic New Input System camera input (activeInputHandler: 1).
    /// Supports touch single-finger orbit, two-finger pinch zoom/pan, and mouse
    /// left-drag orbit / right-drag pan / scroll zoom. Gates drags starting on UI
    /// Toolkit elements via panel.Pick (null-safe in EditMode/headless tests).
    /// </summary>
    public sealed class InputSystemCameraSource : ICameraInputSource
    {
        private readonly UIDocument _uiDocument;
        private bool _mouseOrbitActive;
        private bool _mousePanActive;
        private bool _touchDragging;
        private float _lastPinchDistance;
        private Vector2 _lastTwoFingerCenter;

        public InputSystemCameraSource(UIDocument uiDocument)
        {
            _uiDocument = uiDocument;
        }

        public CameraInputSample ReadInput()
        {
            var sample = new CameraInputSample();

            // Prefer active touchscreen when touches are present.
            Touchscreen touch = Touchscreen.current;
            if (touch != null)
            {
                int activeCount = 0;
                Vector2 p0 = Vector2.zero;
                Vector2 p1 = Vector2.zero;
                Vector2 d0 = Vector2.zero;
                bool anyBegan = false;

                for (int i = 0; i < touch.touches.Count; i++)
                {
                    var t = touch.touches[i];
                    if (!t.press.isPressed) continue;
                    if (t.press.wasPressedThisFrame) anyBegan = true;

                    if (activeCount == 0)
                    {
                        p0 = t.position.ReadValue();
                        d0 = t.delta.ReadValue();
                    }
                    else if (activeCount == 1)
                    {
                        p1 = t.position.ReadValue();
                    }
                    activeCount++;
                }

                if (activeCount == 0)
                {
                    _touchDragging = false;
                    _lastPinchDistance = 0f;
                }
                else if (activeCount == 1)
                {
                    if (anyBegan)
                    {
                        _touchDragging = !IsOverUi(p0);
                    }
                    _lastPinchDistance = 0f;
                    if (_touchDragging)
                    {
                        sample.OrbitDelta = d0;
                    }
                    else
                    {
                        sample.IsBlockedByUi = true;
                    }
                    return sample;
                }
                else
                {
                    if (anyBegan || _lastPinchDistance <= 0f)
                    {
                        _touchDragging = !IsOverUi(p0) && !IsOverUi(p1);
                        _lastPinchDistance = Vector2.Distance(p0, p1);
                        _lastTwoFingerCenter = (p0 + p1) * 0.5f;
                    }
                    else if (_touchDragging)
                    {
                        float dist = Vector2.Distance(p0, p1);
                        sample.ZoomDelta = (dist - _lastPinchDistance) * 0.02f;
                        _lastPinchDistance = dist;

                        Vector2 center = (p0 + p1) * 0.5f;
                        sample.PanDelta = center - _lastTwoFingerCenter;
                        _lastTwoFingerCenter = center;
                    }
                    return sample;
                }
            }

            // Mouse / trackpad fallback
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return sample;
            }

            Vector2 mousePos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _mouseOrbitActive = !IsOverUi(mousePos);
            }
            if (!mouse.leftButton.isPressed)
            {
                _mouseOrbitActive = false;
            }

            if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)
            {
                _mousePanActive = !IsOverUi(mousePos);
            }
            if (!mouse.rightButton.isPressed && !mouse.middleButton.isPressed)
            {
                _mousePanActive = false;
            }

            Vector2 delta = mouse.delta.ReadValue();
            if (_mouseOrbitActive)
            {
                sample.OrbitDelta = delta;
            }
            if (_mousePanActive)
            {
                sample.PanDelta = delta;
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.001f && !IsOverUi(mousePos))
            {
                sample.ZoomDelta = scroll * 0.01f;
            }

            return sample;
        }

        private bool IsOverUi(Vector2 screenPosition)
        {
            if (_uiDocument == null || _uiDocument.rootVisualElement == null)
            {
                return false;
            }

            IPanel panel = _uiDocument.rootVisualElement.panel;
            if (panel == null)
            {
                return false;
            }

            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(
                panel,
                new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            VisualElement picked = panel.Pick(panelPos);
            return picked != null && picked.pickingMode == PickingMode.Position && picked != _uiDocument.rootVisualElement;
        }
    }
}
