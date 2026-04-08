using Godot;

namespace FeltHat.Spirecraft.Scripts.UI
{
    /// <summary>
    /// Spirecraft 音效播放工具：
    /// - 统一管理路径
    /// - 缺资源时静默跳过，避免报错
    /// - 每次播放创建一次性 AudioStreamPlayer，结束自动释放
    /// </summary>
    public static class SpirecraftSfx
    {
        public const string EnchantCompletePath = "res://audio/spirecraft/enchant_complete.ogg";
        public const string ForgeCompletePath = "res://audio/spirecraft/forge_complete.ogg";
        public const string DisenchantCompletePath = "res://audio/spirecraft/disenchant_complete.ogg";

        public static void PlayEnchantComplete()
        {
            PlayOneShot(EnchantCompletePath);
        }

        public static void PlayForgeComplete()
        {
            PlayOneShot(ForgeCompletePath);
        }

        public static void PlayDisenchantComplete()
        {
            PlayOneShot(DisenchantCompletePath);
        }

        private static void PlayOneShot(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath) || !ResourceLoader.Exists(resourcePath))
            {
                return;
            }

            AudioStream stream = ResourceLoader.Load<AudioStream>(resourcePath);
            if (stream == null)
            {
                return;
            }

            SceneTree tree = Engine.GetMainLoop() as SceneTree;
            Window root = tree?.Root;
            if (root == null)
            {
                return;
            }

            AudioStreamPlayer player = new AudioStreamPlayer
            {
                Stream = stream,
                Bus = "Master",
                Autoplay = false
            };

            root.AddChild(player);
            player.Finished += () =>
            {
                if (GodotObject.IsInstanceValid(player))
                {
                    player.QueueFree();
                }
            };

            player.Play();
        }
    }
}
