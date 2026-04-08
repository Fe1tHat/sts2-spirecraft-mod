using System.Collections.Generic;
using System.Threading.Tasks;
using FeltHat.Spirecraft.Scripts.UI;
using Godot;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace FeltHat.Spirecraft.Scripts.RestSite
{
    public partial class EnchantChoiceOverlay : Control, IOverlayScreen, IScreenContext
    {
        private readonly List<EnchantChoice> _choices;
        private readonly int _lapisAmount;
        private readonly TaskCompletionSource<EnchantChoice> _completion = new TaskCompletionSource<EnchantChoice>();
        private CenterContainer _centerRoot;
        private bool _reopenMapOnClose;

        public NetScreenType ScreenType => NetScreenType.CardSelection;
        public bool UseSharedBackstop => true;
        public Control DefaultFocusedControl => null;

        private EnchantChoiceOverlay(List<EnchantChoice> choices, int lapisAmount)
        {
            _choices = choices;
            _lapisAmount = lapisAmount;
        }

        public static async Task<EnchantChoice> PickAsync(List<EnchantChoice> choices, int lapisAmount)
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

                EnchantChoiceOverlay overlay = new EnchantChoiceOverlay(choices, lapisAmount);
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
                Cancel();
                GetViewport()?.SetInputAsHandled();
            }
        }

        private void BuildUi()
        {
            SetAnchorsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Stop;

            ColorRect backdrop = new ColorRect
            {
                Color = new Color(0f, 0f, 0f, 0.68f)
            };
            SpirecraftTheme.ApplyOverlayBackdrop(backdrop);
            backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
            this.AddChildSafely(backdrop);

            _centerRoot = new CenterContainer();
            _centerRoot.SetAnchorsPreset(LayoutPreset.FullRect);
            this.AddChildSafely(_centerRoot);

            PanelContainer panel = new PanelContainer
            {
                CustomMinimumSize = new Vector2(860f, 0f),
                SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                SizeFlagsVertical = SizeFlags.ShrinkCenter
            };
            SpirecraftTheme.ApplyPanelContainer(panel);
            _centerRoot.AddChildSafely(panel);

            MarginContainer margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 24);
            margin.AddThemeConstantOverride("margin_top", 18);
            margin.AddThemeConstantOverride("margin_right", 24);
            margin.AddThemeConstantOverride("margin_bottom", 18);
            panel.AddChildSafely(margin);

            VBoxContainer root = new VBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            root.AddThemeConstantOverride("separation", 8);
            margin.AddChildSafely(root);

            Label title = new Label
            {
                Text = "选择一本附魔书",
                HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            SpirecraftTheme.ApplyTitleLabel(title);
            root.AddChildSafely(title);

            root.AddChildSafely(new HSeparator());

            VBoxContainer choiceList = new VBoxContainer
            {
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkBegin
            };
            choiceList.AddThemeConstantOverride("separation", 8);
            root.AddChildSafely(choiceList);

            for (int i = 0; i < _choices.Count; i++)
            {
                int idx = i;
                EnchantChoice choice = _choices[i];
                EnchantmentModel previewEnchantment = choice.BuildPreviewEnchantment();

                string titleText = FormatChoiceTitle(previewEnchantment, choice.Amount);
                string descText = previewEnchantment.DynamicDescription.GetFormattedText();
                bool affordable = _lapisAmount >= choice.Cost;
                string buttonText = $"{titleText}\n{descText}";

                Button button = new Button
                {
                    Text = buttonText,
                    Icon = previewEnchantment.Icon,
                    ExpandIcon = true,
                    IconAlignment = HorizontalAlignment.Left,
                    Alignment = HorizontalAlignment.Left,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    CustomMinimumSize = new Vector2(0f, 102f),
                    SizeFlagsHorizontal = SizeFlags.ExpandFill,
                    Disabled = !affordable
                };
                SpirecraftTheme.ApplyChoiceButton(button);

                button.Connect(BaseButton.SignalName.ButtonUp, Callable.From(() => Select(idx)));
                button.Connect(Control.SignalName.MouseEntered, Callable.From(() => ShowChoiceHoverTips(button, previewEnchantment)));
                button.Connect(Control.SignalName.MouseExited, Callable.From(() => HideChoiceHoverTips(button)));
                choiceList.AddChildSafely(button);
            }
        }

        private static void ShowChoiceHoverTips(Control owner, EnchantmentModel previewEnchantment)
        {
            NHoverTipSet.CreateAndShow(owner, previewEnchantment.HoverTips, HoverTip.GetHoverTipAlignment(owner));
        }

        private static void HideChoiceHoverTips(Control owner)
        {
            NHoverTipSet.Remove(owner);
        }

        private void Select(int index)
        {
            if (!_completion.Task.IsCompleted)
            {
                _completion.SetResult(_choices[index]);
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

        private static string FormatChoiceTitle(EnchantmentModel previewEnchantment, int level)
        {
            string raw = previewEnchantment?.Title.GetFormattedText() ?? string.Empty;
            int idxCn = raw.IndexOf('（');
            int idxEn = raw.IndexOf('(');
            int idx = -1;
            if (idxCn >= 0 && idxEn >= 0)
            {
                idx = idxCn < idxEn ? idxCn : idxEn;
            }
            else if (idxCn >= 0)
            {
                idx = idxCn;
            }
            else if (idxEn >= 0)
            {
                idx = idxEn;
            }

            string baseName = idx >= 0 ? raw[..idx].Trim() : raw.Trim();
            if (string.IsNullOrEmpty(baseName))
            {
                baseName = raw;
            }

            return $"{baseName}{ToRoman(level)}";
        }

        private static string ToRoman(int value)
        {
            return value switch
            {
                1 => "I",
                2 => "II",
                3 => "III",
                4 => "IV",
                5 => "V",
                6 => "VI",
                7 => "VII",
                8 => "VIII",
                9 => "IX",
                10 => "X",
                _ => value.ToString()
            };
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
    }
}
