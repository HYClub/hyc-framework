// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueCatalogAsset.cs
// 说明: 全部对话图的运行期注册表。NPC 配置是 Blob/标量, 只能存 dialogueId,
//       引导期用本资产把「dialogueId → DialogueTreeAsset」建起来。
// ============================================================

namespace HYC.Framework.Dialogue
{
    /// <summary>
    /// 对话目录。与音频总览同构: 一个 Runtime SO 汇总所有对话资产，
    /// 引导期交给 <see cref="DialogueManager.Register(DialogueCatalogAsset)"/>。
    /// </summary>
    public sealed class DialogueCatalogAsset : UnityEngine.ScriptableObject
    {
        public System.Collections.Generic.List<DialogueTreeAsset> trees =
            new System.Collections.Generic.List<DialogueTreeAsset>();

        /// <summary>把目录里非空资产逐条注册。重复调用幂等（后注册覆盖同 id）。</summary>
        public int RegisterAll()
        {
            if (trees == null) return 0;
            var n = 0;
            for (var i = 0; i < trees.Count; i++)
            {
                var t = trees[i];
                if (t == null) continue;
                DialogueManager.Register(t);
                n++;
            }
            return n;
        }
    }
}

