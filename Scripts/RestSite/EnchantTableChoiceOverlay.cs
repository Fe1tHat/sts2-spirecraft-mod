using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.UI;
using FeltHat.Spirecraft.Scripts.Presentation.UI.Hover;
using FeltHat.Spirecraft.Scripts.Presentation.UI.Overlays;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    public sealed class EnchantTableChoiceResult
    {
        public CardModel Card { get; }
        public EnchantChoice Choice { get; }

        public EnchantTableChoiceResult(CardModel card, EnchantChoice choice)
        {
            Card = card;
            Choice = choice;
        }
    }

    public partial class EnchantTableChoiceOverlay : Control, IOverlayScreen, IScreenContext
    {
        private const string LapisIconPath = "res://Assets/Images/UI/Topbar/lapis_lazuli.png";
        private const string LapisIconLegacyPath = "res://images/ui/topbar/lapis_lazuli.png";
        private const string ThemeBasePath = "res://Assets/Images/UI/Theme/enchant_overlay/";
        private const string ThemeBaseLegacyPath = "res://images/ui/theme/enchant_overlay/";
        private const string CardSlotThemePath = ThemeBasePath + "card_slot_frame.png";
        private const string CardSlotThemeLegacyPath = ThemeBaseLegacyPath + "card_slot_frame.png";
        private const string LapisSlotThemePath = ThemeBasePath + "lapis_slot_frame.png";
        private const string LapisSlotThemeLegacyPath = ThemeBaseLegacyPath + "lapis_slot_frame.png";
        private const string OptionSlotThemePath = ThemeBasePath + "option_slot_frame.png";
        private const string OptionSlotThemeLegacyPath = ThemeBaseLegacyPath + "option_slot_frame.png";
        private const string OptionSlotDisabledThemePath = ThemeBasePath + "option_slot_frame_disabled.png";
        private const string OptionSlotDisabledThemeLegacyPath = ThemeBaseLegacyPath + "option_slot_frame_disabled.png";

        // 九宫格切片参数。
        private const int CardSliceLeft = 7;
        private const int CardSliceTop = 7;
        private const int CardSliceRight = 7;
        private const int CardSliceBottom = 7;
        private const int LapisSliceLeft = 2;
        private const int LapisSliceTop = 2;
        private const int LapisSliceRight = 2;
        private const int LapisSliceBottom = 2;
        private const int OptionSliceLeft = 6;
        private const int OptionSliceTop = 6;
        private const int OptionSliceRight = 6;
        private const int OptionSliceBottom = 6;
        // 与祛魔界面一致的卡牌展示缩放策略。
        private const float TargetCardScale = 0.94f;
        private const float DisplaySlackPerSide = 10f;
        private const float LapisFrameSize = 70f;
        private const float PreviewOffsetX = -10f;
        private const float PreviewOffsetY = -10f;
        private const double HoverTipDelaySeconds = 0.50;

        private readonly Player _owner;
        private readonly int _lapisAmount;
        private readonly TaskCompletionSource<EnchantTableChoiceResult> _completion = new();

        private CardModel _selectedCard;
        private List<EnchantChoice> _choices = new();
        private bool _isPickingCard;

        private PanelContainer _cardSlotFrame;
        private Control _cardSlotHost;
        private VBoxContainer _choiceList;
        private CenterContainer _centerRoot;
        private TextureRect _lapisIconNode;
        private Texture2D _lapisTexture;
        private Texture2D _lapisHoverTexture;
        private bool _lapisMouseDown;
        private NCard _previewCardNode;
        private readonly Dictionary<Button, EnchantmentModel> _buttonHoverModels = new();
        private readonly Button[] _optionButtons = new Button[3];
        private readonly PanelContainer[] _optionFrames = new PanelContainer[3];
        private ulong _lapisHoverRequestId;
        private HoverTipPresenter _lapisHoverPresenter;
        private bool _reopenMapOnClose;

        public NetScreenType ScreenType => NetScreenType.CardSelection;
        public bool UseSharedBackstop => true;
        public Control DefaultFocusedControl => null;

        private EnchantTableChoiceOverlay(Player owner, int lapisAmount)
        {
            _owner = owner;
            _lapisAmount = lapisAmount;
        }

        public static async Task<EnchantTableChoiceResult> PickAsync(Player owner, int lapisAmount)
        {
            LapisBackpackWidget backpack = BackpackUiLocator.Find();
            backpack?.PushTemporaryHide();

            try
            {
                bool wasMapOpen = BaseOverlayController.CloseMapIfOpen();

                EnchantTableChoiceOverlay overlay = new EnchantTableChoiceOverlay(owner, lapisAmount);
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
            UiLog($"Overlay.Ready lapis={_lapisAmount}");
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
            Viewport viewport = GetViewport();
            if (viewport != null)
            {
                viewport.SizeChanged -= OnViewportSizeChanged;
            }

            if (_previewCardNode != null && GodotObject.IsInstanceValid(_previewCardNode))
            {
                _previewCardNode.QueueFreeSafely();
            }

            _lapisHoverPresenter?.Dispose();
            _lapisHoverPresenter = null;
        }

        public override void _Process(double delta)
        {
            UpdateLapisHoverPosition();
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

            PanelContainer panel = new PanelContainer
            {
                CustomMinimumSize = new Vector2(1080f, 0f),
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
                Text = "附魔",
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

            Vector2 targetCardHostSize = GetTargetCardHostSize();
            Vector2 cardFrameMinSize = GetCardFrameMinSize(targetCardHostSize);

            VBoxContainer left = new VBoxContainer
            {
                CustomMinimumSize = new Vector2(cardFrameMinSize.X, 0f),
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                SizeFlagsVertical = SizeFlags.ExpandFill,
                Alignment = BoxContainer.AlignmentMode.Center
            };
            left.AddThemeConstantOverride("separation", 0);
            content.AddChildSafely(left);

            _cardSlotFrame = new PanelContainer
            {
                CustomMinimumSize = cardFrameMinSize,
                SizeFlagsHorizontal = SizeFlags.Fill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            _cardSlotFrame.AddThemeStyleboxOverride("panel", CreateCardSlotStyle());
            left.AddChildSafely(_cardSlotFrame);

            _cardSlotHost = new Control
            {
                MouseFilter = MouseFilterEnum.Ignore,
                ClipContents = true
            };
            _cardSlotHost.SetAnchorsPreset(LayoutPreset.FullRect);
            _cardSlotHost.Resized += LayoutPreviewCardNode;
            _cardSlotFrame.AddChildSafely(_cardSlotHost);

            Control clickLayer = new Control
            {
                MouseFilter = MouseFilterEnum.Stop
            };
            clickLayer.SetAnchorsPreset(LayoutPreset.FullRect);
            clickLayer.GuiInput += OnCardSlotGuiInput;
            _cardSlotFrame.AddChildSafely(clickLayer);

            VBoxContainer mid = new VBoxContainer
            {
                CustomMinimumSize = new Vector2(LapisFrameSize, 0f),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ExpandFill,
                Alignment = BoxContainer.AlignmentMode.Center
            };
            content.AddChildSafely(mid);

            PanelContainer lapisFrame = new PanelContainer
            {
                CustomMinimumSize = new Vector2(LapisFrameSize, LapisFrameSize),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            lapisFrame.AddThemeStyleboxOverride("panel", CreateLapisSlotStyle());
            mid.AddChildSafely(lapisFrame);

            Control lapisHost = new Control
            {
                MouseFilter = MouseFilterEnum.Pass
            };
            lapisHost.SetAnchorsPreset(LayoutPreset.FullRect);
            lapisFrame.AddChildSafely(lapisHost);

            _lapisIconNode = new TextureRect
            {
                CustomMinimumSize = new Vector2(66f, 66f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Stop
            };
            _lapisTexture = TryLoadTexture(LapisIconPath, LapisIconLegacyPath);
            string lapisHoverPath = ToHoverPath(LapisIconPath);
            string lapisHoverLegacyPath = ToHoverPath(LapisIconLegacyPath);
            _lapisHoverTexture = TryLoadTexture(lapisHoverPath, lapisHoverLegacyPath) ?? _lapisTexture;
            _lapisIconNode.Texture = _lapisTexture;
            _lapisIconNode.Position = new Vector2(2f, 2f);
            _lapisIconNode.MouseEntered += OnLapisMouseEntered;
            _lapisIconNode.MouseExited += OnLapisMouseExited;
            _lapisIconNode.GuiInput += OnLapisGuiInput;
            lapisHost.AddChildSafely(_lapisIconNode);

            Label lapisCountBadge = new Label
            {
                Text = _lapisAmount.ToString(),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore
            };
            SpirecraftTheme.ApplyBodyLabel(lapisCountBadge);
            lapisCountBadge.AddThemeColorOverride("font_color", Colors.White);
            lapisCountBadge.AddThemeFontSizeOverride("font_size", 26);
            lapisCountBadge.SetAnchorsPreset(LayoutPreset.BottomRight);
            lapisCountBadge.OffsetLeft = -30f;
            lapisCountBadge.OffsetTop = -33f;
            lapisCountBadge.OffsetRight = -2f;
            lapisCountBadge.OffsetBottom = -7f;
            _lapisIconNode.AddChildSafely(lapisCountBadge);

            BuildLapisHoverUi();

            VBoxContainer right = new VBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ExpandFill,
                Alignment = BoxContainer.AlignmentMode.Center
            };
            right.AddThemeConstantOverride("separation", 10);
            content.AddChildSafely(right);

            _choiceList = new VBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            _choiceList.AddThemeConstantOverride("separation", 10);
            right.AddChildSafely(_choiceList);

            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                PanelContainer optionFrame = new PanelContainer
                {
                    CustomMinimumSize = new Vector2(0f, 126f),
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    SizeFlagsVertical = SizeFlags.ShrinkBegin
                };
                optionFrame.AddThemeStyleboxOverride("panel", CreateOptionSlotStyle());

                MarginContainer optionMargin = new MarginContainer();
                optionMargin.AddThemeConstantOverride("margin_left", 8);
                optionMargin.AddThemeConstantOverride("margin_top", 6);
                optionMargin.AddThemeConstantOverride("margin_right", 8);
                optionMargin.AddThemeConstantOverride("margin_bottom", 6);
                optionFrame.AddChildSafely(optionMargin);

                Button button = new Button
                {
                    Text = string.Empty,
                    Alignment = HorizontalAlignment.Left,
                    AutowrapMode = TextServer.AutowrapMode.Off,
                    CustomMinimumSize = new Vector2(0f, 112f),
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    SizeFlagsVertical = SizeFlags.ShrinkBegin,
                    ClipText = true,
                    Disabled = true
                };
                SpirecraftTheme.ApplyChoiceButton(button);
                button.AddThemeFontSizeOverride("font_size", 20);
                ApplyOptionTextOnlyButtonStyle(button);
                button.Connect(BaseButton.SignalName.ButtonUp, Callable.From(() => Select(slot)));
                optionMargin.AddChildSafely(button);
                _choiceList.AddChildSafely(optionFrame);

                _optionFrames[slot] = optionFrame;
                _optionButtons[slot] = button;
            }

            RefreshSelectedCardUi();
            RebuildChoiceButtons();
        }

        private static StyleBox CreateCardSlotStyle()
        {
            return CreateNinePatchOrFallback(
                CardSlotThemePath,
                CardSlotThemeLegacyPath,
                CardSliceLeft,
                CardSliceTop,
                CardSliceRight,
                CardSliceBottom,
                new Color(0.22f, 0.22f, 0.22f, 1f));
        }

        private static StyleBox CreateLapisSlotStyle()
        {
            return CreateNinePatchOrFallback(
                LapisSlotThemePath,
                LapisSlotThemeLegacyPath,
                LapisSliceLeft,
                LapisSliceTop,
                LapisSliceRight,
                LapisSliceBottom,
                new Color(0.30f, 0.30f, 0.30f, 1f));
        }

        private static StyleBox CreateOptionSlotStyle()
        {
            return CreateNinePatchOrFallback(
                OptionSlotThemePath,
                OptionSlotThemeLegacyPath,
                OptionSliceLeft,
                OptionSliceTop,
                OptionSliceRight,
                OptionSliceBottom,
                new Color(0.30f, 0.30f, 0.30f, 1f));
        }

        private static StyleBox CreateOptionSlotUnavailableStyle()
        {
            return CreateNinePatchOrFallback(
                OptionSlotDisabledThemePath,
                OptionSlotDisabledThemeLegacyPath,
                OptionSliceLeft,
                OptionSliceTop,
                OptionSliceRight,
                OptionSliceBottom,
                new Color(0.22f, 0.22f, 0.22f, 1f));
        }

        private static StyleBox CreateNinePatchOrFallback(
            string texturePath,
            string legacyTexturePath,
            int marginLeft,
            int marginTop,
            int marginRight,
            int marginBottom,
            Color fallbackBg)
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

        private static void ApplyOptionTextOnlyButtonStyle(Button button)
        {
            if (button == null)
            {
                return;
            }

            button.Flat = true;
            button.AddThemeStyleboxOverride("normal", CreateTransparentButtonStyle());
            button.AddThemeStyleboxOverride("hover", CreateTransparentButtonStyle());
            button.AddThemeStyleboxOverride("pressed", CreateTransparentButtonStyle());
            button.AddThemeStyleboxOverride("focus", CreateTransparentButtonStyle());
            button.AddThemeStyleboxOverride("disabled", CreateTransparentButtonStyle());
        }

        private static StyleBoxFlat CreateTransparentButtonStyle()
        {
            return new StyleBoxFlat
            {
                BgColor = new Color(0f, 0f, 0f, 0f),
                BorderWidthLeft = 0,
                BorderWidthTop = 0,
                BorderWidthRight = 0,
                BorderWidthBottom = 0,
                ContentMarginLeft = 2f,
                ContentMarginTop = 2f,
                ContentMarginRight = 2f,
                ContentMarginBottom = 2f
            };
        }

        private void OnCardSlotGuiInput(InputEvent e)
        {
            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
            {
                UiLog("CardSlot clicked -> start pick");
                TaskHelper.RunSafely(PickCardAsync());
                AcceptEvent();
            }
        }

        private async Task PickCardAsync()
        {
            if (_isPickingCard)
            {
                UiLog("PickCard skipped: already picking");
                return;
            }

            _isPickingCard = true;
            Visible = false;
            bool picked = false;

            try
            {
                CardSelectorPrefs prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1)
                {
                    Cancelable = true,
                    RequireManualConfirmation = true
                };

                List<EnchantmentModel> fullPool = EnchantChoicePool.CreateFullPool();
                CardModel card = (await CardSelectCmd.FromDeckGeneric(
                    _owner,
                    prefs,
                    c => fullPool.Any(enchantment => enchantment.CanEnchant(c))))
                    .FirstOrDefault();

                if (card == null)
                {
                    UiLog("PickCard canceled or no card selected");
                    return;
                }

                _selectedCard = card;
                _choices = EnchantChoicePool.GetOrCreateChoicesForCard(_owner, card);
                UiLog($"PickCard selected={_selectedCard?.Id.Entry} choices={_choices.Count}");
                picked = true;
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

            try
            {
                RefreshSelectedCardUi();
                UiLog("RefreshSelectedCardUi done");
            }
            catch (Exception ex)
            {
                UiLog($"RefreshSelectedCardUi faulted: {ex.GetType().Name} {ex.Message}");
            }

            try
            {
                RebuildChoiceButtons();
                UiLog("RebuildChoiceButtons done");
            }
            catch (Exception ex)
            {
                UiLog($"RebuildChoiceButtons faulted: {ex.GetType().Name} {ex.Message}");
            }
        }

        private void RefreshSelectedCardUi()
        {
            if (_previewCardNode != null && GodotObject.IsInstanceValid(_previewCardNode))
            {
                _previewCardNode.QueueFreeSafely();
                _previewCardNode = null;
            }

            if (_selectedCard == null)
            {
                return;
            }

            _previewCardNode = NCard.Create(_selectedCard);
            if (_previewCardNode == null)
            {
                UiLog("RefreshSelectedCardUi: NCard.Create returned null");
                return;
            }
            _previewCardNode = CardPreviewPresenter.BuildPreviewNode(_selectedCard, _cardSlotHost);
            LayoutPreviewCardNode();
            CallDeferred(MethodName.LayoutPreviewCardNode);
        }

        private void LayoutPreviewCardNode()
        {
            if (_previewCardNode == null || !GodotObject.IsInstanceValid(_previewCardNode))
            {
                return;
            }

            Vector2 hostSize = _cardSlotHost.Size;
            if (hostSize.X <= 0f || hostSize.Y <= 0f)
            {
                return;
            }

            CardPreviewPresenter.LayoutCentered(
                _previewCardNode,
                _cardSlotHost,
                TargetCardScale,
                new Vector2(PreviewOffsetX, PreviewOffsetY));
            Vector2 cardSize = _previewCardNode.Size.X > 0f && _previewCardNode.Size.Y > 0f ? _previewCardNode.Size : NCard.defaultSize;
            Vector2 scaled = cardSize * _previewCardNode.Scale;
            Rect2 hostRect = _cardSlotHost.GetGlobalRect();
            UiLog($"LayoutCard host={hostRect.Position}/{hostRect.Size} cardBase={cardSize} scale={_previewCardNode.Scale.X:F3} final={scaled} localPos(center)={_previewCardNode.Position} pivot={_previewCardNode.PivotOffset} globalPos={_previewCardNode.GlobalPosition} topLevel={_previewCardNode.TopLevel}");
        }

        private static Vector2 GetTargetCardHostSize()
        {
            return (NCard.defaultSize * TargetCardScale) + new Vector2(DisplaySlackPerSide * 2f, DisplaySlackPerSide * 2f);
        }

        private static Vector2 GetCardFrameMinSize(Vector2 targetCardHostSize)
        {
            return new Vector2(
                targetCardHostSize.X + CardSliceLeft + CardSliceRight,
                targetCardHostSize.Y + CardSliceTop + CardSliceBottom);
        }

        private void RebuildChoiceButtons()
        {
            UiLog($"RebuildChoiceButtons begin selected={_selectedCard?.Id.Entry ?? "null"} choices={_choices?.Count ?? 0}");
            if (_selectedCard == null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Button button = _optionButtons[i];
                    if (button == null)
                    {
                        continue;
                    }

                    SetOptionFrameState(i, available: false);
                    button.Text = string.Empty;
                    button.Icon = null;
                    button.Disabled = true;
                    button.TooltipText = string.Empty;
                    button.MouseEntered -= OnOptionMouseEntered;
                    button.MouseExited -= OnOptionMouseExited;
                    _buttonHoverModels.Remove(button);
                }
                return;
            }

            if (_choices == null || _choices.Count == 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    Button button = _optionButtons[i];
                    if (button == null)
                    {
                        continue;
                    }

                    SetOptionFrameState(i, available: false);
                    button.Text = string.Empty;
                    button.Icon = null;
                    button.Disabled = true;
                    button.TooltipText = string.Empty;
                    button.MouseEntered -= OnOptionMouseEntered;
                    button.MouseExited -= OnOptionMouseExited;
                    _buttonHoverModels.Remove(button);
                }
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                Button button = _optionButtons[i];
                if (button == null)
                {
                    continue;
                }

                if (i >= _choices.Count)
                {
                    SetOptionFrameState(i, available: false);
                    button.Text = string.Empty;
                    button.Icon = null;
                    button.Disabled = true;
                    button.TooltipText = string.Empty;
                    button.MouseEntered -= OnOptionMouseEntered;
                    button.MouseExited -= OnOptionMouseExited;
                    _buttonHoverModels.Remove(button);
                    continue;
                }

                EnchantChoice choice = _choices[i];
                EnchantmentModel previewEnchantment = choice.BuildPreviewEnchantment();
                string titleText;
                try
                {
                    titleText = previewEnchantment.Title.GetFormattedText();
                }
                catch (Exception ex)
                {
                    UiLog($"ChoiceFrame[{i}] title format faulted: {ex.GetType().Name} {ex.Message}");
                    titleText = previewEnchantment?.GetType().Name ?? "未知附魔";
                }
                bool affordable = _lapisAmount >= choice.Cost;
                string levelText = ToRomanNumeral(choice.Amount > 0 ? choice.Amount : 1);
                button.Text = $"{titleText}{levelText} 消耗青金石{choice.Cost}";
                button.Icon = previewEnchantment.Icon;
                button.ExpandIcon = true;
                button.IconAlignment = HorizontalAlignment.Left;
                button.Disabled = !affordable;
                button.TooltipText = string.Empty;
                SetOptionFrameState(i, affordable);
                _buttonHoverModels[button] = previewEnchantment;
                button.MouseEntered -= OnOptionMouseEntered;
                button.MouseExited -= OnOptionMouseExited;
                button.MouseEntered += OnOptionMouseEntered;
                button.MouseExited += OnOptionMouseExited;
                UiLog($"ChoiceFrame[{i}] cost={choice.Cost} affordable={affordable} frameMin={_optionFrames[i].CustomMinimumSize} buttonMin={button.CustomMinimumSize}");
            }
        }

        private void SetOptionFrameState(int index, bool available)
        {
            if (index < 0 || index >= _optionFrames.Length)
            {
                return;
            }

            PanelContainer frame = _optionFrames[index];
            if (frame == null)
            {
                return;
            }

            frame.AddThemeStyleboxOverride("panel", available ? CreateOptionSlotStyle() : CreateOptionSlotUnavailableStyle());
        }

        private static string ToRomanNumeral(int value)
        {
            return value switch
            {
                1 => "Ⅰ",
                2 => "Ⅱ",
                3 => "Ⅲ",
                4 => "Ⅳ",
                5 => "Ⅴ",
                6 => "Ⅵ",
                7 => "Ⅶ",
                8 => "Ⅷ",
                9 => "Ⅸ",
                10 => "Ⅹ",
                _ => value > 0 ? value.ToString() : "Ⅰ"
            };
        }

        private void OnViewportSizeChanged()
        {
            ApplyViewportBounds();
        }

        private void ApplyViewportBounds()
        {
            BaseOverlayController.ApplyViewportBounds(this, _centerRoot);
        }

        private static void ShowChoiceHoverTips(Control owner, EnchantmentModel previewEnchantment)
        {
            NHoverTipSet.CreateAndShow(owner, previewEnchantment.HoverTips, HoverTip.GetHoverTipAlignment(owner));
        }

        private void OnLapisMouseEntered()
        {
            if (_lapisIconNode != null && _lapisHoverTexture != null && !_lapisMouseDown)
            {
                _lapisIconNode.Texture = _lapisHoverTexture;
            }

            RequestLapisHover(_lapisIconNode, "青金石", $"当前数量：{_lapisAmount}");
        }

        private void OnLapisMouseExited()
        {
            if (_lapisIconNode != null)
            {
                _lapisIconNode.Texture = _lapisTexture;
            }

            CancelPendingLapisHover();
            HideLapisHover(_lapisIconNode);
        }

        private void OnLapisGuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton mb || mb.ButtonIndex != MouseButton.Left)
            {
                return;
            }

            if (mb.Pressed)
            {
                _lapisMouseDown = true;
                if (_lapisIconNode != null)
                {
                    _lapisIconNode.Texture = _lapisTexture;
                }
                return;
            }

            _lapisMouseDown = false;
            if (_lapisIconNode == null)
            {
                return;
            }

            bool hovering = _lapisIconNode.GetGlobalRect().HasPoint(GetViewport().GetMousePosition());
            _lapisIconNode.Texture = hovering && _lapisHoverTexture != null ? _lapisHoverTexture : _lapisTexture;
        }

        private void BuildLapisHoverUi()
        {
            _lapisHoverPresenter?.Dispose();
            _lapisHoverPresenter = new HoverTipPresenter(
                this,
                "SpirecraftEnchantHoverLayer",
                64,
                "SpirecraftEnchantLapisHover",
                SpirecraftTheme.CreateBackpackHoverTipStyle(),
                Colors.White,
                16,
                Colors.WhiteSmoke,
                14);
        }

        private void RequestLapisHover(Control owner, string title, string description)
        {
            CancelPendingLapisHover();
            if (owner == null || !GodotObject.IsInstanceValid(owner))
            {
                return;
            }

            _lapisHoverPresenter?.Request(owner, title, description, HoverTipDelaySeconds, suppress: false);
        }

        private void HideLapisHover(Control owner)
        {
            if (owner == null)
            {
                return;
            }
            _lapisHoverPresenter?.Hide(owner);
        }

        private void CancelPendingLapisHover()
        {
            _lapisHoverRequestId++;
            _lapisHoverPresenter?.CancelPending();
        }

        private void UpdateLapisHoverPosition()
        {
            _lapisHoverPresenter?.UpdatePosition();
        }

        private static string ToHoverPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            return path.EndsWith(".png") ? path.Replace(".png", "_hover.png") : path + "_hover";
        }

        private static void HideChoiceHoverTips(Control owner)
        {
            NHoverTipSet.Remove(owner);
        }

        private void OnOptionMouseEntered()
        {
            if (GetViewport()?.GuiGetHoveredControl() is not Control hovered)
            {
                return;
            }

            if (hovered is not Button hoveredButton)
            {
                return;
            }

            if (!_buttonHoverModels.TryGetValue(hoveredButton, out EnchantmentModel model))
            {
                return;
            }

            ShowChoiceHoverTips(hovered, model);
        }

        private void OnOptionMouseExited()
        {
            foreach (Button button in _optionButtons)
            {
                if (button != null)
                {
                    HideChoiceHoverTips(button);
                }
            }
        }

        private void Select(int index)
        {
            if (_selectedCard == null || _choices == null || index < 0 || index >= _choices.Count)
            {
                return;
            }

            if (!_completion.Task.IsCompleted)
            {
                _completion.SetResult(new EnchantTableChoiceResult(_selectedCard, _choices[index]));
            }

            CloseOverlay();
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

        private static void UiLog(string msg)
        {
            _ = msg;
        }
    }
}

