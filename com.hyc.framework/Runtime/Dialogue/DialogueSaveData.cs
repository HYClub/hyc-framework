// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueSaveData.cs
// 说明: 对话持久化状态（旗标 + 已读节点）。
//
// 只存「世界状态里属于对话的那一部分」:
//   · 旗标是 string→int, 任务/商店等业务状态仍由宿主自己的模块维护;
//   · seenNodes 用于「第一次 / 又见面了」变体;
//   · 用 List 存 Dictionary, 因为 JsonUtility 不支持 Dictionary, 而 SaveManager
//     默认 Newtonsoft 虽然支持, 但保持序列化器可换（JsonUtility 兜底）更稳。
// ============================================================

namespace HYC.Framework.Dialogue
{
    [System.Serializable]
    public sealed class DialogueSaveData
    {
        public int version = 1;

        public System.Collections.Generic.List<string> flagKeys =
            new System.Collections.Generic.List<string>();

        public System.Collections.Generic.List<int> flagValues =
            new System.Collections.Generic.List<int>();

        public System.Collections.Generic.List<long> seenNodes =
            new System.Collections.Generic.List<long>();

        public int GetFlag(string key)
        {
            if (string.IsNullOrEmpty(key) || flagKeys == null || flagValues == null) return 0;
            for (var i = 0; i < flagKeys.Count; i++)
                if (string.Equals(flagKeys[i], key, System.StringComparison.Ordinal))
                    return i < flagValues.Count ? flagValues[i] : 0;
            return 0;
        }

        public bool HasFlag(string key)
        {
            if (string.IsNullOrEmpty(key) || flagKeys == null) return false;
            for (var i = 0; i < flagKeys.Count; i++)
                if (string.Equals(flagKeys[i], key, System.StringComparison.Ordinal))
                    return true;
            return false;
        }

        public void SetFlagIfAbsent(string key, int value)
        {
            if (!HasFlag(key)) SetFlag(key, value);
        }

        public void SetFlag(string key, int value)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (flagKeys == null) flagKeys = new System.Collections.Generic.List<string>();
            if (flagValues == null) flagValues = new System.Collections.Generic.List<int>();
            for (var i = 0; i < flagKeys.Count; i++)
            {
                if (!string.Equals(flagKeys[i], key, System.StringComparison.Ordinal)) continue;
                while (flagValues.Count <= i) flagValues.Add(0);
                flagValues[i] = value;
                return;
            }
            flagKeys.Add(key);
            while (flagValues.Count < flagKeys.Count) flagValues.Add(0);
            flagValues[flagKeys.Count - 1] = value;
        }

        public bool HasSeen(long nodeId)
        {
            if (seenNodes == null) return false;
            for (var i = 0; i < seenNodes.Count; i++)
                if (seenNodes[i] == nodeId) return true;
            return false;
        }

        public void MarkSeen(long nodeId)
        {
            if (nodeId == 0) return;
            if (seenNodes == null) seenNodes = new System.Collections.Generic.List<long>();
            if (!HasSeen(nodeId)) seenNodes.Add(nodeId);
        }
    }

    /// <summary>SaveManager 的薄封装。读一次、改内存、择机落盘。</summary>
    public static class DialogueSaveService
    {
        public static DialogueSaveData LoadOrCreate()
        {
            var data = HYC.Framework.Save.SaveManager.Get<DialogueSaveData>();
            return data ?? new DialogueSaveData();
        }

        public static void Save(DialogueSaveData data)
        {
            if (data == null) return;
            HYC.Framework.Save.SaveManager.Save(data);
        }

        public static void Delete() => HYC.Framework.Save.SaveManager.Delete<DialogueSaveData>();
    }
}
