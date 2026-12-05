// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueCommands.cs
// 说明: 条件/效果的命令注册表 + 内置命令。
//
// 扩展方式（游戏侧）:
//   [DialogueCommand("reputation", "阵营声望", true, "阵营 key / 阈值")]
//   public sealed class ReputationCondition : IDialogueCondition { ... }
//   运行时自动扫描当前 AppDomain 里带特性的类并注册; 编辑器下拉从
//   DialogueCommandRegistry.GetConditionIds() 取（或 TypeCache）。
//
// 约束:
//   · 条件求值必须同步、只读、可重复调用;
//   · 效果必须幂等; 失败返回 false, 由 Session 决定是否中止（内置命令失败只告警）;
//   · 未注册的命令不静默通过: 条件返回 false, 效果返回 false 并打 Warning。
// ============================================================

namespace HYC.Framework.Dialogue
{
    /// <summary>标记一个条件/效果命令。id 是数据里保存的字符串; displayName 给编辑器下拉。</summary>
    [System.AttributeUsage(System.AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class DialogueCommandAttribute : System.Attribute
    {
        public readonly string id;
        public readonly string displayName;
        public readonly bool isCondition;
        public readonly string paramHint;

        public DialogueCommandAttribute(string id, string displayName, bool isCondition, string paramHint = null)
        {
            this.id = id;
            this.displayName = displayName;
            this.isCondition = isCondition;
            this.paramHint = paramHint;
        }
    }

    public interface IDialogueCondition
    {
        bool Evaluate(IDialogueContext context, DialogueClauseData clause);
    }

    public interface IDialogueEffect
    {
        bool Execute(IDialogueContext context, DialogueEffectData effect, DialogueSession session);
    }

    /// <summary>命令注册表。内置命令在首次访问时注册, 随后扫描程序集里的自定义命令。</summary>
    public static class DialogueCommandRegistry
    {
        private static readonly System.Collections.Generic.Dictionary<string, IDialogueCondition> Conditions =
            new System.Collections.Generic.Dictionary<string, IDialogueCondition>(System.StringComparer.Ordinal);

        private static readonly System.Collections.Generic.Dictionary<string, IDialogueEffect> Effects =
            new System.Collections.Generic.Dictionary<string, IDialogueEffect>(System.StringComparer.Ordinal);

        private static bool s_initialized;

        public static void EnsureInitialized()
        {
            if (s_initialized) return;
            s_initialized = true;

            RegisterCondition("flag", new DialogueFlagCondition());
            RegisterCondition("seen", new DialogueSeenCondition());
            RegisterCondition("attr", new DialogueAttributeCondition());
            RegisterCondition("item", new DialogueItemCondition());
            RegisterCondition("quest", new DialogueQuestCondition());

            RegisterEffect("setFlag", new DialogueSetFlagEffect());
            RegisterEffect("addFlag", new DialogueAddFlagEffect());
            RegisterEffect("giveItem", new DialogueGiveItemEffect());
            RegisterEffect("startQuest", new DialogueStartQuestEffect());
            RegisterEffect("openShop", new DialogueOpenShopEffect());
            RegisterEffect("playSfx", new DialoguePlaySfxEffect());

            ScanAssemblies();
        }

        public static void RegisterCondition(string id, IDialogueCondition condition)
        {
            if (string.IsNullOrEmpty(id) || condition == null) return;
            Conditions[id] = condition;
        }

        public static void RegisterEffect(string id, IDialogueEffect effect)
        {
            if (string.IsNullOrEmpty(id) || effect == null) return;
            Effects[id] = effect;
        }

        public static bool TryGetCondition(string id, out IDialogueCondition condition)
        {
            EnsureInitialized();
            condition = null;
            return !string.IsNullOrEmpty(id) && Conditions.TryGetValue(id, out condition);
        }

        public static bool TryGetEffect(string id, out IDialogueEffect effect)
        {
            EnsureInitialized();
            effect = null;
            return !string.IsNullOrEmpty(id) && Effects.TryGetValue(id, out effect);
        }

        public static string[] GetConditionIds()
        {
            EnsureInitialized();
            var keys = new System.Collections.Generic.List<string>(Conditions.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            return keys.ToArray();
        }

        public static string[] GetEffectIds()
        {
            EnsureInitialized();
            var keys = new System.Collections.Generic.List<string>(Effects.Keys);
            keys.Sort(System.StringComparer.Ordinal);
            return keys.ToArray();
        }

        /// <summary>扫描所有已加载程序集, 注册带 [DialogueCommand] 的类。重复注册覆盖同 id。</summary>
        public static void ScanAssemblies()
        {
            var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            for (var a = 0; a < assemblies.Length; a++)
            {
                System.Type[] types;
                try { types = assemblies[a].GetTypes(); }
                catch { continue; }

                for (var i = 0; i < types.Length; i++)
                {
                    var type = types[i];
                    if (type == null || type.IsAbstract || type.IsInterface) continue;
                    var attr = (DialogueCommandAttribute)System.Attribute.GetCustomAttribute(
                        type, typeof(DialogueCommandAttribute), false);
                    if (attr == null || string.IsNullOrEmpty(attr.id)) continue;

                    try
                    {
                        var instance = System.Activator.CreateInstance(type);
                        if (attr.isCondition && instance is IDialogueCondition c) Conditions[attr.id] = c;
                        else if (!attr.isCondition && instance is IDialogueEffect e) Effects[attr.id] = e;
                    }
                    catch (System.Exception ex)
                    {
                        UnityEngine.Debug.LogWarning("[Dialogue] 命令实例化失败 " + type.FullName + ": " + ex.Message);
                    }
                }
            }
        }

        internal static bool Compare(int value, DialogueCompareOp op, int expected)
        {
            switch (op)
            {
                case DialogueCompareOp.Equal: return value == expected;
                case DialogueCompareOp.NotEqual: return value != expected;
                case DialogueCompareOp.Greater: return value > expected;
                case DialogueCompareOp.GreaterOrEqual: return value >= expected;
                case DialogueCompareOp.Less: return value < expected;
                case DialogueCompareOp.LessOrEqual: return value <= expected;
                case DialogueCompareOp.Has: return value > 0;
                default: return false;
            }
        }
    }

    // ==================== 内置条件 ====================

    [DialogueCommand("flag", "旗标", true, "旗标 key / 比较 / 值")]
    public sealed class DialogueFlagCondition : IDialogueCondition
    {
        public bool Evaluate(IDialogueContext context, DialogueClauseData clause)
        {
            if (context == null || clause == null || string.IsNullOrEmpty(clause.key)) return false;
            return DialogueCommandRegistry.Compare(context.GetFlag(clause.key), clause.op, clause.value);
        }
    }

    [DialogueCommand("seen", "已读节点", true, "节点 id（long）")]
    public sealed class DialogueSeenCondition : IDialogueCondition
    {
        public bool Evaluate(IDialogueContext context, DialogueClauseData clause)
        {
            if (context == null || clause == null || string.IsNullOrEmpty(clause.key)) return false;
            long nodeId;
            if (!long.TryParse(clause.key, out nodeId)) return false;
            var seen = context.HasSeen(nodeId);
            return clause.op == DialogueCompareOp.NotEqual ? !seen : seen;
        }
    }

    [DialogueCommand("attr", "属性", true, "属性 key / 比较 / 值")]
    public sealed class DialogueAttributeCondition : IDialogueCondition
    {
        public bool Evaluate(IDialogueContext context, DialogueClauseData clause)
        {
            var c = context as IDialogueAttributeContext;
            if (c == null || clause == null || string.IsNullOrEmpty(clause.key)) return false;
            var hash = HYC.Framework.Attr.AttributeKey.Hash(clause.key);
            return DialogueCommandRegistry.Compare(c.GetAttribute(hash), clause.op, clause.value);
        }
    }

    [DialogueCommand("item", "道具", true, "道具 id / 比较 / 数量")]
    public sealed class DialogueItemCondition : IDialogueCondition
    {
        public bool Evaluate(IDialogueContext context, DialogueClauseData clause)
        {
            var c = context as IDialogueItemContext;
            if (c == null || clause == null || string.IsNullOrEmpty(clause.key)) return false;
            return DialogueCommandRegistry.Compare(c.GetItem(clause.key), clause.op, clause.value);
        }
    }

    [DialogueCommand("quest", "任务状态", true, "任务 id / 比较 / 状态值")]
    public sealed class DialogueQuestCondition : IDialogueCondition
    {
        public bool Evaluate(IDialogueContext context, DialogueClauseData clause)
        {
            var c = context as IDialogueQuestContext;
            if (c == null || clause == null || string.IsNullOrEmpty(clause.key)) return false;
            return DialogueCommandRegistry.Compare(c.GetQuestState(clause.key), clause.op, clause.value);
        }
    }

    // ==================== 内置效果 ====================

    [DialogueCommand("setFlag", "设置旗标", false, "旗标 key / 值")]
    public sealed class DialogueSetFlagEffect : IDialogueEffect
    {
        public bool Execute(IDialogueContext context, DialogueEffectData effect, DialogueSession session)
        {
            if (context == null || effect == null || string.IsNullOrEmpty(effect.key)) return false;
            context.SetFlag(effect.key, effect.value);
            return true;
        }
    }

    [DialogueCommand("addFlag", "增加旗标", false, "旗标 key / 增量")]
    public sealed class DialogueAddFlagEffect : IDialogueEffect
    {
        public bool Execute(IDialogueContext context, DialogueEffectData effect, DialogueSession session)
        {
            if (context == null || effect == null || string.IsNullOrEmpty(effect.key)) return false;
            context.SetFlag(effect.key, context.GetFlag(effect.key) + effect.value);
            return true;
        }
    }

    [DialogueCommand("giveItem", "给予道具", false, "道具 id / 数量")]
    public sealed class DialogueGiveItemEffect : IDialogueEffect
    {
        public bool Execute(IDialogueContext context, DialogueEffectData effect, DialogueSession session)
        {
            var c = context as IDialogueItemContext;
            if (c == null || effect == null || string.IsNullOrEmpty(effect.key)) return false;
            return c.AddItem(effect.key, effect.value);
        }
    }

    [DialogueCommand("startQuest", "接取任务", false, "任务 id")]
    public sealed class DialogueStartQuestEffect : IDialogueEffect
    {
        public bool Execute(IDialogueContext context, DialogueEffectData effect, DialogueSession session)
        {
            var c = context as IDialogueQuestContext;
            if (c == null || effect == null || string.IsNullOrEmpty(effect.key)) return false;
            return c.StartQuest(effect.key);
        }
    }

    [DialogueCommand("openShop", "打开商店", false, "商店 id")]
    public sealed class DialogueOpenShopEffect : IDialogueEffect
    {
        public bool Execute(IDialogueContext context, DialogueEffectData effect, DialogueSession session)
        {
            var c = context as IDialogueShopContext;
            if (c == null || effect == null || string.IsNullOrEmpty(effect.key)) return false;
            return c.OpenShop(effect.key);
        }
    }

    [DialogueCommand("playSfx", "播放音效", false, "音频引用 clip:/wwise:")]
    public sealed class DialoguePlaySfxEffect : IDialogueEffect
    {
        public bool Execute(IDialogueContext context, DialogueEffectData effect, DialogueSession session)
        {
            if (effect == null || string.IsNullOrEmpty(effect.key)) return false;
            HYC.Framework.Audio.Audio.Play(effect.key, HYC.Framework.Audio.AudioChannelId.Sfx);
            return true;
        }
    }
}
