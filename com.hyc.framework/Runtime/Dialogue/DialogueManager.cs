// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueManager.cs
// 说明: 对话树的全局注册表 + 当前会话入口。
//
// 身份: dialogueId 是 long（工厂派发），不是资产路径/名字。
// 生命周期: 引导期 Register(catalog); 交互时 Start(dialogueId); OnEnd 自动清空 Session。
// 注意: 这是进程级静态单例, 与 Config/BT/Loc 的 Manager 风格一致;
//       宿主不要用示例 System 偷偷覆盖它（见 Samples~ 的 CanTakeOver 约定）。
// ============================================================

namespace HYC.Framework.Dialogue
{
    public static class DialogueManager
    {
        private static readonly System.Collections.Generic.Dictionary<long, DialogueTreeAsset> Trees =
            new System.Collections.Generic.Dictionary<long, DialogueTreeAsset>();

        public static DialogueSession Session { get; private set; }

        public static int RegisteredCount => Trees.Count;

        public static void Register(DialogueCatalogAsset catalog)
        {
            if (catalog == null) return;
            catalog.RegisterAll();
        }

        public static void Register(DialogueTreeAsset tree)
        {
            if (tree == null) return;
            if (tree.dialogueId == 0)
            {
                UnityEngine.Debug.LogError("[Dialogue] 对话 dialogueId=0，拒绝注册: " + tree.name +
                                           "（请走 DialogueAssetFactory 创建）");
                return;
            }

            if (Trees.ContainsKey(tree.dialogueId) && Trees[tree.dialogueId] != tree)
                UnityEngine.Debug.LogWarning("[Dialogue] dialogueId 重复，后注册覆盖: " + tree.dialogueId);
            Trees[tree.dialogueId] = tree;
        }

        public static void Unregister(long dialogueId) => Trees.Remove(dialogueId);

        public static void UnregisterAll()
        {
            if (Session != null && !Session.IsFinished) Session.Stop();
            Session = null;
            Trees.Clear();
        }

        public static bool TryGetTree(long dialogueId, out DialogueTreeAsset tree)
            => Trees.TryGetValue(dialogueId, out tree) && tree != null;

        public static DialogueTreeAsset GetTree(long dialogueId)
        {
            DialogueTreeAsset tree;
            return Trees.TryGetValue(dialogueId, out tree) ? tree : null;
        }

        /// <summary>按 dialogueId 开始。找不到树返回 null 并打 Error。</summary>
        public static DialogueSession Start(long dialogueId, string entryTag = "default",
            IDialogueContext context = null, int seed = 0)
        {
            DialogueTreeAsset tree;
            if (!Trees.TryGetValue(dialogueId, out tree) || tree == null)
            {
                UnityEngine.Debug.LogError("[Dialogue] 对话未注册: " + dialogueId +
                                           "（引导期调用 DialogueManager.Register(catalog)）");
                return null;
            }
            return Start(tree, entryTag, context, seed);
        }

        /// <summary>直接用资产开始（编辑器试运行 / 内存样例用）。</summary>
        public static DialogueSession Start(DialogueTreeAsset tree, string entryTag = "default",
            IDialogueContext context = null, int seed = 0)
        {
            if (tree == null) return null;
            if (Session != null && !Session.IsFinished) Session.Stop();

            var session = new DialogueSession(tree, context ?? new DialogueContext(DialogueSaveService.LoadOrCreate()), seed);
            Session = session;
            session.OnEnd += _ =>
            {
                if (Session == session) Session = null;
            };
            session.Begin(entryTag);
            return session;
        }

        public static void Stop()
        {
            if (Session != null && !Session.IsFinished) Session.Stop();
            Session = null;
        }
    }
}
