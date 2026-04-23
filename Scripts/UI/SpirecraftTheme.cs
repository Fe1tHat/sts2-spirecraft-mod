using Godot; // 引入 Godot UI 与资源类型（Color、StyleBox、Button、Label 等）。

namespace FeltHat.Spirecraft.Scripts.UI // 主题工具位于 UI 命名空间，供所有界面复用。
{
    /// <summary>
    /// Spirecraft 主题统一入口：
    /// 1) 集中管理字体、边框、按钮贴图路径。
    /// 2) 所有 UI 通过这里应用样式，避免散落硬编码。
    /// 3) 若资源不存在，自动回退到代码内置样式。
    /// </summary>
    public static class SpirecraftTheme // 纯静态工具类：不保存实例状态，只提供样式应用函数。
    {
        // ===== 资源路径（你可替换同名文件） =====
        public const string FontMainPath = "res://Assets/Images/UI/Theme/fonts/ui_main.ttf"; // 主字体路径（新目录）。
        public const string FontMainLegacyPath = "res://images/ui/theme/fonts/ui_main.ttf"; // 主字体旧目录回退。

        public const string PanelFramePath = "res://Assets/Images/UI/Theme/panels/panel_frame.png"; // 面板边框九宫格贴图路径（新目录）。
        public const string PanelFrameLegacyPath = "res://images/ui/theme/panels/panel_frame.png"; // 面板边框旧目录回退。

        public const string ButtonNormalPath = "res://Assets/Images/UI/Theme/buttons/button_normal.png"; // 按钮常态贴图路径（新目录）。
        public const string ButtonHoverPath = "res://Assets/Images/UI/Theme/buttons/button_hover.png"; // 按钮悬停态贴图路径（新目录）。
        public const string ButtonPressedPath = "res://Assets/Images/UI/Theme/buttons/button_pressed.png"; // 按钮按下态贴图路径（新目录）。
        public const string ButtonNormalLegacyPath = "res://images/ui/theme/buttons/button_normal.png"; // 按钮常态旧目录回退。
        public const string ButtonHoverLegacyPath = "res://images/ui/theme/buttons/button_hover.png"; // 按钮悬停旧目录回退。
        public const string ButtonPressedLegacyPath = "res://images/ui/theme/buttons/button_pressed.png"; // 按钮按下旧目录回退。
        public const string BackpackTooltipFramePath = "res://Assets/Images/UI/Theme/backpack_hover/icon_tooltip_frame.png"; // 背包图标悬停提示框专用九宫格（新目录）。
        public const string BackpackTooltipFrameLegacyPath = "res://images/ui/theme/backpack_hover/icon_tooltip_frame.png"; // 背包图标悬停提示框旧目录回退。
        public const string LegacyHoverPanelFramePath = "res://images/ui/theme/backpack_hover/panel_frame.png"; // 背包悬停框旧贴图（回退）。

        // ===== 颜色回退 =====
        private static readonly Color PanelBgColor = new Color(0.545f, 0.545f, 0.545f, 1f); // 无面板贴图时的面板背景色（#8B8B8B）。
        private static readonly Color PanelBorderColor = new Color(0f, 0f, 0f, 1f); // 无面板贴图时的面板描边色（黑色）。

        private static readonly Color ButtonNormalColor = new Color(0.545f, 0.545f, 0.545f, 1f); // 无按钮贴图时的常态色（#8B8B8B）。
        private static readonly Color ButtonHoverColor = new Color(0.60f, 0.60f, 0.60f, 1f); // 无按钮贴图时的悬停色。
        private static readonly Color ButtonPressedColor = new Color(0.48f, 0.48f, 0.48f, 1f); // 无按钮贴图时的按下色。
        private static readonly Color ButtonDangerColor = new Color(0.70f, 0.52f, 0.52f, 1f); // 危险按钮（如丢弃）回退色。

        private static readonly Color TitleColor = new Color(0f, 0f, 0f, 1f); // 标题文字颜色（黑色）。
        private static readonly Color BodyColor = new Color(0f, 0f, 0f, 1f); // 正文文字颜色（黑色）。

        private static FontFile _cachedMainFont; // 字体缓存，避免重复加载资源。

        public static void ApplyPanelContainer(PanelContainer panel) // 给 PanelContainer 应用统一面板风格。
        {
            if (panel == null) // 防御式判空，避免调用方未初始化时抛错。
            {
                return; // 空对象直接返回。
            }

            panel.AddThemeStyleboxOverride("panel", CreatePanelStyle()); // 覆盖 panel 样式为自定义风格。
        }

        public static void ApplyTitleLabel(Label label) // 给标题 Label 应用字体、字号、颜色。
        {
            if (label == null) // 防御式判空。
            {
                return; // 空对象直接返回。
            }

            FontFile font = GetMainFont(); // 获取（或加载）主字体。
            if (font != null) // 仅在字体资源存在时覆盖字体。
            {
                label.AddThemeFontOverride("font", font); // 覆盖标题字体。
            }

            label.AddThemeFontSizeOverride("font_size", 22); // 统一标题字号。
            label.AddThemeColorOverride("font_color", TitleColor); // 统一标题颜色。
        }

        public static void ApplyBodyLabel(Label label) // 给正文 Label 应用字体、字号、颜色。
        {
            if (label == null) // 防御式判空。
            {
                return; // 空对象直接返回。
            }

            FontFile font = GetMainFont(); // 获取（或加载）主字体。
            if (font != null) // 仅在字体资源存在时覆盖字体。
            {
                label.AddThemeFontOverride("font", font); // 覆盖正文字体。
            }

            label.AddThemeFontSizeOverride("font_size", 18); // 统一正文字号。
            label.AddThemeColorOverride("font_color", BodyColor); // 统一正文颜色。
        }

        public static void ApplyActionButton(Button button, bool danger = false) // 给通用动作按钮应用三态样式。
        {
            if (button == null) // 防御式判空。
            {
                return; // 空对象直接返回。
            }

            FontFile font = GetMainFont(); // 获取（或加载）主字体。
            if (font != null) // 仅在字体存在时覆盖。
            {
                button.AddThemeFontOverride("font", font); // 覆盖按钮字体。
            }

            button.AddThemeFontSizeOverride("font_size", 17); // 统一按钮字号。
            button.AddThemeColorOverride("font_color", Colors.Black); // 按钮文字统一黑色。

            // 优先使用贴图九宫格按钮；若没有贴图则使用纯色回退。
            StyleBox normal = CreateButtonStyle(ButtonNormalPath, ButtonNormalLegacyPath, danger ? ButtonDangerColor : ButtonNormalColor); // 生成常态样式。
            StyleBox hover = CreateButtonStyle(ButtonHoverPath, ButtonHoverLegacyPath, danger ? ButtonDangerColor.Lightened(0.14f) : ButtonHoverColor); // 生成悬停样式。
            StyleBox pressed = CreateButtonStyle(ButtonPressedPath, ButtonPressedLegacyPath, danger ? ButtonDangerColor.Darkened(0.18f) : ButtonPressedColor); // 生成按下样式。

            button.AddThemeStyleboxOverride("normal", normal); // 应用常态样式。
            button.AddThemeStyleboxOverride("hover", hover); // 应用悬停样式。
            button.AddThemeStyleboxOverride("pressed", pressed); // 应用按下样式。
            button.AddThemeStyleboxOverride("disabled", CreateFlatBox(new Color(0.50f, 0.50f, 0.50f, 1f), Colors.Black, 0f)); // 应用禁用态样式。
        }

        public static void ApplyChoiceButton(Button button) // 给“选项列表按钮”应用较紧凑的阅读样式。
        {
            ApplyActionButton(button, danger: false); // 先套用通用动作按钮样式。
            button.AddThemeFontSizeOverride("font_size", 16); // 选项按钮字号略小。
            button.AddThemeConstantOverride("h_separation", 10); // 图标与文本间距。
        }

        public static void ApplyOverlayBackdrop(ColorRect backdrop) // 给遮罩层应用统一暗化强度。
        {
            if (backdrop == null) // 防御式判空。
            {
                return; // 空对象直接返回。
            }

            backdrop.Color = new Color(0.02f, 0.03f, 0.05f, 0.78f); // 设置遮罩色。
        }

        public static StyleBox CreateBackpackHoverTipStyle() // 生成背包相关图标悬停提示框样式（背包/附魔青金石/锻造附魔书共用）。
        {
            Texture2D tex = TryLoadTexture(BackpackTooltipFramePath, BackpackTooltipFrameLegacyPath, LegacyHoverPanelFramePath); // 新样式优先，旧样式回退。
            if (tex != null) // 贴图存在时使用九宫格。
            {
                return new StyleBoxTexture
                {
                    Texture = tex,
                    TextureMarginLeft = 8,
                    TextureMarginTop = 8,
                    TextureMarginRight = 8,
                    TextureMarginBottom = 8,
                    ContentMarginLeft = 5,
                    ContentMarginTop = 5,
                    ContentMarginRight = 5,
                    ContentMarginBottom = 5,
                    DrawCenter = true
                };
            }

            return new StyleBoxFlat // 无贴图时回退纯色样式，并保持相同内容边距。
            {
                BgColor = new Color(0.10f, 0.10f, 0.10f, 0.96f),
                BorderColor = Colors.White,
                BorderWidthLeft = 1,
                BorderWidthTop = 1,
                BorderWidthRight = 1,
                BorderWidthBottom = 1,
                ContentMarginLeft = 5,
                ContentMarginTop = 5,
                ContentMarginRight = 5,
                ContentMarginBottom = 5
            };
        }

        private static StyleBox CreatePanelStyle() // 创建面板样式：优先贴图，否则纯色回退。
        {
            Texture2D tex = TryLoadTexture(PanelFramePath, PanelFrameLegacyPath); // 尝试加载面板边框贴图。
            if (tex != null) // 若贴图存在，使用九宫格样式。
            {
                return new StyleBoxTexture // 返回九宫格面板样式。
                {
                    Texture = tex, // 指定面板贴图。
                    TextureMarginLeft = 5, // 左边九宫格切片边距（匹配 248x166 框图：5px）。
                    TextureMarginTop = 5, // 上边九宫格切片边距（匹配 248x166 框图：5px）。
                    TextureMarginRight = 5, // 右边九宫格切片边距（匹配 248x166 框图：5px）。
                    TextureMarginBottom = 5, // 下边九宫格切片边距（匹配 248x166 框图：5px）。
                    ContentMarginLeft = 8, // 内容区域左内边距（细边框下缩小留白）。
                    ContentMarginTop = 6, // 内容区域上内边距（细边框下缩小留白）。
                    ContentMarginRight = 8, // 内容区域右内边距（细边框下缩小留白）。
                    ContentMarginBottom = 6, // 内容区域下内边距（细边框下缩小留白）。
                    DrawCenter = true // 允许绘制中心区域。
                };
            }

            return CreateFlatBox(PanelBgColor, PanelBorderColor, 0f); // 无贴图时回退到纯色框。
        }

        private static StyleBox CreateButtonStyle(string texturePath, string legacyTexturePath, Color fallbackColor) // 创建按钮样式：贴图优先。
        {
            Texture2D tex = TryLoadTexture(texturePath, legacyTexturePath); // 尝试加载按钮状态贴图。
            if (tex != null) // 若贴图存在，使用九宫格按钮样式。
            {
                return new StyleBoxTexture // 返回九宫格按钮样式。
                {
                    Texture = tex, // 指定按钮贴图。
                    TextureMarginLeft = 12, // 左边九宫格切片边距。
                    TextureMarginTop = 12, // 上边九宫格切片边距。
                    TextureMarginRight = 12, // 右边九宫格切片边距。
                    TextureMarginBottom = 12, // 下边九宫格切片边距。
                    ContentMarginLeft = 14, // 内容区域左内边距。
                    ContentMarginTop = 8, // 内容区域上内边距。
                    ContentMarginRight = 14, // 内容区域右内边距。
                    ContentMarginBottom = 8, // 内容区域下内边距。
                    DrawCenter = true // 允许绘制中心区域。
                };
            }

            return CreateFlatBox(fallbackColor, PanelBorderColor, 0f); // 无贴图时用纯色回退。
        }

        private static StyleBoxFlat CreateFlatBox(Color bg, Color border, float radius) // 构造纯色圆角描边样式框。
        {
            StyleBoxFlat box = new StyleBoxFlat // 创建 Flat 样式对象。
            {
                BgColor = bg, // 背景色。
                BorderColor = border, // 边框色。
                BorderWidthLeft = 2, // 左边框宽度。
                BorderWidthTop = 2, // 上边框宽度。
                BorderWidthRight = 2, // 右边框宽度。
                BorderWidthBottom = 2, // 下边框宽度。
                CornerRadiusTopLeft = 0, // 左上圆角（禁用）。
                CornerRadiusTopRight = 0, // 右上圆角（禁用）。
                CornerRadiusBottomLeft = 0, // 左下圆角（禁用）。
                CornerRadiusBottomRight = 0, // 右下圆角（禁用）。
                ContentMarginLeft = 12, // 内容左内边距。
                ContentMarginTop = 8, // 内容上内边距。
                ContentMarginRight = 12, // 内容右内边距。
                ContentMarginBottom = 8 // 内容下内边距。
            };
            return box; // 返回构造好的样式框。
        }

        private static FontFile GetMainFont() // 获取主字体（带缓存）。
        {
            if (_cachedMainFont != null) // 若已缓存，直接返回。
            {
                return _cachedMainFont; // 避免重复加载。
            }

            _cachedMainFont = TryLoadFont(FontMainPath, FontMainLegacyPath); // 首次加载字体并缓存。
            return _cachedMainFont; // 返回字体（可能为 null）。
        }

        private static Texture2D TryLoadTexture(params string[] paths) // 尝试加载贴图资源。
        {
            if (paths == null)
            {
                return null;
            }

            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !ResourceLoader.Exists(path)) // 路径空或资源不存在时。
                {
                    continue;
                }

                Texture2D tex = ResourceLoader.Load<Texture2D>(path);
                if (tex != null)
                {
                    return tex;
                }
            }

            return null; // 返回 null，让上层走回退样式。
        }

        private static FontFile TryLoadFont(params string[] paths) // 尝试加载字体资源。
        {
            if (paths == null)
            {
                return null;
            }

            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !ResourceLoader.Exists(path)) // 路径空或资源不存在时。
                {
                    continue;
                }

                FontFile font = ResourceLoader.Load<FontFile>(path);
                if (font != null)
                {
                    return font;
                }
            }

            return null; // 返回 null，让上层使用默认字体。
        }
    }
}

