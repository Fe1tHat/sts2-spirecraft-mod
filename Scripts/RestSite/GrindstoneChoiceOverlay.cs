using System;
using System.Linq;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.UI;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    public partial class GrindstoneChoiceOverlay : Control, IOverlayScreen, IScreenContext
    {
        private const string ThemeBasePath = "res://images/ui/theme/grindstone_overlay/";
        private const string LeftSlotThemePath = ThemeBasePath + "left_slot_frame.png";
        private const string RightSlotThemePath = ThemeBasePath + "right_slot_frame.png";
        private const string ArrowThemePath = ThemeBasePath + "left_to_right_arrow.png";

        // 九宫格切片参数（单位像素）：后续你直接改这里。
        private const int LeftSliceLeft = 128;
        private const int LeftSliceTop = 37;
        private const int LeftSliceRight = 128;
        private const int LeftSliceBottom = 137;

        private const int RightSliceLeft = 128;
        private const int RightSliceTop = 37;
        private const int RightSliceRight = 128;
        private const int RightSliceBottom = 137;
        // 目标卡牌展示缩放：九宫格中心区会按这个尺寸反推。
        private const float TargetCardScale = 0.94f;
        // 展示区相对卡牌额外留白（每边像素），让卡牌不会贴边。
        private const float DisplaySlackPerSide = 10f;
        private static readonly Vector2 FallbackFrameMinSize = new Vector2(372f, 518f);
        private const float PanelMarginH = 20f;
        private const float PanelMarginV = 16f;
        private const float ContentSpacing = 18f;
        private const float PreviewOffsetX = -10f;
        private const float PreviewOffsetY = -10f;

        private readonly Player _owner;
        private readonly TaskCompletionSource<CardModel> _completion = new();

        private CardModel _selectedCard;
        private CardModel _disenchantedPreviewModel;
        private bool _isPickingCard;

        private Control _leftHost;
        private Control _rightHost;
        private CenterContainer _centerRoot;
        private NCard _leftPreview;
        private NCard _rightPreview;
        private bool _reopenMapOnClose;

        public NetScreenType ScreenType => NetScreenType.CardSelection;
        public bool UseSharedBackstop => true;
        public Control DefaultFocusedControl => null;

        private GrindstoneChoiceOverlay(Player owner)
        {
            _owner = owner;
        }

        public static async Task<CardModel> PickAsync(Player owner)
        {
            LapisBackpackWidget backpack = BackpackUiLocator.Find();
            backpack?.PushTemporaryHide();

            try
            {
                bool wasMapOpen = NMapScreen.Instance?.IsOpen == true;
                if (wasMapOpen)
                {
                    NMapScreen.Instance.Close(animateOut: false);
                }

                GrindstoneChoiceOverlay overlay = new GrindstoneChoiceOverlay(owner);
                overlay._reopenMapOnClose = wasMapOpen;
                if (NOverlayStack.Instance != null)
                {
                    NOverlayStack.Instance.Push(overlay);
                }
                else
                {
                    NRun.Instance?.GlobalUi.AddChildSafely(overlay);
                }
                return await overlay._completion.Task;
            }
            finally
            {
                backpack?.PopTemporaryHide();
            }
        }

        public override void _Ready()
        {
            BuildUi();
            ApplyViewportBounds();
            Resized += ApplyViewportBounds;
            CallDeferred(MethodName.ApplyViewportBounds);
            UiLog("Overlay.Ready");
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
            {
                if (_isPickingCard)
                {
                    // 正在原版选牌界面时，不拦截 ESC，让选牌界面先关闭。
                    return;
                }

                Cancel();
                GetViewport()?.SetInputAsHandled();
            }
        }

        public override void _ExitTree()
        {
            if (_leftPreview != null && GodotObject.IsInstanceValid(_leftPreview))
            {
                _leftPreview.QueueFreeSafely();
            }

            if (_rightPreview != null && GodotObject.IsInstanceValid(_rightPreview))
            {
                _rightPreview.QueueFreeSafely();
            }
        }

        private void BuildUi()
        {
            SetAnchorsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Stop;

            ColorRect backdrop = new ColorRect();
            SpirecraftTheme.ApplyOverlayBackdrop(backdrop);
            backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
            this.AddChildSafely(backdrop);

            _centerRoot = new CenterContainer();
            _centerRoot.SetAnchorsPreset(LayoutPreset.FullRect);
            this.AddChildSafely(_centerRoot);

            Vector2 targetHostSize = GetTargetDisplayHostSize();
            Vector2 leftFrameMinSize = ResolveFrameMinSize(
                LeftSliceLeft,
                LeftSliceTop,
                LeftSliceRight,
                LeftSliceBottom,
                targetHostSize,
                FallbackFrameMinSize);
            Vector2 rightFrameMinSize = ResolveFrameMinSize(
                RightSliceLeft,
                RightSliceTop,
                RightSliceRight,
                RightSliceBottom,
                targetHostSize,
                FallbackFrameMinSize);
            float panelMinWidth = (PanelMarginH * 2f) + leftFrameMinSize.X + rightFrameMinSize.X + ContentSpacing;

            PanelContainer panel = new PanelContainer
            {
                CustomMinimumSize = new Vector2(panelMinWidth, 0f),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            SpirecraftTheme.ApplyPanelContainer(panel);
            _centerRoot.AddChildSafely(panel);

            MarginContainer margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", (int)PanelMarginH);
            margin.AddThemeConstantOverride("margin_top", (int)PanelMarginV);
            margin.AddThemeConstantOverride("margin_right", (int)PanelMarginH);
            margin.AddThemeConstantOverride("margin_bottom", (int)PanelMarginV);
            panel.AddChildSafely(margin);

            VBoxContainer root = new VBoxContainer();
            root.AddThemeConstantOverride("separation", 8);
            margin.AddChildSafely(root);

            Label title = new Label
            {
                Text = "祛魔",
                HorizontalAlignment = HorizontalAlignment.Left
            };
            SpirecraftTheme.ApplyTitleLabel(title);
            title.AddThemeFontSizeOverride("font_size", 30);
            root.AddChildSafely(title);

            root.AddChildSafely(new HSeparator());

            HBoxContainer content = new HBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            content.AddThemeConstantOverride("separation", (int)ContentSpacing);
            root.AddChildSafely(content);

            PanelContainer leftFrame = new PanelContainer
            {
                CustomMinimumSize = leftFrameMinSize,
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            leftFrame.AddThemeStyleboxOverride("panel", CreateLeftSlotStyle());
            content.AddChildSafely(leftFrame);

            _leftHost = new Control
            {
                MouseFilter = MouseFilterEnum.Ignore,
                ClipContents = true
            };
            _leftHost.SetAnchorsPreset(LayoutPreset.FullRect);
            _leftHost.Resized += LayoutPreviewCards;
            leftFrame.AddChildSafely(_leftHost);

            Control leftClickLayer = new Control
            {
                MouseFilter = MouseFilterEnum.Stop
            };
            leftClickLayer.SetAnchorsPreset(LayoutPreset.FullRect);
            leftClickLayer.GuiInput += OnLeftFrameGuiInput;
            leftFrame.AddChildSafely(leftClickLayer);

            Control arrowNode = CreateArrowNode();
            content.AddChildSafely(arrowNode);

            PanelContainer rightFrame = new PanelContainer
            {
                CustomMinimumSize = rightFrameMinSize,
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            rightFrame.AddThemeStyleboxOverride("panel", CreateRightSlotStyle());
            content.AddChildSafely(rightFrame);

            _rightHost = new Control
            {
                MouseFilter = MouseFilterEnum.Ignore,
                ClipContents = true
            };
            _rightHost.SetAnchorsPreset(LayoutPreset.FullRect);
            _rightHost.Resized += LayoutPreviewCards;
            rightFrame.AddChildSafely(_rightHost);

            Control rightClickLayer = new Control
            {
                MouseFilter = MouseFilterEnum.Stop
            };
            rightClickLayer.SetAnchorsPreset(LayoutPreset.FullRect);
            rightClickLayer.GuiInput += OnRightFrameGuiInput;
            rightFrame.AddChildSafely(rightClickLayer);
        }

        private void OnLeftFrameGuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
            {
                if (!HasAnyEnchantedCardInDeck())
                {
                    UiLog("LeftFrame clicked but no enchanted cards in deck");
                    AcceptEvent();
                    return;
                }

                UiLog("LeftFrame clicked -> start pick");
                TaskHelper.RunSafely(PickCardAsync());
                AcceptEvent();
            }
        }

        private bool HasAnyEnchantedCardInDeck()
        {
            return _owner?.Deck?.Cards != null && _owner.Deck.Cards.Any(card => card.Enchantment != null);
        }

        private void OnRightFrameGuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton mb || mb.ButtonIndex != MouseButton.Left || !mb.Pressed)
            {
                return;
            }

            if (_selectedCard == null || _selectedCard.Enchantment == null)
            {
                UiLog("RightFrame clicked but no valid selected enchanted card");
                return;
            }

            if (!_completion.Task.IsCompleted)
            {
                _completion.SetResult(_selectedCard);
            }

            UiLog($"RightFrame confirmed clear on card={_selectedCard.Id.Entry}");
            CloseOverlay();
            AcceptEvent();
        }

        private async Task PickCardAsync()
        {
            if (_isPickingCard)
            {
                UiLog("PickCard skipped: already picking");
                return;
            }

            _isPickingCard = true;
            CardSelectorPrefs prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1)
            {
                Cancelable = true,
                RequireManualConfirmation = true
            };

            Visible = false;
            bool picked = false;
            try
            {
                CardModel pickedCard = (await CardSelectCmd.FromDeckGeneric(
                    _owner,
                    prefs,
                    card => card.Enchantment != null)).FirstOrDefault();

                if (pickedCard == null)
                {
                    UiLog("PickCard canceled");
                    return;
                }

                _selectedCard = pickedCard;
                BuildRightPreviewModel();
                picked = true;
                UiLog($"PickCard selected={_selectedCard.Id.Entry} hasEnchant={_selectedCard.Enchantment != null}");
            }
            finally
            {
                Visible = true;
                _isPickingCard = false;
            }

            if (!picked || !IsInsideTree())
            {
                return;
            }

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            RefreshPreviewCards();
        }

        private void BuildRightPreviewModel()
        {
            _disenchantedPreviewModel = null;
            if (_selectedCard == null)
            {
                return;
            }

            try
            {
                CardModel preview = _selectedCard.ToMutable();
                preview.ClearEnchantmentInternal();
                _disenchantedPreviewModel = preview;
                UiLog("BuildRightPreviewModel by ToMutable ok");
            }
            catch (Exception ex)
            {
                UiLog($"BuildRightPreviewModel ToMutable faulted: {ex.GetType().Name} {ex.Message}");
                try
                {
                    var serialized = _selectedCard.ToSerializable();
                    CardModel preview = CardModel.FromSerializable(serialized);
                    preview.ClearEnchantmentInternal();
                    _disenchantedPreviewModel = preview;
                    UiLog("BuildRightPreviewModel by Serializable ok");
                }
                catch (Exception ex2)
                {
                    UiLog($"BuildRightPreviewModel Serializable faulted: {ex2.GetType().Name} {ex2.Message}");
                    _disenchantedPreviewModel = null;
                }
            }
        }

        private void RefreshPreviewCards()
        {
            if (_leftPreview != null && GodotObject.IsInstanceValid(_leftPreview))
            {
                _leftPreview.QueueFreeSafely();
                _leftPreview = null;
            }

            if (_rightPreview != null && GodotObject.IsInstanceValid(_rightPreview))
            {
                _rightPreview.QueueFreeSafely();
                _rightPreview = null;
            }

            if (_selectedCard != null)
            {
                _leftPreview = BuildPreviewNode(_selectedCard, _leftHost);
                UiLog($"LeftPreview built={_leftPreview != null}");
            }

            if (_disenchantedPreviewModel != null)
            {
                _rightPreview = BuildPreviewNode(_disenchantedPreviewModel, _rightHost);
                UiLog($"RightPreview built={_rightPreview != null}");
            }
            else
            {
                UiLog("RightPreview model is null");
            }

            LayoutPreviewCards();
            CallDeferred(MethodName.LayoutPreviewCards);
        }

        private static NCard BuildPreviewNode(CardModel model, Control host)
        {
            NCard node = NCard.Create(model);
            if (node == null || host == null)
            {
                UiLog($"BuildPreviewNode failed nodeNull={node == null} hostNull={host == null}");
                return null;
            }

            node.Model = model;
            node.Visibility = ModelVisibility.Visible;
            node.MouseFilter = MouseFilterEnum.Ignore;
            node.SetPretendCardCanBePlayed(true);
            node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            host.AddChildSafely(node);
            host.MoveChild(node, host.GetChildCount() - 1);
            node.TopLevel = false;
            node.SetAnchorsPreset(LayoutPreset.TopLeft);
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

        private void LayoutPreviewCards()
        {
            LayoutOne(_leftPreview, _leftHost);
            LayoutOne(_rightPreview, _rightHost);
        }

        private static void LayoutOne(NCard node, Control host)
        {
            if (node == null || !GodotObject.IsInstanceValid(node) || host == null)
            {
                return;
            }

            Vector2 hostSize = host.Size;
            if (hostSize.X <= 0f || hostSize.Y <= 0f)
            {
                UiLog($"LayoutOne skip hostSize={hostSize}");
                return;
            }

            Vector2 cardSize = node.Size;
            if (cardSize.X <= 0f || cardSize.Y <= 0f)
            {
                cardSize = NCard.defaultSize;
            }

            float scaleByHost = Mathf.Min(hostSize.X / cardSize.X, hostSize.Y / cardSize.Y);
            float scale = Mathf.Min(TargetCardScale, scaleByHost);
            scale = Mathf.Max(0.1f, scale * 0.98f);
            node.Scale = Vector2.One * scale;
            // 与附魔台展示逻辑保持一致：中心 pivot + 中心定位。
            node.PivotOffset = cardSize * 0.5f;
            Vector2 scaledSize = cardSize * scale;
            Vector2 center = hostSize * 0.5f;
            node.Position = new Vector2(Mathf.Floor(center.X + PreviewOffsetX), Mathf.Floor(center.Y + PreviewOffsetY));

            Vector2 hostGlobal = host.GlobalPosition;
            Rect2 hostRect = new Rect2(hostGlobal, hostSize);
            // 记录按“中心锚点”推导的卡牌可视矩形，便于核对是否仍有裁切。
            Vector2 inferredTopLeft = node.GlobalPosition - (node.PivotOffset * node.Scale);
            Rect2 cardRect = new Rect2(inferredTopLeft, scaledSize);
            float leftGap = cardRect.Position.X - hostRect.Position.X;
            float rightGap = (hostRect.Position.X + hostRect.Size.X) - (cardRect.Position.X + cardRect.Size.X);
            float topGap = cardRect.Position.Y - hostRect.Position.Y;
            float bottomGap = (hostRect.Position.Y + hostRect.Size.Y) - (cardRect.Position.Y + cardRect.Size.Y);
            UiLog(
                $"LayoutOne hostGlobal=({hostRect.Position.X:F1},{hostRect.Position.Y:F1}) hostSize=({hostRect.Size.X:F1},{hostRect.Size.Y:F1}) " +
                $"cardGlobal=({cardRect.Position.X:F1},{cardRect.Position.Y:F1}) cardSizeScaled=({cardRect.Size.X:F1},{cardRect.Size.Y:F1}) " +
                $"scale={scale:F3} localCenter=({center.X:F1},{center.Y:F1}) gaps(left={leftGap:F1},right={rightGap:F1},top={topGap:F1},bottom={bottomGap:F1})");
        }

        private static Control CreateArrowNode()
        {
            if (ResourceLoader.Exists(ArrowThemePath))
            {
                Texture2D tex = ResourceLoader.Load<Texture2D>(ArrowThemePath);
                if (tex != null)
                {
                    TextureRect arrow = new TextureRect
                    {
                        Texture = tex,
                        CustomMinimumSize = new Vector2(96f, 96f),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                        SizeFlagsVertical = SizeFlags.ShrinkCenter
                    };
                    return arrow;
                }
            }

            Label fallback = new Label
            {
                Text = "→",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                CustomMinimumSize = new Vector2(72f, 72f),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            fallback.AddThemeFontSizeOverride("font_size", 48);
            fallback.AddThemeColorOverride("font_color", new Color(0.9f, 0.9f, 0.9f, 1f));
            return fallback;
        }

        private void Cancel()
        {
            if (!_completion.Task.IsCompleted)
            {
                _completion.SetResult(null);
            }

            UiLog("Overlay.Cancel");
            CloseOverlay();
        }

        public void AfterOverlayOpened()
        {
        }

        public void AfterOverlayClosed()
        {
            if (_reopenMapOnClose && NMapScreen.Instance != null && !NMapScreen.Instance.IsOpen)
            {
                NMapScreen.Instance.Open(isOpenedFromTopBar: true);
            }
            this.QueueFreeSafely();
        }

        public void AfterOverlayShown()
        {
            Visible = true;
        }

        public void AfterOverlayHidden()
        {
            Visible = false;
        }

        private void CloseOverlay()
        {
            if (NOverlayStack.Instance != null)
            {
                NOverlayStack.Instance.Remove(this);
            }
            else
            {
                this.QueueFreeSafely();
            }
        }

        private void ApplyViewportBounds()
        {
            Rect2 viewportRect = GetViewportRect();
            Position = viewportRect.Position;
            Size = viewportRect.Size;
            SetAnchorsPreset(LayoutPreset.FullRect);
            OffsetLeft = 0f;
            OffsetTop = 0f;
            OffsetRight = 0f;
            OffsetBottom = 0f;

            if (_centerRoot != null)
            {
                _centerRoot.SetAnchorsPreset(LayoutPreset.FullRect);
                _centerRoot.OffsetLeft = 0f;
                _centerRoot.OffsetTop = 0f;
                _centerRoot.OffsetRight = 0f;
                _centerRoot.OffsetBottom = 0f;
            }
        }

        private static StyleBox CreateLeftSlotStyle()
        {
            return CreateNinePatchOrFallback(
                LeftSlotThemePath,
                LeftSliceLeft,
                LeftSliceTop,
                LeftSliceRight,
                LeftSliceBottom,
                new Color(0.22f, 0.22f, 0.22f, 1f));
        }

        private static Vector2 ResolveFrameMinSize(
            int marginLeft,
            int marginTop,
            int marginRight,
            int marginBottom,
            Vector2 targetHostSize,
            Vector2 fallback)
        {
            Vector2 centerFitNeed = new Vector2(
                targetHostSize.X + Mathf.Max(0, marginLeft) + Mathf.Max(0, marginRight),
                targetHostSize.Y + Mathf.Max(0, marginTop) + Mathf.Max(0, marginBottom));
            float minX = centerFitNeed.X;
            float minY = centerFitNeed.Y;
            if (minX <= 0f || minY <= 0f)
            {
                minX = Mathf.Max(minX, fallback.X);
                minY = Mathf.Max(minY, fallback.Y);
            }
            return new Vector2(minX, minY);
        }

        private static Vector2 GetTargetDisplayHostSize()
        {
            return (NCard.defaultSize * TargetCardScale) + new Vector2(DisplaySlackPerSide * 2f, DisplaySlackPerSide * 2f);
        }

        private static StyleBox CreateRightSlotStyle()
        {
            return CreateNinePatchOrFallback(
                RightSlotThemePath,
                RightSliceLeft,
                RightSliceTop,
                RightSliceRight,
                RightSliceBottom,
                new Color(0.22f, 0.22f, 0.22f, 1f));
        }

        private static StyleBox CreateNinePatchOrFallback(
            string texturePath,
            int marginLeft,
            int marginTop,
            int marginRight,
            int marginBottom,
            Color fallbackBg)
        {
            if (!string.IsNullOrEmpty(texturePath) && ResourceLoader.Exists(texturePath))
            {
                Texture2D tex = ResourceLoader.Load<Texture2D>(texturePath);
                if (tex != null)
                {
                    return new StyleBoxTexture
                    {
                        Texture = tex,
                        TextureMarginLeft = marginLeft,
                        TextureMarginTop = marginTop,
                        TextureMarginRight = marginRight,
                        TextureMarginBottom = marginBottom,
                        // 让 PanelContainer 的子节点直接落在九宫格内部中心区。
                        ContentMarginLeft = Mathf.Max(0, marginLeft),
                        ContentMarginTop = Mathf.Max(0, marginTop),
                        ContentMarginRight = Mathf.Max(0, marginRight),
                        ContentMarginBottom = Mathf.Max(0, marginBottom),
                        DrawCenter = true
                    };
                }
            }

            return new StyleBoxFlat
            {
                BgColor = fallbackBg,
                BorderColor = Colors.Black,
                BorderWidthLeft = 2,
                BorderWidthTop = 2,
                BorderWidthRight = 2,
                BorderWidthBottom = 2
            };
        }

        private static void UiLog(string msg)
        {
            _ = msg;
        }
    }
}


