using System.Linq;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.Currency;
using FeltHat.Spirecraft.Scripts.Rewards;
using FeltHat.Spirecraft.Scripts.RestSite;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Entities.Multiplayer;

namespace FeltHat.Spirecraft.Scripts.UI
{
    public partial class LapisBackpackWidget : Control
    {
        private const string BackpackIconPath = "res://images/ui/topbar/backpack.png";
        private const string LapisIconPath = "res://images/ui/topbar/lapis_lazuli.png";
        private const string EnchantButtonIconPath = "res://images/ui/topbar/enchantment_table.png";
        private const string AnvilButtonIconPath = "res://images/ui/topbar/anvil.png";
        private const string GrindstoneButtonIconPath = "res://images/ui/topbar/grindstone.png";
        private const string EnchantedBookIconPath = "res://images/ui/topbar/enchanted_book.png";
        private const string DiscardButtonNormalPath = "res://images/ui/theme/backpack_discard/button_normal.png";
        private const string DiscardButtonHoverPath = "res://images/ui/theme/backpack_discard/button_hover.png";
        private const string DiscardButtonPressedPath = "res://images/ui/theme/backpack_discard/button_pressed.png";
        private const double HoverTipDelaySeconds = 1.00;
        private TextureButton _toggleButton;
        private Texture2D _toggleTexture;
        private Texture2D _toggleHoverTexture;
        private bool _toggleMouseDown;
        private PanelContainer _panel;
        private TextureRect _lapisIcon;
        private Texture2D _lapisTexture;
        private Texture2D _lapisHoverTexture;
        private bool _lapisMouseDown;
        private Label _amountLabel;
        private readonly TextureButton[] _bookSlotButtons = new TextureButton[3];
        private readonly bool[] _bookSlotMouseDown = new bool[3];
        private Texture2D _bookTexture;
        private Texture2D _bookHoverTexture;
        private Texture2D _bookEmptyTexture;
        private Texture2D _bookEmptyHoverTexture;
        private CanvasLayer _discardLayer;
        private Button _discardBookButton;
        private int _discardSlotIndex = -1;
        private TextureButton _enchantButton;
        private TextureButton _anvilButton;
        private TextureButton _grindstoneButton;
        private bool _enchantBusy;
        private bool _anvilBusy;
        private bool _grindstoneBusy;

        private bool _dragging;
        private bool _dragMoved;
        private Vector2 _dragStartMouse;
        private Vector2 _dragStartPosition;
        private int _temporaryHideRefCount;
        private bool _panelVisibleBeforeTemporaryHide;
        private ulong _hoverRequestId;
        private CanvasLayer _simpleHoverLayer;
        private PanelContainer _simpleHoverPanel;
        private Label _simpleHoverTitleLabel;
        private Label _simpleHoverDescLabel;
        private Control _simpleHoverOwner;
        private bool _hiddenByUiContext;

        public override void _Ready()
        {
            BuildUi();
            UpdateAmount(LapisCurrency.Amount);
            RefreshBookSlots();
            LapisCurrency.AmountChanged += UpdateAmount;
            EnchantedBookInventory.Changed += RefreshBookSlots;
            EnchantBackpackState.EnchantUnlockedChanged += UpdateEnchantButtonVisible;
            EnchantBackpackState.AnvilUnlockedChanged += UpdateAnvilButtonVisible;
            EnchantBackpackState.GrindstoneUnlockedChanged += UpdateGrindstoneButtonVisible;
            UpdateEnchantButtonVisible(EnchantBackpackState.IsEnchantUnlocked);
            UpdateAnvilButtonVisible(EnchantBackpackState.IsAnvilUnlocked);
            UpdateGrindstoneButtonVisible(EnchantBackpackState.IsGrindstoneUnlocked);
            RefreshVisibilityByUiContext();
        }

        public override void _ExitTree()
        {
            LapisCurrency.AmountChanged -= UpdateAmount;
            EnchantedBookInventory.Changed -= RefreshBookSlots;
            EnchantBackpackState.EnchantUnlockedChanged -= UpdateEnchantButtonVisible;
            EnchantBackpackState.AnvilUnlockedChanged -= UpdateAnvilButtonVisible;
            EnchantBackpackState.GrindstoneUnlockedChanged -= UpdateGrindstoneButtonVisible;

            if (_discardLayer != null && GodotObject.IsInstanceValid(_discardLayer))
            {
                _discardLayer.QueueFree();
                _discardLayer = null;
            }

            if (_simpleHoverLayer != null && GodotObject.IsInstanceValid(_simpleHoverLayer))
            {
                _simpleHoverLayer.QueueFree();
                _simpleHoverLayer = null;
            }
        }

        public override void _Input(InputEvent @event)
        {
            if (IsTemporarilyHidden)
            {
                return;
            }

            // ESC 优先级：模组子界面(OverlayStack) > 背包面板 > 原版菜单。
            // 当背包打开且没有更高优先级叠层时，先关闭背包并拦截输入。
            if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
            {
                if (_panel != null && _panel.Visible && !HasHigherPriorityOverlayOpen())
                {
                    _panel.Visible = false;
                    CancelPendingHover();
                    ClearBackpackHoverTips();
                    HideDiscardBookButton();
                    GetViewport()?.SetInputAsHandled();
                }

                return;
            }

            if (@event is not InputEventMouseButton mb || !mb.Pressed)
            {
                return;
            }

            Vector2 mouse = GetViewport().GetMousePosition();
            bool clickOnDiscard = _discardBookButton != null && _discardBookButton.Visible && _discardBookButton.GetGlobalRect().HasPoint(mouse);
            bool clickOnBookSlot = IsPointInsideAnyBookSlot(mouse);

            if (_discardBookButton != null && _discardBookButton.Visible && !clickOnDiscard && !clickOnBookSlot)
            {
                HideDiscardBookButton();
            }

            if (_panel == null || !_panel.Visible)
            {
                return;
            }

            bool clickOnPanel = _panel.GetGlobalRect().HasPoint(mouse);
            bool clickOnToggle = _toggleButton != null && _toggleButton.GetGlobalRect().HasPoint(mouse);
            if (clickOnPanel || clickOnToggle || clickOnDiscard)
            {
                return;
            }

            _panel.Visible = false;
            CancelPendingHover();
            ClearBackpackHoverTips();
            HideDiscardBookButton();
        }

        private bool IsPointInsideAnyBookSlot(Vector2 point)
        {
            for (int i = 0; i < _bookSlotButtons.Length; i++)
            {
                TextureButton slot = _bookSlotButtons[i];
                if (slot != null && slot.GetGlobalRect().HasPoint(point))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasHigherPriorityOverlayOpen()
        {
            NOverlayStack stack = NOverlayStack.Instance;
            return stack != null && stack.ScreenCount > 0;
        }

        public override void _Process(double delta)
        {
            RefreshVisibilityByUiContext();
            UpdateDragging();
            UpdateBookSlotMouseReleaseState();
            UpdateLocalHoverTipPosition();
        }

        private void BuildUi()
        {
            Name = "LapisBackpackWidget";
            ZIndex = 0;
            TopLevel = false;
            MouseFilter = MouseFilterEnum.Pass;
            Position = new Vector2(20f, 150f);

            _toggleButton = new TextureButton
            {
                Name = "BackpackButton",
                CustomMinimumSize = new Vector2(64f, 64f),
                TooltipText = string.Empty,
                MouseFilter = MouseFilterEnum.Stop,
                FocusMode = FocusModeEnum.None,
            };

            _toggleTexture = TryLoadTexture(BackpackIconPath);
            _toggleHoverTexture = TryLoadTexture(ToHoverPath(BackpackIconPath)) ?? _toggleTexture;
            if (_toggleTexture != null)
            {
                _toggleButton.TextureNormal = _toggleTexture;
                _toggleButton.TexturePressed = _toggleTexture;
                _toggleButton.TextureHover = _toggleHoverTexture;
                _toggleButton.TextureFocused = _toggleTexture;
                _toggleButton.IgnoreTextureSize = true;
                _toggleButton.StretchMode = TextureButton.StretchModeEnum.Scale;
            }
            _toggleButton.MouseEntered += OnToggleMouseEntered;
            _toggleButton.MouseExited += OnToggleMouseExited;
            _toggleButton.GuiInput += OnButtonGuiInput;
            AddChild(_toggleButton);

            _panel = new PanelContainer
            {
                Name = "BackpackPanel",
                Visible = false,
                Position = new Vector2(38f, 52f),
                CustomMinimumSize = new Vector2(0f, 0f),
                MouseFilter = MouseFilterEnum.Stop,
            };
            AddChild(_panel);
            // 统一主题：面板边框、底色、圆角由主题管理。
            SpirecraftTheme.ApplyPanelContainer(_panel);

            MarginContainer margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 12);
            margin.AddThemeConstantOverride("margin_top", 8);
            margin.AddThemeConstantOverride("margin_right", 12);
            margin.AddThemeConstantOverride("margin_bottom", 8);
            _panel.AddChild(margin);

            VBoxContainer vbox = new VBoxContainer();
            vbox.AddThemeConstantOverride("separation", 8);
            margin.AddChild(vbox);

            HBoxContainer amountRow = new HBoxContainer();
            amountRow.AddThemeConstantOverride("separation", 8);
            vbox.AddChild(amountRow);

            _lapisIcon = new TextureRect
            {
                CustomMinimumSize = new Vector2(64f, 64f),
                StretchMode = TextureRect.StretchModeEnum.Scale,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                MouseFilter = MouseFilterEnum.Stop,
                TooltipText = string.Empty,
            };
            _lapisTexture = TryLoadTexture(LapisIconPath);
            _lapisHoverTexture = TryLoadTexture(ToHoverPath(LapisIconPath));
            _lapisIcon.Texture = _lapisTexture;
            _lapisIcon.MouseEntered += OnLapisMouseEntered;
            _lapisIcon.MouseExited += OnLapisMouseExited;
            _lapisIcon.GuiInput += OnLapisGuiInput;
            amountRow.AddChild(_lapisIcon);

            _amountLabel = new Label { Text = "0" };
            SpirecraftTheme.ApplyBodyLabel(_amountLabel);
            _amountLabel.AddThemeColorOverride("font_color", Colors.White);
            _amountLabel.AddThemeFontSizeOverride("font_size", 26);
            _amountLabel.HorizontalAlignment = HorizontalAlignment.Center;
            _amountLabel.VerticalAlignment = VerticalAlignment.Center;
            _amountLabel.MouseFilter = MouseFilterEnum.Ignore;
            _amountLabel.SetAnchorsPreset(LayoutPreset.BottomRight);
            _amountLabel.OffsetLeft = -32f;
            _amountLabel.OffsetTop = -33f;
            _amountLabel.OffsetRight = -2f;
            _amountLabel.OffsetBottom = -7f;
            _lapisIcon.AddChild(_amountLabel);

            HBoxContainer bookRow = new HBoxContainer();
            bookRow.AddThemeConstantOverride("separation", 8);
            vbox.AddChild(bookRow);

            _bookTexture = TryLoadTexture(EnchantedBookIconPath) ?? TryLoadTexture(EnchantButtonIconPath);
            _bookHoverTexture = TryLoadTexture(ToHoverPath(EnchantedBookIconPath)) ?? _bookTexture;
            _bookEmptyTexture = CreateGrayTexture(_bookTexture) ?? _bookTexture;
            _bookEmptyHoverTexture = CreateGrayTexture(_bookHoverTexture) ?? _bookHoverTexture ?? _bookEmptyTexture;
            for (int i = 0; i < _bookSlotButtons.Length; i++)
            {
                int slotIndex = i;
                TextureButton slot = new TextureButton
                {
                    CustomMinimumSize = new Vector2(64f, 64f),
                    IgnoreTextureSize = true,
                    StretchMode = TextureButton.StretchModeEnum.Scale,
                    FocusMode = FocusModeEnum.None,
                    TextureNormal = _bookEmptyTexture,
                    TexturePressed = _bookEmptyTexture,
                    TextureHover = _bookEmptyHoverTexture,
                    TextureFocused = _bookEmptyTexture,
                    TooltipText = string.Empty
                };
                slot.GuiInput += e => OnBookSlotGuiInput(slotIndex, e);
                slot.MouseEntered += () => OnBookSlotMouseEntered(slotIndex);
                slot.MouseExited += () => OnBookSlotMouseExited(slotIndex);
                _bookSlotButtons[i] = slot;
                bookRow.AddChild(slot);
            }

            _discardBookButton = new Button
            {
                Text = "丢弃",
                Visible = false,
                CustomMinimumSize = new Vector2(0f, 30f),
                SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
                TopLevel = false
            };
            ApplyDiscardButtonStyle(_discardBookButton);
            _discardBookButton.Pressed += OnDiscardBookPressed;
            _discardLayer = new CanvasLayer
            {
                Name = "SpirecraftDiscardLayer",
                Layer = 63
            };
            GetTree()?.Root?.AddChild(_discardLayer);
            if (_discardLayer != null && GodotObject.IsInstanceValid(_discardLayer))
            {
                _discardLayer.AddChild(_discardBookButton);
            }
            else
            {
                AddChild(_discardBookButton);
            }

            _enchantButton = new TextureButton
            {
                CustomMinimumSize = new Vector2(64f, 64f),
                Visible = false,
                TooltipText = string.Empty,
                FocusMode = FocusModeEnum.None
            };
            ApplyButtonIcon(_enchantButton, EnchantButtonIconPath, EnchantButtonIconPath);
            _enchantButton.MouseEntered += OnEnchantButtonMouseEntered;
            _enchantButton.MouseExited += OnEnchantButtonMouseExited;
            _enchantButton.Pressed += OnEnchantPressed;

            _anvilButton = new TextureButton
            {
                CustomMinimumSize = new Vector2(64f, 64f),
                Visible = false,
                TooltipText = string.Empty,
                FocusMode = FocusModeEnum.None
            };
            ApplyButtonIcon(_anvilButton, AnvilButtonIconPath, EnchantButtonIconPath);
            _anvilButton.MouseEntered += OnAnvilButtonMouseEntered;
            _anvilButton.MouseExited += OnAnvilButtonMouseExited;
            _anvilButton.Pressed += OnAnvilPressed;

            _grindstoneButton = new TextureButton
            {
                CustomMinimumSize = new Vector2(64f, 64f),
                Visible = false,
                TooltipText = string.Empty,
                FocusMode = FocusModeEnum.None
            };
            ApplyButtonIcon(_grindstoneButton, GrindstoneButtonIconPath, EnchantButtonIconPath);
            _grindstoneButton.MouseEntered += OnGrindstoneButtonMouseEntered;
            _grindstoneButton.MouseExited += OnGrindstoneButtonMouseExited;
            _grindstoneButton.Pressed += OnGrindstonePressed;

            HBoxContainer toolRow = new HBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Alignment = BoxContainer.AlignmentMode.Begin
            };
            toolRow.AddThemeConstantOverride("separation", 8);
            toolRow.AddChild(_enchantButton);
            toolRow.AddChild(_anvilButton);
            toolRow.AddChild(_grindstoneButton);
            vbox.AddChild(toolRow);

            BuildLocalHoverTipUi();
        }

        public void PushTemporaryHide()
        {
            if (_temporaryHideRefCount == 0)
            {
                _panelVisibleBeforeTemporaryHide = _panel?.Visible ?? false;
            }

            _temporaryHideRefCount++;
            ApplyTemporaryHideState();
        }

        public void PopTemporaryHide()
        {
            if (_temporaryHideRefCount <= 0)
            {
                _temporaryHideRefCount = 0;
                ApplyTemporaryHideState();
                return;
            }

            _temporaryHideRefCount--;
            ApplyTemporaryHideState();

            if (_temporaryHideRefCount == 0 && _panelVisibleBeforeTemporaryHide && !_hiddenByUiContext)
            {
                _panel.Visible = true;
                UpdateAmount(LapisCurrency.Amount);
                RefreshBookSlots();
                HideDiscardBookButton();
                UpdateEnchantButtonVisible(EnchantBackpackState.IsEnchantUnlocked);
                UpdateAnvilButtonVisible(EnchantBackpackState.IsAnvilUnlocked);
                UpdateGrindstoneButtonVisible(EnchantBackpackState.IsGrindstoneUnlocked);
            }
        }

        public bool IsTemporarilyHidden => _temporaryHideRefCount > 0 || _hiddenByUiContext;

        private void ApplyButtonIcon(TextureButton button, string primaryPath, string fallbackPath)
        {
            Texture2D icon = TryLoadTexture(primaryPath) ?? TryLoadTexture(fallbackPath);
            if (icon == null)
            {
                return;
            }

            Texture2D hoverIcon = TryLoadTexture(ToHoverPath(primaryPath)) ?? TryLoadTexture(ToHoverPath(fallbackPath));

            button.TextureNormal = icon;
            button.TexturePressed = icon;
            button.TextureHover = hoverIcon ?? icon;
            button.TextureFocused = icon;
            button.StretchMode = TextureButton.StretchModeEnum.Scale;
            button.IgnoreTextureSize = true;
        }

        private static string ToHoverPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            return path.EndsWith(".png") ? path.Replace(".png", "_hover.png") : path + "_hover";
        }

        private void OnLapisMouseEntered()
        {
            if (_lapisIcon != null && _lapisHoverTexture != null && !_lapisMouseDown)
            {
                _lapisIcon.Texture = _lapisHoverTexture;
            }

            RequestSimpleHover(_lapisIcon, "青金石", $"当前数量：{LapisCurrency.Amount}");
        }

        private void OnLapisMouseExited()
        {
            if (_lapisIcon != null)
            {
                _lapisIcon.Texture = _lapisTexture;
            }

            CancelPendingHover();
            HideSimpleHover(_lapisIcon);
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
                if (_lapisIcon != null)
                {
                    _lapisIcon.Texture = _lapisTexture;
                }

                return;
            }

            _lapisMouseDown = false;
            if (_lapisIcon == null)
            {
                return;
            }

            bool hovering = _lapisIcon.GetGlobalRect().HasPoint(GetViewport().GetMousePosition());
            _lapisIcon.Texture = hovering && _lapisHoverTexture != null
                ? _lapisHoverTexture
                : _lapisTexture;
        }

        private void OnButtonGuiInput(InputEvent e)
        {
            if (IsTemporarilyHidden)
            {
                return;
            }

            if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    CancelPendingHover();
                    ClearBackpackHoverTips();
                    HideDiscardBookButton();
                    _toggleMouseDown = true;
                    UpdateToggleHoverVisual();
                    _dragging = true;
                    _dragMoved = false;
                    _dragStartMouse = GetGlobalMousePosition();
                    _dragStartPosition = Position;
                    AcceptEvent();
                    return;
                }

                _toggleMouseDown = false;
                UpdateToggleHoverVisual();
            }
        }

        private void UpdateDragging()
        {
            if (IsTemporarilyHidden)
            {
                _dragging = false;
                return;
            }

            if (!_dragging)
            {
                return;
            }

            CancelPendingHover();
            ClearBackpackHoverTips();

            Vector2 delta = GetGlobalMousePosition() - _dragStartMouse;
            if (!_dragMoved && delta.Length() > 3f)
            {
                _dragMoved = true;
            }

            Position = _dragStartPosition + delta;

            if (!Input.IsMouseButtonPressed(MouseButton.Left))
            {
                _dragging = false;
                _toggleMouseDown = false;
                UpdateToggleHoverVisual();
                RestoreHoverAfterDragEnd();
                if (!_dragMoved)
                {
                    TogglePanel();
                }
            }
        }

        private void TogglePanel()
        {
            if (IsTemporarilyHidden)
            {
                return;
            }

            _panel.Visible = !_panel.Visible;
            if (_panel.Visible)
            {
                UpdateAmount(LapisCurrency.Amount);
                RefreshBookSlots();
                HideDiscardBookButton();
                UpdateEnchantButtonVisible(EnchantBackpackState.IsEnchantUnlocked);
                UpdateAnvilButtonVisible(EnchantBackpackState.IsAnvilUnlocked);
                UpdateGrindstoneButtonVisible(EnchantBackpackState.IsGrindstoneUnlocked);
            }
            else
            {
                CancelPendingHover();
                ClearBackpackHoverTips();
                HideDiscardBookButton();
            }
        }

        private void UpdateAmount(int amount)
        {
            if (_amountLabel != null)
            {
                _amountLabel.Text = amount.ToString();
            }
        }

        private void RefreshBookSlots()
        {
            var slots = EnchantedBookInventory.Slots;
            for (int i = 0; i < _bookSlotButtons.Length; i++)
            {
                TextureButton button = _bookSlotButtons[i];
                if (button == null)
                {
                    continue;
                }

                bool occupied = i < slots.Count;
                button.Modulate = Colors.White;
                button.TextureNormal = occupied ? _bookTexture : _bookEmptyTexture;
                button.TexturePressed = occupied ? _bookTexture : _bookEmptyTexture;
                button.TextureHover = occupied ? (_bookHoverTexture ?? _bookTexture) : (_bookEmptyHoverTexture ?? _bookEmptyTexture);
                button.TextureFocused = occupied ? _bookTexture : _bookEmptyTexture;
                button.TooltipText = string.Empty;
                _bookSlotMouseDown[i] = false;
            }

            if (_discardSlotIndex >= slots.Count)
            {
                HideDiscardBookButton();
            }
        }

        private void OnBookSlotGuiInput(int slotIndex, InputEvent e)
        {
            if (e is not InputEventMouseButton mb)
            {
                return;
            }

            if (mb.ButtonIndex == MouseButton.Left)
            {
                _bookSlotMouseDown[slotIndex] = mb.Pressed;
                UpdateSingleBookSlotVisual(slotIndex);
            }

            if (!mb.Pressed || (mb.ButtonIndex != MouseButton.Right && mb.ButtonIndex != MouseButton.Left))
            {
                return;
            }

            var slots = EnchantedBookInventory.Slots;
            if (slotIndex < 0 || slotIndex >= slots.Count)
            {
                HideDiscardBookButton();
                return;
            }

            // 左键/右键再次点击同一已选附魔书时，收起丢弃按钮（切换行为）。
            if (_discardBookButton != null && _discardBookButton.Visible && _discardSlotIndex == slotIndex)
            {
                HideDiscardBookButton();
                AcceptEvent();
                return;
            }

            _discardSlotIndex = slotIndex;
            _discardBookButton.Text = $"丢弃：{EnchantedBookCatalog.GetRewardTitleText(slots[slotIndex].Kind, slots[slotIndex].Level)}";
            _discardBookButton.Visible = true;
            PositionDiscardButtonNearSlot(slotIndex);
            AcceptEvent();
        }

        private void OnDiscardBookPressed()
        {
            if (_discardSlotIndex < 0)
            {
                HideDiscardBookButton();
                return;
            }

            EnchantedBookInventory.TryDiscardAt(_discardSlotIndex);
            HideDiscardBookButton();
        }

        private void HideDiscardBookButton()
        {
            _discardSlotIndex = -1;
            if (_discardBookButton != null)
            {
                _discardBookButton.Visible = false;
                _discardBookButton.Text = "丢弃";
            }
        }

        private void PositionDiscardButtonNearSlot(int slotIndex)
        {
            if (_discardBookButton == null || slotIndex < 0 || slotIndex >= _bookSlotButtons.Length)
            {
                return;
            }

            TextureButton slot = _bookSlotButtons[slotIndex];
            if (slot == null || !GodotObject.IsInstanceValid(slot))
            {
                return;
            }

            _discardBookButton.ResetSize();
            Vector2 buttonSize = _discardBookButton.Size;
            Rect2 slotRect = slot.GetGlobalRect();
            Vector2 viewportSize = GetViewportRect().Size;

            float x = slotRect.End.X + 10f;
            float y = slotRect.Position.Y + (slotRect.Size.Y - buttonSize.Y) * 0.5f;

            if (x + buttonSize.X > viewportSize.X - 8f)
            {
                x = slotRect.Position.X - buttonSize.X - 10f;
            }

            if (x < 8f) x = 8f;
            if (y < 8f) y = 8f;
            if (y + buttonSize.Y > viewportSize.Y - 8f)
            {
                y = viewportSize.Y - buttonSize.Y - 8f;
            }

            _discardBookButton.GlobalPosition = new Vector2(x, y);
        }

        private void UpdateBookSlotMouseReleaseState()
        {
            if (Input.IsMouseButtonPressed(MouseButton.Left))
            {
                return;
            }

            for (int i = 0; i < _bookSlotMouseDown.Length; i++)
            {
                if (!_bookSlotMouseDown[i])
                {
                    continue;
                }

                _bookSlotMouseDown[i] = false;
                UpdateSingleBookSlotVisual(i);
            }
        }

        private void UpdateSingleBookSlotVisual(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _bookSlotButtons.Length)
            {
                return;
            }

            TextureButton button = _bookSlotButtons[slotIndex];
            if (button == null)
            {
                return;
            }

            var slots = EnchantedBookInventory.Slots;
            bool occupied = slotIndex < slots.Count;

            Texture2D normal = occupied ? _bookTexture : _bookEmptyTexture;
            Texture2D hover = occupied ? (_bookHoverTexture ?? _bookTexture) : (_bookEmptyHoverTexture ?? _bookEmptyTexture);
            bool hovering = button.GetGlobalRect().HasPoint(GetViewport().GetMousePosition());
            bool down = _bookSlotMouseDown[slotIndex];

            button.TextureNormal = normal;
            button.TexturePressed = normal;
            button.TextureFocused = normal;
            button.TextureHover = (down || !hovering) ? normal : hover;
        }

        private void UpdateEnchantButtonVisible(bool unlocked)
        {
            if (_enchantButton != null)
            {
                _enchantButton.Visible = unlocked;
            }
        }

        private void UpdateAnvilButtonVisible(bool unlocked)
        {
            if (_anvilButton != null)
            {
                _anvilButton.Visible = unlocked;
            }
        }

        private void UpdateGrindstoneButtonVisible(bool unlocked)
        {
            if (_grindstoneButton != null)
            {
                _grindstoneButton.Visible = unlocked;
            }
        }

        private void OnEnchantPressed()
        {
            if (_enchantBusy)
            {
                return;
            }

            TaskHelper.RunSafely(OpenEnchantFlowAsync());
        }

        private async Task OpenEnchantFlowAsync()
        {
            try
            {
                _enchantBusy = true;
                if (_enchantButton != null)
                {
                    _enchantButton.Disabled = true;
                }

                var runState = RunManager.Instance?.DebugOnlyGetState();
                if (runState == null)
                {
                    return;
                }

                var player = LocalContext.GetMe(runState);
                if (player == null)
                {
                    return;
                }

                var option = new EnchantRestSiteOption(player);
                if (!option.IsEnabled)
                {
                    bool hasLapis = LapisCurrency.Amount > 0;
                    bool hasEnchantableCard = EnchantChoicePool.CreateFullPool()
                        .Any(enchantment => player.Deck.Cards.Any(card => enchantment.CanEnchant(card)));
                    GD.Print($"[Spirecraft] Enchant flow disabled: lapis={LapisCurrency.Amount}, hasLapis={hasLapis}, hasEnchantableCard={hasEnchantableCard}");
                    return;
                }

                bool applied = await option.OnSelect();
                if (applied)
                {
                    await option.DoLocalPostSelectVfx();
                    SpirecraftSfx.PlayEnchantComplete();
                }
            }
            finally
            {
                _enchantBusy = false;
                if (_enchantButton != null)
                {
                    _enchantButton.Disabled = false;
                }
            }
        }

        private void OnAnvilPressed()
        {
            if (_anvilBusy)
            {
                return;
            }

            TaskHelper.RunSafely(OpenAnvilFlowAsync());
        }

        private async Task OpenAnvilFlowAsync()
        {
            try
            {
                _anvilBusy = true;
                if (_anvilButton != null)
                {
                    _anvilButton.Disabled = true;
                }

                var runState = RunManager.Instance?.DebugOnlyGetState();
                if (runState == null)
                {
                    return;
                }

                var player = LocalContext.GetMe(runState);
                if (player == null)
                {
                    return;
                }

                AnvilForgeChoiceResult result = await AnvilForgeChoiceOverlay.PickAsync(player);
                if (result == null || result.Card == null || result.Choice == null)
                {
                    return;
                }

                if (!result.Choice.Enchantment.CanEnchant(result.Card))
                {
                    return;
                }

                if (!EnchantedBookInventory.TryConsume(result.Book))
                {
                    return;
                }

                CardCmd.Enchant(result.Choice.Enchantment.ToMutable(), result.Card, result.Choice.Amount);

                NCardEnchantVfx vfx = NCardEnchantVfx.Create(result.Card);
                if (vfx != null)
                {
                    NRun.Instance?.GlobalUi.CardPreviewContainer.AddChildSafely(vfx);
                }

                SpirecraftSfx.PlayForgeComplete();
            }
            finally
            {
                _anvilBusy = false;
                if (_anvilButton != null)
                {
                    _anvilButton.Disabled = false;
                }
            }
        }

        private void OnGrindstonePressed()
        {
            if (_grindstoneBusy)
            {
                return;
            }

            TaskHelper.RunSafely(OpenGrindstoneFlowAsync());
        }

        private async Task OpenGrindstoneFlowAsync()
        {
            try
            {
                _grindstoneBusy = true;
                if (_grindstoneButton != null)
                {
                    _grindstoneButton.Disabled = true;
                }

                var runState = RunManager.Instance?.DebugOnlyGetState();
                if (runState == null)
                {
                    return;
                }

                var player = LocalContext.GetMe(runState);
                if (player == null)
                {
                    return;
                }

                CardModel selectedCard = await GrindstoneChoiceOverlay.PickAsync(player);
                if (selectedCard == null || selectedCard.Enchantment == null)
                {
                    return;
                }

                CardCmd.ClearEnchantment(selectedCard);
                SpirecraftSfx.PlayDisenchantComplete();
            }
            finally
            {
                _grindstoneBusy = false;
                if (_grindstoneButton != null)
                {
                    _grindstoneButton.Disabled = false;
                }
            }
        }

        private static Texture2D TryLoadTexture(string path)
        {
            if (string.IsNullOrEmpty(path) || !ResourceLoader.Exists(path))
            {
                return null;
            }

            return ResourceLoader.Load<Texture2D>(path);
        }

        private static StyleBox CreateHoverPanelStyle()
        {
            return SpirecraftTheme.CreateBackpackHoverTipStyle();
        }

        private static void ApplyDiscardButtonStyle(Button button)
        {
            if (button == null)
            {
                return;
            }

            button.AddThemeColorOverride("font_color", Colors.White);
            button.AddThemeFontSizeOverride("font_size", 16);
            button.AddThemeStyleboxOverride("normal", CreateDiscardButtonStyle(DiscardButtonNormalPath, new Color(0.55f, 0.16f, 0.16f, 1f)));
            button.AddThemeStyleboxOverride("hover", CreateDiscardButtonStyle(DiscardButtonHoverPath, new Color(0.68f, 0.20f, 0.20f, 1f)));
            button.AddThemeStyleboxOverride("pressed", CreateDiscardButtonStyle(DiscardButtonPressedPath, new Color(0.42f, 0.12f, 0.12f, 1f)));
            button.AddThemeStyleboxOverride("disabled", CreateDiscardButtonStyle(string.Empty, new Color(0.35f, 0.35f, 0.35f, 1f)));
        }

        private static StyleBox CreateDiscardButtonStyle(string texturePath, Color fallback)
        {
            Texture2D tex = TryLoadTexture(texturePath);
            if (tex != null)
            {
                return new StyleBoxTexture
                {
                    Texture = tex,
                    TextureMarginLeft = 6,
                    TextureMarginTop = 6,
                    TextureMarginRight = 6,
                    TextureMarginBottom = 6,
                    ContentMarginLeft = 10,
                    ContentMarginTop = 6,
                    ContentMarginRight = 10,
                    ContentMarginBottom = 6,
                    DrawCenter = true
                };
            }

            return new StyleBoxFlat
            {
                BgColor = fallback,
                BorderColor = new Color(0f, 0f, 0f, 0f),
                BorderWidthLeft = 0,
                BorderWidthTop = 0,
                BorderWidthRight = 0,
                BorderWidthBottom = 0,
                ContentMarginLeft = 10,
                ContentMarginTop = 6,
                ContentMarginRight = 10,
                ContentMarginBottom = 6
            };
        }

        private static Texture2D CreateGrayTexture(Texture2D source)
        {
            if (source == null)
            {
                return null;
            }

            Image image = source.GetImage();
            if (image == null)
            {
                return source;
            }

            image.Convert(Image.Format.Rgba8);
            if (image.IsCompressed())
            {
                image.Decompress();
            }

            for (int y = 0; y < image.GetHeight(); y++)
            {
                for (int x = 0; x < image.GetWidth(); x++)
                {
                    Color c = image.GetPixel(x, y);
                    float gray = c.R * 0.299f + c.G * 0.587f + c.B * 0.114f;
                    image.SetPixel(x, y, new Color(gray, gray, gray, c.A));
                }
            }

            return ImageTexture.CreateFromImage(image);
        }

        private void ApplyTemporaryHideState()
        {
            bool hidden = IsTemporarilyHidden;

            if (_toggleButton != null)
            {
                _toggleButton.Visible = !hidden;
            }

            if (_panel != null)
            {
                _panel.Visible = hidden ? false : _panel.Visible;
            }

            if (hidden)
            {
                CancelPendingHover();
                ClearBackpackHoverTips();
                HideDiscardBookButton();
            }
        }

        private void RefreshVisibilityByUiContext()
        {
            bool blocked = IsBlockedByNativeFullscreenUi();
            if (blocked == _hiddenByUiContext)
            {
                return;
            }

            _hiddenByUiContext = blocked;
            if (blocked)
            {
                _dragging = false;
                _toggleMouseDown = false;
                if (_panel != null)
                {
                    _panel.Visible = false;
                }
            }

            ApplyTemporaryHideState();
        }

        private static bool IsBlockedByNativeFullscreenUi()
        {
            NCapstoneContainer cap = NCapstoneContainer.Instance;
            if (cap?.InUse != true)
            {
                return false;
            }

            NetScreenType t = cap.CurrentCapstoneScreen?.ScreenType ?? NetScreenType.None;
            return ShouldHideBackpackInCapstone(t);
        }

        /// <summary>
        /// 背包在「原版 Capstone 全屏界面」中的隐藏策略。
        /// 后续想调整时，只需要改这个方法即可。
        ///
        /// 当前 NetScreenType 可见枚举（来自原版）：
        /// None, Room, Map, Settings, Compendium, DeckView, CardPile, SimpleCardsView,
        /// CardSelection, GameOver, PauseMenu, Rewards, Feedback, SharedRelicPicking, RemotePlayerExpandedState
        ///
        /// 当前策略：
        /// 1) 仅在 PauseMenu / Settings / Compendium 隐藏背包
        /// 2) DeckView（查看牌组）不隐藏
        /// 3) Map / Rewards / CardSelection 等也不隐藏
        /// </summary>
        private static bool ShouldHideBackpackInCapstone(NetScreenType screenType)
        {
            return screenType == NetScreenType.PauseMenu
                || screenType == NetScreenType.Settings
                || screenType == NetScreenType.GameOver
                || screenType == NetScreenType.Feedback
                || screenType == NetScreenType.Compendium;
        }

        private void OnToggleMouseEntered()
        {
            UpdateToggleHoverVisual();
        }

        private void OnToggleMouseExited()
        {
            UpdateToggleHoverVisual();
            CancelPendingHover();
            HideSimpleHover(_toggleButton);
        }

        private void UpdateToggleHoverVisual()
        {
            if (_toggleButton == null || _toggleTexture == null)
            {
                return;
            }

            bool hovering = _toggleButton.GetGlobalRect().HasPoint(GetViewport().GetMousePosition());
            Texture2D hover = _toggleHoverTexture ?? _toggleTexture;
            _toggleButton.TextureHover = (_toggleMouseDown || !hovering) ? _toggleTexture : hover;
        }

        private void OnBookSlotMouseEntered(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _bookSlotButtons.Length)
            {
                return;
            }

            UpdateSingleBookSlotVisual(slotIndex);

            TextureButton button = _bookSlotButtons[slotIndex];
            if (button == null)
            {
                return;
            }

            var slots = EnchantedBookInventory.Slots;
            if (slotIndex < slots.Count)
            {
                string title = EnchantedBookCatalog.GetRewardTitleText(slots[slotIndex].Kind, slots[slotIndex].Level);
                string desc = EnchantedBookCatalog.GetDescriptionOnlyText(slots[slotIndex].Kind, slots[slotIndex].Level);
                RequestSimpleHover(button, title, desc);
            }
            else
            {
                RequestSimpleHover(button, "空槽位", "击败精英获得附魔书");
            }
        }

        private void OnBookSlotMouseExited(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _bookSlotButtons.Length)
            {
                return;
            }

            UpdateSingleBookSlotVisual(slotIndex);

            CancelPendingHover();
            HideSimpleHover(_bookSlotButtons[slotIndex]);
        }

        private void OnEnchantButtonMouseEntered()
        {
            RequestSimpleHover(_enchantButton, "附魔台", "消耗青金石为卡牌附魔");
        }

        private void OnEnchantButtonMouseExited()
        {
            CancelPendingHover();
            HideSimpleHover(_enchantButton);
        }

        private void OnAnvilButtonMouseEntered()
        {
            RequestSimpleHover(_anvilButton, "铁砧", "使用附魔书为卡牌附魔");
        }

        private void OnAnvilButtonMouseExited()
        {
            CancelPendingHover();
            HideSimpleHover(_anvilButton);
        }

        private void OnGrindstoneButtonMouseEntered()
        {
            RequestSimpleHover(_grindstoneButton, "砂轮", "移除卡牌上的附魔");
        }

        private void OnGrindstoneButtonMouseExited()
        {
            CancelPendingHover();
            HideSimpleHover(_grindstoneButton);
        }

        private void BuildLocalHoverTipUi()
        {
            _simpleHoverLayer = new CanvasLayer
            {
                Name = "SpirecraftHoverLayer",
                Layer = 64
            };
            GetTree()?.Root?.AddChild(_simpleHoverLayer);

            _simpleHoverPanel = new PanelContainer
            {
                Name = "SpirecraftLocalHoverTip",
                Visible = false,
                TopLevel = false,
                ZAsRelative = false,
                ZIndex = 50000,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _simpleHoverPanel.AddThemeStyleboxOverride("panel", CreateHoverPanelStyle());

            MarginContainer margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 5);
            margin.AddThemeConstantOverride("margin_top", 5);
            margin.AddThemeConstantOverride("margin_right", 5);
            margin.AddThemeConstantOverride("margin_bottom", 5);
            _simpleHoverPanel.AddChild(margin);

            VBoxContainer box = new VBoxContainer();
            box.AddThemeConstantOverride("separation", 4);
            margin.AddChild(box);

            _simpleHoverTitleLabel = new Label
            {
                AutowrapMode = TextServer.AutowrapMode.Off,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _simpleHoverTitleLabel.AddThemeColorOverride("font_color", Colors.White);
            _simpleHoverTitleLabel.AddThemeFontSizeOverride("font_size", 16);

            _simpleHoverDescLabel = new Label
            {
                AutowrapMode = TextServer.AutowrapMode.Off,
                MouseFilter = MouseFilterEnum.Ignore
            };
            _simpleHoverDescLabel.AddThemeColorOverride("font_color", Colors.WhiteSmoke);
            _simpleHoverDescLabel.AddThemeFontSizeOverride("font_size", 14);

            box.AddChild(_simpleHoverTitleLabel);
            box.AddChild(_simpleHoverDescLabel);
            if (_simpleHoverLayer != null && GodotObject.IsInstanceValid(_simpleHoverLayer))
            {
                _simpleHoverLayer.AddChild(_simpleHoverPanel);
            }
            else
            {
                AddChild(_simpleHoverPanel);
            }
        }

        private void RequestSimpleHover(Control owner, string title, string description)
        {
            CancelPendingHover();
            if (owner == null || !GodotObject.IsInstanceValid(owner))
            {
                return;
            }

            ulong requestId = _hoverRequestId;
            TaskHelper.RunSafely(ShowSimpleHoverDelayedAsync(requestId, owner, title, description));
        }

        private async Task ShowSimpleHoverDelayedAsync(ulong requestId, Control owner, string title, string description)
        {
            SceneTree tree = GetTree();
            if (tree == null)
            {
                return;
            }

            await ToSignal(tree.CreateTimer(HoverTipDelaySeconds), SceneTreeTimer.SignalName.Timeout);

            if (requestId != _hoverRequestId)
            {
                return;
            }

            if (IsTemporarilyHidden || _dragging || _dragMoved)
            {
                return;
            }

            if (owner == null || !GodotObject.IsInstanceValid(owner))
            {
                return;
            }

            Vector2 mousePos = GetViewport().GetMousePosition();
            if (!owner.GetGlobalRect().HasPoint(mousePos))
            {
                return;
            }

            ShowSimpleHover(owner, title, description);
        }

        private void CancelPendingHover()
        {
            _hoverRequestId++;
        }

        private void ShowSimpleHover(Control owner, string title, string description)
        {
            if (owner == null)
            {
                return;
            }

            NHoverTipSet.Remove(owner);
            if (_simpleHoverPanel == null || !GodotObject.IsInstanceValid(_simpleHoverPanel))
            {
                return;
            }

            _simpleHoverOwner = owner;
            _simpleHoverTitleLabel.Text = title ?? string.Empty;
            bool hasDescription = !string.IsNullOrWhiteSpace(description);
            _simpleHoverDescLabel.Visible = hasDescription;
            _simpleHoverDescLabel.Text = hasDescription ? description : string.Empty;
            _simpleHoverPanel.Visible = true;
            _simpleHoverPanel.ZAsRelative = false;
            _simpleHoverPanel.ZIndex = 50000;
            UpdateLocalHoverTipPosition();
            UiLog($"ShowLocal owner={owner.Name} ownerPath={owner.GetPath()} ownerGlobal={owner.GlobalPosition} ownerSize={owner.Size}");
        }

        private void RestoreHoverAfterDragEnd()
        {
            if (IsTemporarilyHidden || _dragging)
            {
                return;
            }

            Vector2 mousePos = GetViewport().GetMousePosition();

            if (_panel != null && _panel.Visible)
            {
                if (_lapisIcon != null && _lapisIcon.GetGlobalRect().HasPoint(mousePos))
                {
                    ShowSimpleHover(_lapisIcon, "青金石", $"当前数量：{LapisCurrency.Amount}");
                    UiLog("RestoreAfterDrag -> lapis");
                    return;
                }

                for (int i = 0; i < _bookSlotButtons.Length; i++)
                {
                    TextureButton slot = _bookSlotButtons[i];
                    if (slot == null || !slot.GetGlobalRect().HasPoint(mousePos))
                    {
                        continue;
                    }

                    var slots = EnchantedBookInventory.Slots;
                    if (i < slots.Count)
                    {
                        string title = EnchantedBookCatalog.GetRewardTitleText(slots[i].Kind, slots[i].Level);
                        string desc = EnchantedBookCatalog.GetDescriptionOnlyText(slots[i].Kind, slots[i].Level);
                        ShowSimpleHover(slot, title, desc);
                    }
                    else
                    {
                        ShowSimpleHover(slot, "空槽位", "击败精英获得附魔书");
                    }

                    UiLog($"RestoreAfterDrag -> slot[{i}]");
                    return;
                }

                if (_enchantButton != null && _enchantButton.Visible && _enchantButton.GetGlobalRect().HasPoint(mousePos))
                {
                    ShowSimpleHover(_enchantButton, "附魔台", "消耗青金石为卡牌附魔");
                    UiLog("RestoreAfterDrag -> enchant");
                    return;
                }

                if (_anvilButton != null && _anvilButton.Visible && _anvilButton.GetGlobalRect().HasPoint(mousePos))
                {
                    ShowSimpleHover(_anvilButton, "铁砧", "使用附魔书为卡牌附魔");
                    UiLog("RestoreAfterDrag -> anvil");
                    return;
                }

                if (_grindstoneButton != null && _grindstoneButton.Visible && _grindstoneButton.GetGlobalRect().HasPoint(mousePos))
                {
                    ShowSimpleHover(_grindstoneButton, "砂轮", "移除卡牌上的附魔");
                    UiLog("RestoreAfterDrag -> grindstone");
                    return;
                }
            }

            if (_toggleButton != null && _toggleButton.GetGlobalRect().HasPoint(mousePos))
            {
                UiLog("RestoreAfterDrag -> toggle(skip)");
            }
            else
            {
                UiLog("RestoreAfterDrag -> none");
            }
        }

        private static void UiLog(string msg)
        {
            _ = msg;
        }

        private void HideSimpleHover(Control owner)
        {
            if (owner == null)
            {
                return;
            }

            NHoverTipSet.Remove(owner);
            if (_simpleHoverOwner == owner)
            {
                _simpleHoverOwner = null;
                if (_simpleHoverPanel != null)
                {
                    _simpleHoverPanel.Visible = false;
                }
            }
        }

        private void UpdateLocalHoverTipPosition()
        {
            if (_simpleHoverPanel == null || !_simpleHoverPanel.Visible || _simpleHoverOwner == null || !GodotObject.IsInstanceValid(_simpleHoverOwner))
            {
                return;
            }

            Vector2 mousePos = GetViewport().GetMousePosition();
            if (!_simpleHoverOwner.GetGlobalRect().HasPoint(mousePos) || _dragging || IsTemporarilyHidden)
            {
                _simpleHoverOwner = null;
                _simpleHoverPanel.Visible = false;
                return;
            }

            Vector2 anchor = _simpleHoverOwner.GetGlobalRect().End + new Vector2(14f, 6f);
            Vector2 viewportSize = GetViewportRect().Size;
            _simpleHoverPanel.ResetSize();
            Vector2 tipSize = _simpleHoverPanel.Size;

            float x = anchor.X;
            float y = anchor.Y;
            if (x + tipSize.X > viewportSize.X - 8f)
            {
                x = _simpleHoverOwner.GetGlobalRect().Position.X - tipSize.X - 10f;
            }
            if (y + tipSize.Y > viewportSize.Y - 8f)
            {
                y = viewportSize.Y - tipSize.Y - 8f;
            }
            if (x < 8f) x = 8f;
            if (y < 8f) y = 8f;

            _simpleHoverPanel.GlobalPosition = new Vector2(x, y);
        }

        private void ClearBackpackHoverTips()
        {
            HideSimpleHover(_toggleButton);
            HideSimpleHover(_lapisIcon);
            HideSimpleHover(_enchantButton);
            HideSimpleHover(_anvilButton);
            HideSimpleHover(_grindstoneButton);

            for (int i = 0; i < _bookSlotButtons.Length; i++)
            {
                HideSimpleHover(_bookSlotButtons[i]);
            }
        }
    }
}




