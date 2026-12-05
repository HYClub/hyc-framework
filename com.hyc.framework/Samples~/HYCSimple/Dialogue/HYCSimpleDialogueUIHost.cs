// =============================================================================
//  HYCSimple · Dialogue 示例 · HYC UI Host
//  仅作为 AbsUISystem.Open(Type, parent, view, args) 的父系统；本身不加载 prefab。
// =============================================================================

namespace HYC.Simple
{
    [Unity.Entities.DisableAutoCreation]
    public sealed partial class HYCSimpleDialogueUIHost : HYC.Framework.UI.AbsUISystem
    {
        public override string PrefabKey => null;
    }
}


