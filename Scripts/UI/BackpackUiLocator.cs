using Godot;
using MegaCrit.Sts2.Core.Nodes;

namespace FeltHat.Spirecraft.Scripts.UI
{
    public static class BackpackUiLocator
    {
        public static LapisBackpackWidget Find()
        {
            var globalUi = NRun.Instance?.GlobalUi;
            if (globalUi == null)
            {
                return null;
            }

            return globalUi.FindChild("LapisBackpackWidget", recursive: true, owned: false) as LapisBackpackWidget;
        }
    }
}
