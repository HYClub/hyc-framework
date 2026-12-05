// ============================================================
// HYC Framework - NPC 模块(Runtime)
// 文件: Runtime/NPC/NpcProfileAsset.cs
// 说明: NPC 档案。身份 npcId 是 long（工厂派发），对话引用 dialogueId 也是 long。
//
// 为什么不是 [CfgAsset] 配置行:
//   样例要零资产依赖直接跑; 真实项目当然可以把它换成配置模板生成的行。
//   这个 Runtime SO 保持与配置管线同构的字段集合（名字/头衔/对话/半径/商店/日程），
//   迁移时只换取值来源, 不改对话系统。
// ============================================================

namespace HYC.Framework.NPC
{
    public sealed class NpcProfileAsset : UnityEngine.ScriptableObject
    {
        [UnityEngine.Header("身份")]
        public long npcId;
        public string displayName = "新 NPC";

        [UnityEngine.Header("本地化")]
        public string nameLocKey;
        public string fallbackName = "新 NPC";
        public string titleLocKey;
        public string fallbackTitle;
        public string promptLocKey = "npc/interact";
        public string fallbackPrompt = "交谈";

        [UnityEngine.Header("对话")]
        public long dialogueId;
        public string defaultEntry = "default";

        [UnityEngine.Header("交互")]
        [UnityEngine.Min(0.1f)] public float interactRadius = 2.4f;
        public float facingAngle = 70f;

        [UnityEngine.Header("表现")]
        public string portrait;
        public string voiceSet;

        public string ResolvedName =>
            HYC.Framework.Dialogue.DialogueText.Resolve(nameLocKey, fallbackName);

        public string ResolvedTitle =>
            HYC.Framework.Dialogue.DialogueText.Resolve(titleLocKey, fallbackTitle);

        public string ResolvedPrompt =>
            HYC.Framework.Dialogue.DialogueText.Resolve(promptLocKey, fallbackPrompt);
    }
}

