using FeltHat.Spirecraft.Scripts.Currency;
using Godot;
using MegaCrit.Sts2.addons.mega_text;

namespace FeltHat.Spirecraft.Scripts.UI
{
    /// <summary>
    /// 顶栏青金石显示控件。
    /// - 显示图标 + 数量
    /// - 监听 LapisCurrency.AmountChanged 自动刷新
    /// </summary>
    public partial class NTopBarLapis : Control
    {
        // 运行时资源路径（游戏内等效为 res://mods/FeltHat_Spirecraft/...）。
        public const string DefaultIconPath = "res://mods/FeltHat_Spirecraft/images/ui/topbar/lapis_lazuli.png";

        private MegaLabel _valueLabel;

        // 方法逻辑：_Ready。
        public override void _Ready()
        {
            BuildUiIfNeeded();
            UpdateValue(LapisCurrency.Amount);
            LapisCurrency.AmountChanged += UpdateValue;
        }

        // 方法逻辑：_ExitTree。
        public override void _ExitTree()
        {
            LapisCurrency.AmountChanged -= UpdateValue;
        }

        // 构建内容：BuildUiIfNeeded。
        private void BuildUiIfNeeded()
        {
            if (GetNodeOrNull("Row") != null)
            {
                return;
            }

            var row = new HBoxContainer
            {
                Name = "Row",
                MouseFilter = MouseFilterEnum.Ignore,
            };
            row.AddThemeConstantOverride("separation", 6);
            AddChild(row);

            var icon = new TextureRect
            {
                Name = "Icon",
                MouseFilter = MouseFilterEnum.Ignore,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(36f, 36f),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            };

            if (ResourceLoader.Exists(DefaultIconPath))
            {
                icon.Texture = ResourceLoader.Load<Texture2D>(DefaultIconPath);
            }

            _valueLabel = new MegaLabel
            {
                Name = "Value",
                MouseFilter = MouseFilterEnum.Ignore,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            };
            _valueLabel.SetTextAutoSize("0");

            row.AddChild(icon);
            row.AddChild(_valueLabel);

            TooltipText = "青金石";
            MouseFilter = MouseFilterEnum.Ignore;
        }

        // 更新逻辑：UpdateValue。
        private void UpdateValue(int amount)
        {
            if (_valueLabel != null)
            {
                _valueLabel.SetTextAutoSize(amount.ToString());
            }
        }
    }
}

