using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace FeltHat.Spirecraft.Scripts.Presentation.UI.Hover
{
    /// <summary>
    /// Shared delayed local-hover presenter.
    /// </summary>
    public sealed class HoverTipPresenter
    {
        private readonly Control _ownerHost;
        private readonly PanelContainer _panel;
        private readonly Label _title;
        private readonly Label _desc;
        private readonly CanvasLayer _layer;
        private ulong _requestId;
        private Control _tipOwner;

        public HoverTipPresenter(
            Control ownerHost,
            string layerName,
            int layerOrder,
            string panelName,
            StyleBox panelStyle,
            Color titleColor,
            int titleFontSize,
            Color descColor,
            int descFontSize)
        {
            _ownerHost = ownerHost;
            _layer = new CanvasLayer
            {
                Name = layerName,
                Layer = layerOrder
            };
            ownerHost.GetTree()?.Root?.AddChild(_layer);

            _panel = new PanelContainer
            {
                Name = panelName,
                Visible = false,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _panel.AddThemeStyleboxOverride("panel", panelStyle);

            MarginContainer margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 5);
            margin.AddThemeConstantOverride("margin_top", 5);
            margin.AddThemeConstantOverride("margin_right", 5);
            margin.AddThemeConstantOverride("margin_bottom", 5);
            _panel.AddChild(margin);

            VBoxContainer box = new VBoxContainer();
            box.AddThemeConstantOverride("separation", 4);
            margin.AddChild(box);

            _title = new Label
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                AutowrapMode = TextServer.AutowrapMode.Off
            };
            _title.AddThemeColorOverride("font_color", titleColor);
            _title.AddThemeFontSizeOverride("font_size", titleFontSize);

            _desc = new Label
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                AutowrapMode = TextServer.AutowrapMode.Off
            };
            _desc.AddThemeColorOverride("font_color", descColor);
            _desc.AddThemeFontSizeOverride("font_size", descFontSize);

            box.AddChild(_title);
            box.AddChild(_desc);
            _layer.AddChild(_panel);
        }

        public void Dispose()
        {
            if (_layer != null && GodotObject.IsInstanceValid(_layer))
            {
                _layer.QueueFree();
            }
        }

        public void CancelPending()
        {
            _requestId++;
        }

        public void Request(Control owner, string title, string description, double delaySeconds, bool suppress = false)
        {
            CancelPending();
            if (owner == null || !GodotObject.IsInstanceValid(owner))
            {
                return;
            }

            ulong requestId = _requestId;
            _ = ShowDelayedAsync(requestId, owner, title, description, delaySeconds, suppress);
        }

        public void ShowNow(Control owner, string title, string description)
        {
            if (owner == null || !GodotObject.IsInstanceValid(owner))
            {
                return;
            }

            NHoverTipSet.Remove(owner);
            _tipOwner = owner;
            _title.Text = title ?? string.Empty;
            bool hasDesc = !string.IsNullOrWhiteSpace(description);
            _desc.Visible = hasDesc;
            _desc.Text = hasDesc ? description : string.Empty;
            _panel.Visible = true;
            UpdatePosition();
        }

        public void Hide(Control owner = null)
        {
            if (owner != null && _tipOwner != owner)
            {
                return;
            }

            _tipOwner = null;
            _panel.Visible = false;
        }

        public void UpdatePosition(bool suppress = false)
        {
            if (_panel == null || !_panel.Visible || _tipOwner == null || !GodotObject.IsInstanceValid(_tipOwner))
            {
                return;
            }

            if (suppress)
            {
                Hide();
                return;
            }

            Vector2 mousePos = _ownerHost.GetViewport().GetMousePosition();
            if (!_tipOwner.GetGlobalRect().HasPoint(mousePos))
            {
                Hide();
                return;
            }

            Rect2 r = _tipOwner.GetGlobalRect();
            Vector2 anchor = r.End + new Vector2(14f, 6f);
            _panel.ResetSize();
            Vector2 size = _panel.Size;
            Vector2 vp = _ownerHost.GetViewportRect().Size;

            float x = anchor.X;
            float y = anchor.Y;
            if (x + size.X > vp.X - 8f)
            {
                x = r.Position.X - size.X - 10f;
            }
            if (y + size.Y > vp.Y - 8f)
            {
                y = vp.Y - size.Y - 8f;
            }
            if (x < 8f) x = 8f;
            if (y < 8f) y = 8f;

            _panel.GlobalPosition = new Vector2(x, y);
        }

        private async Task ShowDelayedAsync(ulong requestId, Control owner, string title, string description, double delaySeconds, bool suppress)
        {
            SceneTree tree = _ownerHost.GetTree();
            if (tree == null)
            {
                return;
            }

            await _ownerHost.ToSignal(tree.CreateTimer(delaySeconds), SceneTreeTimer.SignalName.Timeout);
            if (requestId != _requestId || suppress)
            {
                return;
            }

            if (owner == null || !GodotObject.IsInstanceValid(owner))
            {
                return;
            }

            Vector2 mousePos = _ownerHost.GetViewport().GetMousePosition();
            if (!owner.GetGlobalRect().HasPoint(mousePos))
            {
                return;
            }

            ShowNow(owner, title, description);
        }
    }
}

