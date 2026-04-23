using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Presentation.UI.Hover;
using FeltHat.Spirecraft.Scripts.Presentation.UI.Overlays;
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
        private const string ThemeBasePath = "res://Assets/Images/UI/Theme/anvil_overlay/";
        private const string ThemeBaseLegacyPath = "res://images/ui/theme/anvil_overlay/";
        private const string LeftSlotThemePath = ThemeBasePath + "card_slot_frame.png";
        private const string LeftSlotThemeLegacyPath = ThemeBaseLegacyPath + "card_slot_frame.png";
        private const string MidSlotThemePath = ThemeBasePath + "book_slot_frame.png";
        private const string MidSlotThemeLegacyPath = ThemeBaseLegacyPath + "book_slot_frame.png";
        private const string RightSlotThemePath = ThemeBasePath + "preview_slot_frame.png";
        private const string RightSlotThemeLegacyPath = ThemeBaseLegacyPath + "preview_slot_frame.png";
        private const string PlusIconPath = ThemeBasePath + "plus_icon.png";
        private const string PlusIconLegacyPath = ThemeBaseLegacyPath + "plus_icon.png";
        private const string ArrowIconPath = "res://Assets/Images/UI/Theme/grindstone_overlay/left_to_right_arrow.png";
        private const string ArrowIconLegacyPath = "res://images/ui/theme/grindstone_overlay/left_to_right_arrow.png";
        private const string BookIconPath = "res://Assets/Images/UI/Topbar/enchanted_book.png";
        private const string BookIconLegacyPath = "res://images/ui/topbar/enchanted_book.png";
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
        private HoverTipPresenter _bookHoverPresenter;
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
                bool wasMapOpen = BaseOverlayController.CloseMapIfOpen();

                AnvilForgeChoiceOverlay overlay = new AnvilForgeChoiceOverlay(owner);
                overlay._reopenMapOnClose = wasMapOpen;
                BaseOverlayController.PushOverlay(overlay);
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
            Viewport viewport = GetViewport();
            if (viewport != null)
            {
                viewport.SizeChanged += OnViewportSizeChanged;
            }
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

            Viewport viewport = GetViewport();
            if (viewport != null)
            {
                viewport.SizeChanged -= OnViewportSizeChanged;
            }

            _bookHoverPresenter?.Dispose();
            _bookHoverPresenter = null;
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
            leftFrame.AddThemeStyleboxOverride("panel", CreateSlotStyle(LeftSlotThemePath, LeftSlotThemeLegacyPath, CardSliceLeft, CardSliceTop, CardSliceRight, CardSliceBottom, new Color(0.22f, 0.22f, 0.22f, 1f)));
            content.AddChildSafely(leftFrame);

            _leftHost = new Control { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
            _leftHost.SetAnchorsPreset(LayoutPreset.FullRect);
            _leftHost.Resized += LayoutPreviewCards;
            leftFrame.AddChildSafely(_leftHost);

            Control leftClick = new Control { MouseFilter = MouseFilterEnum.Stop };
            leftClick.SetAnchorsPreset(LayoutPreset.FullRect);
            leftClick.GuiInput += OnLeftFrameGuiInput;
            leftFrame.AddChildSafely(leftClick);

            content.AddChildSafely(CreateSymbolNode(PlusIconPath, PlusIconLegacyPath, "+", 64f));

            PanelContainer midFrame = new PanelContainer
            {
                CustomMinimumSize = midFrameMin,
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            midFrame.AddThemeStyleboxOverride("panel", CreateSlotStyle(MidSlotThemePath, MidSlotThemeLegacyPath, BookSliceLeft, BookSliceTop, BookSliceRight, BookSliceBottom, new Color(0.20f, 0.20f, 0.20f, 1f)));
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
            _bookTexture = TryLoadTexture(BookIconPath, BookIconLegacyPath);
            string bookHoverPath = ToHoverPath(BookIconPath);
            string bookHoverLegacyPath = ToHoverPath(BookIconLegacyPath);
            _bookHoverTexture = TryLoadTexture(bookHoverPath, bookHoverLegacyPath) ?? _bookTexture;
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

            content.AddChildSafely(CreateSymbolNode(ArrowIconPath, ArrowIconLegacyPath, "→", 64f));

            PanelContainer rightFrame = new PanelContainer
            {
                CustomMinimumSize = rightFrameMin,
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            rightFrame.AddThemeStyleboxOverride("panel", CreateSlotStyle(RightSlotThemePath, RightSlotThemeLegacyPath, PreviewSliceLeft, PreviewSliceTop, PreviewSliceRight, PreviewSliceBottom, new Color(0.22f, 0.22f, 0.22f, 1f)));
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
            CardPreviewPresenter.FreePreviewNode(ref _leftPreview);
            CardPreviewPresenter.FreePreviewNode(ref _rightPreview);

            if (_selectedCard != null)
            {
                _leftPreview = CardPreviewPresenter.BuildPreviewNode(_selectedCard, _leftHost);
            }

            if (_previewCardModel != null)
            {
                _rightPreview = CardPreviewPresenter.BuildPreviewNode(_previewCardModel, _rightHost);
            }

            LayoutPreviewCards();
            CallDeferred(MethodName.LayoutPreviewCards);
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

            CardPreviewPresenter.LayoutCentered(
                node,
                host,
                TargetCardScale,
                new Vector2(PreviewOffsetX, PreviewOffsetY));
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
            BaseOverlayController.ReopenMapIfNeeded(_reopenMapOnClose);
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
            BaseOverlayController.CloseOverlay(this);
        }

        private void ApplyViewportBounds()
        {
            BaseOverlayController.ApplyViewportBounds(this, _centerRoot);
        }

        private static Vector2 GetTargetCardHostSize()
        {
            return (NCard.defaultSize * TargetCardScale) + new Vector2(DisplaySlackPerSide * 2f, DisplaySlackPerSide * 2f);
        }

        private static Vector2 GetFrameSize(int left, int top, int right, int bottom, Vector2 hostSize)
        {
            return new Vector2(hostSize.X + left + right, hostSize.Y + top + bottom);
        }

        private static StyleBox CreateSlotStyle(string texturePath, string legacyTexturePath, int marginLeft, int marginTop, int marginRight, int marginBottom, Color fallbackBg)
        {
            Texture2D tex = TryLoadTexture(texturePath, legacyTexturePath);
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

        private static Control CreateSymbolNode(string texturePath, string legacyTexturePath, string fallbackText, float size)
        {
            Texture2D tex = TryLoadTexture(texturePath, legacyTexturePath);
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

        private static Texture2D TryLoadTexture(params string[] paths)
        {
            if (paths == null)
            {
                return null;
            }

            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !ResourceLoader.Exists(path))
                {
                    continue;
                }

                Texture2D tex = ResourceLoader.Load<Texture2D>(path);
                if (tex != null)
                {
                    return tex;
                }
            }

            return null;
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
            _bookHoverPresenter?.Dispose();
            _bookHoverPresenter = new HoverTipPresenter(
                this,
                "SpirecraftAnvilBookHoverLayer",
                64,
                "SpirecraftAnvilBookHover",
                CreateHoverPanelStyle(),
                Colors.White,
                16,
                Colors.WhiteSmoke,
                14);
        }

        private void ShowSelectedBookHoverWithDelay()
        {
            CancelPendingBookHover();
            if (_selectedBookChoice == null || _bookIconNode == null || !_bookIconNode.Visible)
            {
                return;
            }

            string title = EnchantedBookCatalog.GetRewardTitleText(_selectedBook.Kind, _selectedBook.Level);
            string desc = EnchantedBookCatalog.GetDescriptionOnlyText(_selectedBook.Kind, _selectedBook.Level);
            _bookHoverPresenter?.Request(_bookIconNode, title, desc, HoverTipDelaySeconds, suppress: _bookMouseDown);
        }

        private void ShowBookHover(Control owner, string title, string description)
        {
            _bookHoverPresenter?.ShowNow(owner, title, description);
        }

        private void HideBookHover()
        {
            _bookHoverPresenter?.Hide();
        }

        private void CancelPendingBookHover()
        {
            _bookHoverPresenter?.CancelPending();
        }

        private void UpdateBookHoverPosition()
        {
            _bookHoverPresenter?.UpdatePosition(suppress: _bookMouseDown || !_bookHovering);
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

        private void OnViewportSizeChanged()
        {
            ApplyViewportBounds();
        }
    }
}

