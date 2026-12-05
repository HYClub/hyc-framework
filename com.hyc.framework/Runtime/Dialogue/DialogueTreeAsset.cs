// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueTreeAsset.cs
// 说明: 对话图资产与节点/边/选项/条件/效果的数据定义。
//
// 设计要点:
//   · 对话是「等待型、可分支、可持久化」的内容, 资产放 Runtime ScriptableObject,
//     不参与 Blob 烘焙 —— 理由与天赋树相同(见 Documentation~/53-天赋树.md)。
//   · 节点用强类型字段, 不用 BT 的 Float/Long/String 参数池: 对话字段异构,
//     参数槽约定会在作者与运行时之间制造隐性耦合。
//   · 边保存「语义端口」而不是选项下标: 选项重排/插入/删除不会让连线错位。
//   · 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Dialogue
{
    /// <summary>对话节点类型。顺序即编辑器节点菜单顺序, 新增类型只能追加在末尾。</summary>
    public enum DialogueNodeKind : byte
    {
        Entry = 0,
        Line = 1,
        Choice = 2,
        Condition = 3,
        Action = 4,
        Jump = 5,
        Random = 6,
        End = 7,
    }

    /// <summary>条件比较运算符。</summary>
    public enum DialogueCompareOp : byte
    {
        Equal = 0,
        NotEqual = 1,
        Greater = 2,
        GreaterOrEqual = 3,
        Less = 4,
        LessOrEqual = 5,
        Has = 6,
    }

    /// <summary>
    /// 语义端口常量。边只认这些字符串, 不认下标:
    /// <c>next</c> / <c>true</c> / <c>false</c> / <c>choice:&lt;choiceId&gt;</c> / <c>random:&lt;optionId&gt;</c>。
    /// </summary>
    public static class DialoguePorts
    {
        public const string Next = "next";
        public const string True = "true";
        public const string False = "false";

        public static string Choice(string choiceId) => "choice:" + choiceId;
        public static string Random(string optionId) => "random:" + optionId;

        public static bool TryParseChoice(string port, out string choiceId)
        {
            choiceId = null;
            if (string.IsNullOrEmpty(port) || !port.StartsWith("choice:", System.StringComparison.Ordinal))
                return false;
            choiceId = port.Substring("choice:".Length);
            return !string.IsNullOrEmpty(choiceId);
        }

        public static bool TryParseRandom(string port, out string optionId)
        {
            optionId = null;
            if (string.IsNullOrEmpty(port) || !port.StartsWith("random:", System.StringComparison.Ordinal))
                return false;
            optionId = port.Substring("random:".Length);
            return !string.IsNullOrEmpty(optionId);
        }
    }

    /// <summary>
    /// 一段对话图。可含多个入口 tag（default / after_quest / angry…），
    /// 由 NPC 配置或任务状态选择；入口没有 tag 时回落 <c>default</c>。
    /// </summary>
    public sealed class DialogueTreeAsset : UnityEngine.ScriptableObject
    {
        [UnityEngine.Header("标识")]
        public long dialogueId;
        public string displayName;
        /// <summary>用户自定义叙事分组（主线 / 支线 / 功能 / 未归档…）；左侧资源树按它分组。</summary>
        public string group = "未归档";

        [UnityEngine.Header("入口")]
        public System.Collections.Generic.List<DialogueEntryData> entries =
            new System.Collections.Generic.List<DialogueEntryData>();

        [UnityEngine.Header("图")]
        public System.Collections.Generic.List<DialogueNodeData> nodes =
            new System.Collections.Generic.List<DialogueNodeData>();

        public System.Collections.Generic.List<DialogueEdgeData> edges =
            new System.Collections.Generic.List<DialogueEdgeData>();

        /// <summary>反序列化/旧资产兜底：确保列表非 null。</summary>
        public void EnsureLists()
        {
            if (entries == null) entries = new System.Collections.Generic.List<DialogueEntryData>();
            if (nodes == null) nodes = new System.Collections.Generic.List<DialogueNodeData>();
            if (edges == null) edges = new System.Collections.Generic.List<DialogueEdgeData>();
        }

        /// <summary>按 nodeId 找节点（线性；对话图规模小，避免维护额外索引）。</summary>
        public DialogueNodeData FindNode(long nodeId)
        {
            if (nodes == null) return null;
            for (var i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n != null && n.nodeId == nodeId) return n;
            }
            return null;
        }

        /// <summary>按入口 tag 找入口；空 tag 视为 <c>default</c>。找不到返回 null。</summary>
        public DialogueEntryData FindEntry(string tag)
        {
            if (entries == null) return null;
            if (string.IsNullOrEmpty(tag)) tag = "default";
            for (var i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e != null && string.Equals(e.tag, tag, System.StringComparison.Ordinal))
                    return e;
            }
            return null;
        }

        /// <summary>第一个 <c>default</c> 入口；没有则第一个入口。编辑器/试运行兜底用。</summary>
        public DialogueEntryData FirstEntry()
        {
            var def = FindEntry("default");
            if (def != null) return def;
            return entries != null && entries.Count > 0 ? entries[0] : null;
        }

        /// <summary>确保存在一个 default 入口；不覆盖已有入口。</summary>
        public DialogueEntryData EnsureDefaultEntry(long entryNodeId)
        {
            var e = FindEntry("default");
            if (e != null) return e;
            e = new DialogueEntryData { tag = "default", nodeId = entryNodeId };
            if (entries == null) entries = new System.Collections.Generic.List<DialogueEntryData>();
            entries.Add(e);
            return e;
        }

        /// <summary>找从某节点某端口出发的第一条边；没有返回 null。</summary>
        public DialogueEdgeData FindEdge(long fromNodeId, string fromPort)
        {
            if (edges == null) return null;
            for (var i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                if (e != null && e.fromNodeId == fromNodeId
                    && string.Equals(e.fromPort, fromPort, System.StringComparison.Ordinal))
                    return e;
            }
            return null;
        }
    }

    /// <summary>入口：tag → 节点 id。一个 tag 只应有一条（校验会查重）。</summary>
    [System.Serializable]
    public sealed class DialogueEntryData
    {
        public string tag = "default";
        public long nodeId;
    }

    /// <summary>节点：强类型字段, 按 kind 使用其中一部分。</summary>
    [System.Serializable]
    public sealed class DialogueNodeData
    {
        public long nodeId;
        public DialogueNodeKind kind;
        public UnityEngine.Vector2 position;
        public string title = "新节点";
        [UnityEngine.TextArea(2, 5)] public string note;

        // Line / Choice
        public string speakerId;
        public string speakerName;
        public string locKey;
        [UnityEngine.TextArea(2, 5)] public string fallbackText;
        public string voice;
        public string portrait;

        // Choice
        public System.Collections.Generic.List<DialogueChoiceData> choices =
            new System.Collections.Generic.List<DialogueChoiceData>();

        // Condition
        public System.Collections.Generic.List<DialogueClauseData> conditions =
            new System.Collections.Generic.List<DialogueClauseData>();

        // Action
        public System.Collections.Generic.List<DialogueEffectData> effects =
            new System.Collections.Generic.List<DialogueEffectData>();

        // Random
        public System.Collections.Generic.List<DialogueRandomOptionData> randomOptions =
            new System.Collections.Generic.List<DialogueRandomOptionData>();

        // Jump
        public long targetDialogueId;
        public string targetEntry = "default";

        // End
        public string resultTag;
    }

    /// <summary>边：语义端口 → 目标节点。</summary>
    [System.Serializable]
    public sealed class DialogueEdgeData
    {
        public long fromNodeId;
        public string fromPort = DialoguePorts.Next;
        public long toNodeId;
    }

    /// <summary>选项。choiceId 在对话内唯一, 边通过 <c>choice:&lt;id&gt;</c> 引用它。</summary>
    [System.Serializable]
    public sealed class DialogueChoiceData
    {
        public string choiceId;
        public string locKey;
        [UnityEngine.TextArea(2, 4)] public string fallbackText;
        public System.Collections.Generic.List<DialogueClauseData> conditions =
            new System.Collections.Generic.List<DialogueClauseData>();
        public System.Collections.Generic.List<DialogueEffectData> effects =
            new System.Collections.Generic.List<DialogueEffectData>();
    }

    /// <summary>条件子句。source 对应注册的命令 id（flag / seen / attr / item / quest …）。</summary>
    [System.Serializable]
    public sealed class DialogueClauseData
    {
        public string source = "flag";
        public string key;
        public DialogueCompareOp op = DialogueCompareOp.GreaterOrEqual;
        public int value;
    }

    /// <summary>效果命令。按顺序执行, 必须幂等。</summary>
    [System.Serializable]
    public sealed class DialogueEffectData
    {
        public string command = "setFlag";
        public string key;
        public int value = 1;
        public string text;
    }

    /// <summary>随机出口。weight ≤ 0 视为禁用；总权重为 0 时走 no_random。</summary>
    [System.Serializable]
    public sealed class DialogueRandomOptionData
    {
        public string optionId;
        public int weight = 1;
    }
}


