using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace FeltHat.Spirecraft.Scripts.Presentation.UI.Overlays
{
    /// <summary>
    /// Shared overlay helpers for viewport-fit, push/pop, and map reopen behavior.
    /// </summary>
    public static class BaseOverlayController
    {
        public static void ApplyViewportBounds(Control overlay, CenterContainer centerRoot)
        {
            if (overlay == null)
            {
                return;
            }

            Rect2 viewportRect = overlay.GetViewportRect();
            overlay.Position = viewportRect.Position;
            overlay.Size = viewportRect.Size;
            overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            overlay.OffsetLeft = 0f;
            overlay.OffsetTop = 0f;
            overlay.OffsetRight = 0f;
            overlay.OffsetBottom = 0f;

            if (centerRoot != null)
            {
                centerRoot.SetAnchorsPreset(Control.LayoutPreset.FullRect);
                centerRoot.OffsetLeft = 0f;
                centerRoot.OffsetTop = 0f;
                centerRoot.OffsetRight = 0f;
                centerRoot.OffsetBottom = 0f;
            }
        }

        public static void PushOverlay(IOverlayScreen overlay)
        {
            if (overlay == null)
            {
                return;
            }

            if (NOverlayStack.Instance != null)
            {
                NOverlayStack.Instance.Push(overlay);
            }
            else
            {
                if (overlay is Node node)
                {
                    NRun.Instance?.GlobalUi.AddChildSafely(node);
                }
            }
        }

        public static void CloseOverlay(IOverlayScreen overlay)
        {
            if (overlay == null)
            {
                return;
            }

            if (NOverlayStack.Instance != null)
            {
                NOverlayStack.Instance.Remove(overlay);
            }
            else
            {
                if (overlay is Node node)
                {
                    node.QueueFreeSafely();
                }
            }
        }

        public static bool CloseMapIfOpen()
        {
            bool wasMapOpen = NMapScreen.Instance?.IsOpen == true;
            if (wasMapOpen)
            {
                NMapScreen.Instance.Close(animateOut: false);
            }

            return wasMapOpen;
        }

        public static void ReopenMapIfNeeded(bool shouldReopen)
        {
            if (!shouldReopen)
            {
                return;
            }

            if (NMapScreen.Instance != null && !NMapScreen.Instance.IsOpen)
            {
                NMapScreen.Instance.Open(isOpenedFromTopBar: true);
            }
        }
    }
}
