// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueContext.cs
// 说明: 对话条件/效果访问世界状态的唯一接缝。
//
// 分层:
//   · IDialogueContext 只承诺旗标与已读; 这是对话系统自己的状态。
//   · 属性/道具/任务用「可选接口」扩展, 宿主只实现自己有的:
//       属性 → IDialogueAttributeContext（建议适配 AttributeStore）
//       道具 → IDialogueItemContext（建议适配背包）
//       任务 → IDialogueQuestContext（建议适配任务模块）
//   这样对话系统不会反向依赖任何玩法模块。
// ============================================================

namespace HYC.Framework.Dialogue
{
    /// <summary>对话上下文的最小契约：旗标 + 已读节点。</summary>
    public interface IDialogueContext
    {
        int GetFlag(string key);
        void SetFlag(string key, int value);
        bool HasSeen(long nodeId);
        void MarkSeen(long nodeId);
    }

    /// <summary>可选：属性阈值（key 用 AttributeKey.Hash 计算）。</summary>
    public interface IDialogueAttributeContext
    {
        int GetAttribute(ulong keyHash);
    }

    /// <summary>可选：道具数量与增减。</summary>
    public interface IDialogueItemContext
    {
        int GetItem(string itemId);
        bool AddItem(string itemId, int delta);
    }

    /// <summary>可选：任务状态。数值语义由宿主定义（0=未接 / 1=进行中 / 2=完成…）。</summary>
    public interface IDialogueQuestContext
    {
        int GetQuestState(string questId);
        bool StartQuest(string questId);
    }

    /// <summary>可选：商店。对话只负责发出「打开商店」意图，交易由宿主模块处理。</summary>
    public interface IDialogueShopContext
    {
        bool OpenShop(string shopId);
    }

    /// <summary>
    /// 默认上下文：把旗标/已读写进 <see cref="DialogueSaveData"/>，
    /// 属性/道具/任务通过委托注入。样例与多数单机项目可直接用这一个类。
    /// </summary>
    public sealed class DialogueContext : IDialogueContext, IDialogueAttributeContext,
        IDialogueItemContext, IDialogueQuestContext, IDialogueShopContext
    {
        public DialogueSaveData Data { get; private set; }

        public System.Func<ulong, int> AttributeProvider;
        public System.Func<string, int> ItemProvider;
        public System.Func<string, int, bool> AddItemProvider;
        public System.Func<string, int> QuestProvider;
        public System.Func<string, bool> StartQuestProvider;
        public System.Func<string, bool> ShopProvider;

        public DialogueContext(DialogueSaveData data)
        {
            Data = data ?? new DialogueSaveData();
        }

        public int GetFlag(string key) => Data.GetFlag(key);

        public void SetFlag(string key, int value) => Data.SetFlag(key, value);

        public bool HasSeen(long nodeId) => Data.HasSeen(nodeId);

        public void MarkSeen(long nodeId) => Data.MarkSeen(nodeId);

        public int GetAttribute(ulong keyHash)
            => AttributeProvider != null ? AttributeProvider(keyHash) : 0;

        public int GetItem(string itemId)
            => ItemProvider != null ? ItemProvider(itemId) : 0;

        public bool AddItem(string itemId, int delta)
            => AddItemProvider != null && AddItemProvider(itemId, delta);

        public int GetQuestState(string questId)
            => QuestProvider != null ? QuestProvider(questId) : 0;

        public bool StartQuest(string questId)
            => StartQuestProvider != null && StartQuestProvider(questId);

        public bool OpenShop(string shopId)
            => ShopProvider != null && ShopProvider(shopId);

        /// <summary>幂等初始化：只有旗标不存在时写默认值，不覆盖玩家进度。</summary>
        public void EnsureFlag(string key, int value)
        {
            Data.SetFlagIfAbsent(key, value);
        }
    }
}
