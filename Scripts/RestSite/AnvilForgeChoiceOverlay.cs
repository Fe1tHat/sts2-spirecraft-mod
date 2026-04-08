using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Currency;
using FeltHat.Spirecraft.Scripts.Rewards;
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
    public sealed class AnvilForgeChoiceResult
    {
        public CardModel Card { get; }
        public EnchantedBookItem Book { get; }
        public EnchantChoice Choice { get; }

        public AnvilForgeChoiceResult(CardModel card, EnchantedBookItem book, EnchantChoice choice)
        {
            Card = card;
            Book = book;
            Choice = choice;
        }
    }

    public partial class AnvilForgeChoiceOverlay : Control, IOverlayScreen, IScreenContext
    {
        private const string ThemeBasePath = "res://images/ui/theme/anvil_overlay/";
        private const string LeftSlotThemePath = ThemeBasePath + "card_slot_frame.png";
        private const string MidSlotThemePath = ThemeBasePath + "book_slot_frame.png";
        private const string RightSlotThemePath = ThemeBasePath + "preview_slot_frame.png";
        private const string PlusIconPath = ThemeBasePath + "plus_icon.png";
        private const string ArrowIconPath = "res://images/ui/theme/grindstone_overlay/left_to_right_arrow.png";
        private const string BookIconPath = "res://images/ui/topbar/enchanted_book.png";
        private const double HoverTipDelaySeconds = 1.00;

        private const int CardSliceLeft = 7;
        private const int CardSliceTop = 7;
        private const int CardSliceRight = 7;
        private const int CardSliceBottom = 7;

        private const int BookSliceLeft = 2;
        private const int BookSliceTop = 2;
        private const int BookSliceRight = 2;
        private const int BookSliceBottom = 2;

        private const int PreviewSliceLeft = 7;
        private const int PreviewSliceTop = 7;
        private const int PreviewSliceRight = 7;
        private const int PreviewSliceBottom = 7;

        private const float TargetCardScale = 0.94f;
        private const float DisplaySlackPerSide = 10f;
        private const float PreviewOffsetX = -10f;
        private const float PreviewOffsetY = -10f;

        private readonly Player _owner;
        private readonly TaskCompletionSource<AnvilForgeChoiceResult> _completion = new();

        private CardModel _selectedCard;
        private EnchantedBookItem _selectedBook;
        private EnchantChoice _selectedBookChoice;
        private CardModel _previewCardModel;
        private bool _isPickingCard;
        private bool _isPickingBook;

        private CenterContainer _centerRoot;
        private Control _leftHost;
        private Control _midHost;
        private Control _rightHost;
        private NCard _leftPreview;
        private NCard _rightPreview;
        private TextureRect _bookIconNode;
        private Texture2D _bookTexture;
        private Texture2D _bookHoverTexture;
        private bool _bookMouseDown;
        private bool _bookHovering;
        private Label _bookLabelNode;
        private ulong _bookHoverRequestId;
        private CanvasLayer _bookHoverLayer;
        private PanelContainer _bookHoverPanel;
        private Label _bookHoverTitle;
        private Label _bookHoverDesc;
        private Control _bookHoverOwner;
        private bool _reopenMapOnClose;

        public NetScreenType ScreenType => NetScreenType.CardSelection;
        public bool UseSharedBackstop => true;
        public Control DefaultFocusedControl => null;

        private AnvilForgeChoiceOverlay(Player owner)
        {
            _owner = owner;
        }

        public static async Task<AnvilForgeChoiceResult> PickAsync(Player owner)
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

                AnvilForgeChoiceOverlay overlay = new AnvilForgeChoiceOverlay(owner);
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
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
            {
                if (_isPickingCard || _isPickingBook)
                {
                    // 子流程（选牌/选书）打开时，不拦截 ESC，让子界面先处理返回。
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

            if (_bookHoverLayer != null && GodotObject.IsInstanceValid(_bookHoverLayer))
            {
                _bookHoverLayer.QueueFree();
                _bookHoverLayer = null;
            }
        }

        public override void _Process(double delta)
        {
            UpdateBookHoverPosition();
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

            Vector2 targetHostSize = GetTargetCardHostSize();
            Vector2 leftFrameMin = GetFrameSize(CardSliceLeft, CardSliceTop, CardSliceRight, CardSliceBottom, targetHostSize);
            Vector2 rightFrameMin = GetFrameSize(PreviewSliceLeft, PreviewSliceTop, PreviewSliceRight, PreviewSliceBottom, targetHostSize);
            Vector2 midFrameMin = new Vector2(96f, 96f);
            float symbolWidth = 64f;
            float panelMinWidth = 40f + leftFrameMin.X + symbolWidth + midFrameMin.X + symbolWidth + rightFrameMin.X + 54f;

            PanelContainer panel = new PanelContainer
            {
                CustomMinimumSize = new Vector2(panelMinWidth, 0f),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            SpirecraftTheme.ApplyPanelContainer(panel);
            _centerRoot.AddChildSafely(panel);

            MarginContainer margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 20);
            margin.AddThemeConstantOverride("margin_top", 16);
            margin.AddThemeConstantOverride("margin_right", 20);
            margin.AddThemeConstantOverride("margin_bottom", 16);
            panel.AddChildSafely(margin);

            VBoxContainer root = new VBoxContainer();
            root.AddThemeConstantOverride("separation", 8);
            margin.AddChildSafely(root);

            Label title = new Label
            {
                Text = "锻造",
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
            content.AddThemeConstantOverride("separation", 18);
            root.AddChildSafely(content);

            PanelContainer leftFrame = new PanelContainer
            {
                CustomMinimumSize = leftFrameMin,
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            leftFrame.AddThemeStyleboxOverride("panel", CreateSlotStyle(LeftSlotThemePath, CardSliceLeft, CardSliceTop, CardSliceRight, CardSliceBottom, new Color(0.22f, 0.22f, 0.22f, 1f)));
            content.AddChildSafely(leftFrame);

            _leftHost = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
            _leftHost.SetAnchorsPreset(LayoutPreset.FullRect);
            _leftHost.Resized += LayoutPreviewCards;
            leftFrame.AddChildSafely(_leftHost);

            Control leftClick = new Control { MouseFilter = MouseFilterEnum.Stop };
            leftClick.SetAnchorsPreset(LayoutPreset.FullRect);
            leftClick.GuiInput += OnLeftFrameGuiInput;
            leftFrame.AddChildSafely(leftClick);

            content.AddChildSafely(CreateSymbolNode(PlusIconPath, "+", 64f));

            PanelContainer midFrame = new PanelContainer
            {
                CustomMinimumSize = midFrameMin,
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            midFrame.AddThemeStyleboxOverride("panel", CreateSlotStyle(MidSlotThemePath, BookSliceLeft, BookSliceTop, BookSliceRight, BookSliceBottom, new Color(0.20f, 0.20f, 0.20f, 1f)));
            content.AddChildSafely(midFrame);

            _midHost = new Control { MouseFilter = MouseFilterEnum.Ignore };
            _midHost.SetAnchorsPreset(LayoutPreset.FullRect);
            midFrame.AddChildSafely(_midHost);

            _bookIconNode = new TextureRect
            {
                CustomMinimumSize = new Vector2(88f, 88f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _bookIconNode.SetAnchorsPreset(LayoutPreset.Center);
            _bookIconNode.Position = new Vector2(-44f, -44f);
            _bookTexture = ResourceLoader.Exists(BookIconPath) ? ResourceLoader.Load<Texture2D>(BookIconPath) : null;
            string bookHoverPath = ToHoverPath(BookIconPath);
            _bookHoverTexture = ResourceLoader.Exists(bookHoverPath) ? ResourceLoader.Load<Texture2D>(bookHoverPath) : _bookTexture;
            _bookIconNode.Texture = _bookTexture;
            _bookIconNode.Visible = false;
            _midHost.AddChildSafely(_bookIconNode);

            _bookLabelNode = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = MouseFilterEnum.Ignore,
                Text = string.Empty
            };
            SpirecraftTheme.ApplyBodyLabel(_bookLabelNode);
            _bookLabelNode.AddThemeFontSizeOverride("font_size", 18);
            _bookLabelNode.SetAnchorsPreset(LayoutPreset.FullRect);
            _bookLabelNode.OffsetLeft = 10f;
            _bookLabelNode.OffsetTop = 118f;
            _bookLabelNode.OffsetRight = -10f;
            _bookLabelNode.OffsetBottom = -10f;
            _bookLabelNode.Visible = false;
            _midHost.AddChildSafely(_bookLabelNode);
            BuildBookHoverUi();

            Control midClick = new Control { MouseFilter = MouseFilterEnum.Stop };
            midClick.SetAnchorsPreset(LayoutPreset.FullRect);
            midClick.MouseEntered += OnBookMouseEntered;
            midClick.MouseExited += OnBookMouseExited;
            midClick.GuiInput += OnMidFrameGuiInput;
            midFrame.AddChildSafely(midClick);

            content.AddChildSafely(CreateSymbolNode(ArrowIconPath, "→", 64f));

            PanelContainer rightFrame = new PanelContainer
            {
                CustomMinimumSize = rightFrameMin,
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            rightFrame.AddThemeStyleboxOverride("panel", CreateSlotStyle(RightSlotThemePath, PreviewSliceLeft, PreviewSliceTop, PreviewSliceRight, PreviewSliceBottom, new Color(0.22f, 0.22f, 0.22f, 1f)));
            content.AddChildSafely(rightFrame);

            _rightHost = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
            _rightHost.SetAnchorsPreset(LayoutPreset.FullRect);
            _rightHost.Resized += LayoutPreviewCards;
            rightFrame.AddChildSafely(_rightHost);

            Control rightClick = new Control { MouseFilter = MouseFilterEnum.Stop };
            rightClick.SetAnchorsPreset(LayoutPreset.FullRect);
            rightClick.GuiInput += OnRightFrameGuiInput;
            rightFrame.AddChildSafely(rightClick);
        }

        private void OnLeftFrameGuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
            {
                TaskHelper.RunSafely(PickCardAsync());
                AcceptEvent();
            }
        }

        private void OnMidFrameGuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton mb || mb.ButtonIndex != MouseButton.Left)
            {
                return;
            }

            if (mb.Pressed)
            {
                _bookMouseDown = true;
                UpdateBookIconVisual();
                TaskHelper.RunSafely(PickBookAsync());
                AcceptEvent();
                return;
            }

            _bookMouseDown = false;
            UpdateBookIconVisual();
        }

        private void OnRightFrameGuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton mb || mb.ButtonIndex != MouseButton.Left || !mb.Pressed)
            {
                return;
            }

            if (!CanForge())
            {
                return;
            }

            if (!_completion.Task.IsCompleted)
            {
                _completion.SetResult(new AnvilForgeChoiceResult(_selectedCard, _selectedBook, _selectedBookChoice));
            }

            CloseOverlay();
            AcceptEvent();
        }

        private async Task PickCardAsync()
        {
            if (_isPickingCard)
            {
                return;
            }

            _isPickingCard = true;
            CardSelectorPrefs prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1)
            {
                Cancelable = true,
                RequireManualConfirmation = true
            };

            Visible = false;
            bool didPick = false;
            try
            {
                CardModel pickedCard = (await CardSelectCmd.FromDeckGeneric(_owner, prefs, _ => true)).FirstOrDefault();
                if (pickedCard == null)
                {
                    return;
                }

                _selectedCard = pickedCard;
                RebuildPreviewModel();
                didPick = true;
            }
            finally
            {
                Visible = true;
                _isPickingCard = false;
            }

            if (!didPick || !IsInsideTree())
            {
                return;
            }

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            RefreshPreviewCards();
        }

        private async Task PickBookAsync()
        {
            if (_isPickingBook)
            {
                return;
            }

            List<EnchantedBookItem> books = EnchantedBookInventory.Slots.ToList();
            if (books.Count == 0)
            {
                return;
            }

            _isPickingBook = true;
            bool didPick = false;
            try
            {
                List<EnchantChoice> offers = new List<EnchantChoice>(books.Count);
                Dictionary<EnchantChoice, EnchantedBookItem> choiceToBook = new Dictionary<EnchantChoice, EnchantedBookItem>();
                foreach (EnchantedBookItem book in books)
                {
                    EnchantmentModel enchantment = EnchantedBookCatalog.CreateEnchantmentModel(book.Kind);
                    EnchantChoice choice = new EnchantChoice(enchantment, book.Level, 0);
                    offers.Add(choice);
                    choiceToBook[choice] = book;
                }

                EnchantChoice pickedChoice = await EnchantChoiceOverlay.PickAsync(offers, LapisCurrency.Amount);
                if (pickedChoice == null)
                {
                    return;
                }

                _selectedBookChoice = pickedChoice;
                _selectedBook = choiceToBook[pickedChoice];
                RefreshBookDisplay();
                RebuildPreviewModel();
                didPick = true;
            }
            finally
            {
                _isPickingBook = false;
            }

            if (!didPick || !IsInsideTree())
            {
                return;
            }

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            RefreshPreviewCards();
        }

        private bool CanForge()
        {
            return _selectedCard != null &&
                   _selectedBookChoice != null &&
                   _selectedBookChoice.Enchantment != null &&
                   _selectedBookChoice.Enchantment.CanEnchant(_selectedCard);
        }

        private void RebuildPreviewModel()
        {
            _previewCardModel = null;
            if (!CanForge())
            {
                return;
            }

            try
            {
                CardModel preview = _selectedCard.ToMutable();
                EnchantmentModel previewEnchantment = _selectedBookChoice.BuildPreviewEnchantment();
                preview.EnchantInternal(previewEnchantment, _selectedBookChoice.Amount);
                _previewCardModel = preview;
                return;
            }
            catch
            {
            }

            try
            {
                var serialized = _selectedCard.ToSerializable();
                CardModel preview = CardModel.FromSerializable(serialized);
                EnchantmentModel previewEnchantment = _selectedBookChoice.BuildPreviewEnchantment();
                preview.EnchantInternal(previewEnchantment, _selectedBookChoice.Amount);
                _previewCardModel = preview;
            }
            catch
            {
                _previewCardModel = null;
            }
        }

        private void RefreshBookDisplay()
        {
            if (_bookIconNode == null || _bookLabelNode == null)
            {
                return;
            }

            bool hasBook = _selectedBookChoice != null;
            _bookIconNode.Visible = hasBook;
            UpdateBookIconVisual();
            _bookLabelNode.Text = string.Empty;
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
            }

            if (_previewCardModel != null)
            {
                _rightPreview = BuildPreviewNode(_previewCardModel, _rightHost);
            }

            LayoutPreviewCards();
            CallDeferred(MethodName.LayoutPreviewCards);
        }

        private static NCard BuildPreviewNode(CardModel model, Control host)
        {
            NCard node = NCard.Create(model);
            if (node == null || host == null)
            {
                return null;
            }

            node.Model = model;
            node.Visibility = ModelVisibility.Visible;
            node.MouseFilter = MouseFilterEnum.Ignore;
            node.SetPretendCardCanBePlayed(true);
            node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            host.AddChildSafely(node);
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
            node.PivotOffset = cardSize * 0.5f;

            Vector2 center = hostSize * 0.5f;
            node.Position = new Vector2(Mathf.Floor(center.X + PreviewOffsetX), Mathf.Floor(center.Y + PreviewOffsetY));
        }

        private void Cancel()
        {
            if (!_completion.Task.IsCompleted)
            {
                _completion.SetResult(null);
            }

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

        private static Vector2 GetTargetCardHostSize()
        {
            return (NCard.defaultSize * TargetCardScale) + new Vector2(DisplaySlackPerSide * 2f, DisplaySlackPerSide * 2f);
        }

        private static Vector2 GetFrameSize(int left, int top, int right, int bottom, Vector2 hostSize)
        {
            return new Vector2(hostSize.X + left + right, hostSize.Y + top + bottom);
        }

        private static StyleBox CreateSlotStyle(string texturePath, int marginLeft, int marginTop, int marginRight, int marginBottom, Color fallbackBg)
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

        private static Control CreateSymbolNode(string texturePath, string fallbackText, float size)
        {
            if (!string.IsNullOrEmpty(texturePath) && ResourceLoader.Exists(texturePath))
            {
                Texture2D tex = ResourceLoader.Load<Texture2D>(texturePath);
                if (tex != null)
                {
                    return new TextureRect
                    {
                        Texture = tex,
                        CustomMinimumSize = new Vector2(size, size),
                        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                        SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                        SizeFlagsVertical = SizeFlags.ShrinkCenter,
                        MouseFilter = MouseFilterEnum.Ignore
                    };
                }
            }

            Label fallback = new Label
            {
                Text = fallbackText,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                CustomMinimumSize = new Vector2(size, size),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore
            };
            fallback.AddThemeFontSizeOverride("font_size", 40);
            fallback.AddThemeColorOverride("font_color", new Color(0.9f, 0.9f, 0.9f, 1f));
            return fallback;
        }

        private void OnBookMouseEntered()
        {
            _bookHovering = true;
            UpdateBookIconVisual();
            ShowSelectedBookHoverWithDelay();
        }

        private void OnBookMouseExited()
        {
            _bookHovering = false;
            _bookMouseDown = false;
            UpdateBookIconVisual();
            CancelPendingBookHover();
            HideBookHover();
        }

        private void UpdateBookIconVisual()
        {
            if (_bookIconNode == null || !_bookIconNode.Visible)
            {
                return;
            }

            bool useHover = _bookHovering && !_bookMouseDown && _bookHoverTexture != null;
            _bookIconNode.Texture = useHover ? _bookHoverTexture : _bookTexture;
        }

        private void BuildBookHoverUi()
        {
            _bookHoverLayer = new CanvasLayer
            {
                Name = "SpirecraftAnvilBookHoverLayer",
                Layer = 64
            };
            GetTree()?.Root?.AddChild(_bookHoverLayer);

            _bookHoverPanel = new PanelContainer
            {
                Name = "SpirecraftAnvilBookHover",
                Visible = false,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _bookHoverPanel.AddThemeStyleboxOverride("panel", CreateHoverPanelStyle());

            MarginContainer margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 5);
            margin.AddThemeConstantOverride("margin_top", 5);
            margin.AddThemeConstantOverride("margin_right", 5);
            margin.AddThemeConstantOverride("margin_bottom", 5);
            _bookHoverPanel.AddChild(margin);

            VBoxContainer box = new VBoxContainer();
            box.AddThemeConstantOverride("separation", 4);
            margin.AddChild(box);

            _bookHoverTitle = new Label
            {
                MouseFilter = MouseFilterEnum.Ignore,
                AutowrapMode = TextServer.AutowrapMode.Off
            };
            _bookHoverTitle.AddThemeColorOverride("font_color", Colors.White);
            _bookHoverTitle.AddThemeFontSizeOverride("font_size", 16);

            _bookHoverDesc = new Label
            {
                MouseFilter = MouseFilterEnum.Ignore,
                AutowrapMode = TextServer.AutowrapMode.Off
            };
            _bookHoverDesc.AddThemeColorOverride("font_color", Colors.WhiteSmoke);
            _bookHoverDesc.AddThemeFontSizeOverride("font_size", 14);

            box.AddChild(_bookHoverTitle);
            box.AddChild(_bookHoverDesc);
            _bookHoverLayer?.AddChild(_bookHoverPanel);
        }

        private async void ShowSelectedBookHoverWithDelay()
        {
            CancelPendingBookHover();
            if (_selectedBookChoice == null || _bookIconNode == null || !_bookIconNode.Visible)
            {
                return;
            }

            ulong requestId = _bookHoverRequestId;
            SceneTree tree = GetTree();
            if (tree == null)
            {
                return;
            }

            await ToSignal(tree.CreateTimer(HoverTipDelaySeconds), SceneTreeTimer.SignalName.Timeout);
            if (requestId != _bookHoverRequestId)
            {
                return;
            }

            if (!_bookHovering || _bookMouseDown || _selectedBookChoice == null)
            {
                return;
            }

            string title = EnchantedBookCatalog.GetRewardTitleText(_selectedBook.Kind, _selectedBook.Level);
            string desc = EnchantedBookCatalog.GetDescriptionOnlyText(_selectedBook.Kind, _selectedBook.Level);
            ShowBookHover(_bookIconNode, title, desc);
        }

        private void ShowBookHover(Control owner, string title, string description)
        {
            if (_bookHoverPanel == null || owner == null)
            {
                return;
            }

            _bookHoverOwner = owner;
            _bookHoverTitle.Text = title ?? string.Empty;
            bool hasDesc = !string.IsNullOrWhiteSpace(description);
            _bookHoverDesc.Visible = hasDesc;
            _bookHoverDesc.Text = hasDesc ? description : string.Empty;
            _bookHoverPanel.Visible = true;
            UpdateBookHoverPosition();
        }

        private void HideBookHover()
        {
            _bookHoverOwner = null;
            if (_bookHoverPanel != null)
            {
                _bookHoverPanel.Visible = false;
            }
        }

        private void CancelPendingBookHover()
        {
            _bookHoverRequestId++;
        }

        private void UpdateBookHoverPosition()
        {
            if (_bookHoverPanel == null || !_bookHoverPanel.Visible || _bookHoverOwner == null || !GodotObject.IsInstanceValid(_bookHoverOwner))
            {
                return;
            }

            Vector2 mouse = GetViewport().GetMousePosition();
            if (!_bookHoverOwner.GetGlobalRect().HasPoint(mouse))
            {
                HideBookHover();
                return;
            }

            Rect2 r = _bookHoverOwner.GetGlobalRect();
            Vector2 anchor = r.End + new Vector2(14f, 6f);
            _bookHoverPanel.ResetSize();
            Vector2 size = _bookHoverPanel.Size;
            Vector2 vp = GetViewportRect().Size;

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
            _bookHoverPanel.GlobalPosition = new Vector2(x, y);
        }

        private static StyleBox CreateHoverPanelStyle()
        {
            return SpirecraftTheme.CreateBackpackHoverTipStyle();
        }

        private static string ToHoverPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            return path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                ? path[..^4] + "_hover.png"
                : path + "_hover";
        }
    }
}

