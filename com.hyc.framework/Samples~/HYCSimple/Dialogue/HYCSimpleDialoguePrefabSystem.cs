// =============================================================================
//  HYCSimple · Dialogue 示例 · UIManager + Addressables 正式链路
//  与 Embedded 版共用 Binder/会话逻辑，只改 PrefabKey 与打开方式：
//    UIManager.Open<HYCSimpleDialoguePrefabSystem>(Dialog 层, ..., session)
//  Prefab 由 Create UI Prefab 生成并登记地址 UI/Dialogue/HYCSimpleDialogue。
// =============================================================================

namespace HYC.Simple
{
    [Unity.Entities.DisableAutoCreation]
    public sealed partial class HYCSimpleDialoguePrefabSystem
        : HYCSimpleDialogueDialogSystem
    {
        public override string PrefabKey => HYCSimpleDialogueHyUi.PrefabAddress;

        // 示例用键盘/按钮驱动，不依赖 UIManager 的 UI 热键；避免示例工程没有 UI action map 时刷 HOTKEY-001。
        public override bool Focusable => false;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            if (args != null && args.Length > 0 && args[0] is HYC.Framework.Dialogue.DialogueSession session)
                Attach(session);
        }

        public override void ClosePanel()
        {
            base.ClosePanel();
            Close();
        }
    }
}



