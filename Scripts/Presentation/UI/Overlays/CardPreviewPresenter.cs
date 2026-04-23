using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace FeltHat.Spirecraft.Scripts.Presentation.UI.Overlays
{
    /// <summary>
    /// Shared card-preview node creation + centered layout.
    /// </summary>
    public static class CardPreviewPresenter
    {
        public static NCard BuildPreviewNode(CardModel model, Control host)
        {
            NCard node = NCard.Create(model);
            if (node == null || host == null)
            {
                return null;
            }

            node.Model = model;
            node.Visibility = ModelVisibility.Visible;
            node.MouseFilter = Control.MouseFilterEnum.Ignore;
            node.SetPretendCardCanBePlayed(true);
            node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            host.AddChildSafely(node);
            host.MoveChild(node, host.GetChildCount() - 1);
            node.TopLevel = false;
            node.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            node.OffsetLeft = 0f;
            node.OffsetTop = 0f;
            node.OffsetRight = 0f;
            node.OffsetBottom = 0f;
            node.Size = NCard.defaultSize;
            node.Scale = Vector2.One;
            node.PivotOffset = Vector2.Zero;
            node.Rotation = 0f;
            node.Modulate = Colors.White;
            return node;
        }

        public static void FreePreviewNode(ref NCard node)
        {
            if (node != null && GodotObject.IsInstanceValid(node))
            {
                node.QueueFreeSafely();
            }

            node = null;
        }

        public static void LayoutCentered(NCard node, Control host, float targetCardScale, Vector2 offset)
        {
            if (node == null || !GodotObject.IsInstanceValid(node) || host == null)
            {
                return;
            }

            Vector2 hostSize = host.Size;
            if (hostSize.X <= 0f || hostSize.Y <= 0f)
            {
                return;
            }

            Vector2 cardSize = node.Size;
            if (cardSize.X <= 0f || cardSize.Y <= 0f)
            {
                cardSize = NCard.defaultSize;
            }

            float scaleByHost = Mathf.Min(hostSize.X / cardSize.X, hostSize.Y / cardSize.Y);
            float scale = Mathf.Min(targetCardScale, scaleByHost);
            scale = Mathf.Max(0.1f, scale * 0.98f);
            node.Scale = Vector2.One * scale;
            node.PivotOffset = cardSize * 0.5f;

            Vector2 center = hostSize * 0.5f;
            node.Position = new Vector2(
                Mathf.Floor(center.X + offset.X),
                Mathf.Floor(center.Y + offset.Y));
        }
    }
}

