// ============================================================
// HYC Framework - Dialogue 模块(Editor)
// 文件: Editor/Dialogue/DialogueValidator.cs
// 说明: 对话图结构/文案/命令校验。编辑器底栏与菜单共用同一份实现。
//
// 只做「作者能改的静态问题」: 入口、连线、端口、选项、跳转目标、文案 key、
// 命令是否注册、可达性。运行期 Session 仍会做最后一道防线（缺节点/缺边）。
// ============================================================

namespace HYC.Framework.Dialogue.Editor
{
    public enum DialogueIssueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2,
    }

    public sealed class DialogueIssue
    {
        public DialogueIssueSeverity severity;
        public string message;
        public long nodeId;

        public DialogueIssue(DialogueIssueSeverity severity, string message, long nodeId = 0)
        {
            this.severity = severity;
            this.message = message;
            this.nodeId = nodeId;
        }
    }

    public static class DialogueValidator
    {
        [UnityEditor.MenuItem("HYC Framework/Dialogue/Validate All Dialogues", false, 15)]
        public static void ValidateAllMenu()
        {
            var issues = ValidateAll();
            var errors = 0;
            var warnings = 0;
            for (var i = 0; i < issues.Count; i++)
            {
                var issue = issues[i];
                if (issue.severity == DialogueIssueSeverity.Error)
                {
                    errors++;
                    UnityEngine.Debug.LogError("[Dialogue] " + issue.message);
                }
                else if (issue.severity == DialogueIssueSeverity.Warning)
                {
                    warnings++;
                    UnityEngine.Debug.LogWarning("[Dialogue] " + issue.message);
                }
                else
                {
                    UnityEngine.Debug.Log("[Dialogue] " + issue.message);
                }
            }

            var summary = "对话校验完成：" + errors + " Error / " + warnings + " Warning";
            if (UnityEngine.Application.isBatchMode) return;
            UnityEditor.EditorUtility.DisplayDialog("Dialogue Validate", summary, "OK");
        }

        public static System.Collections.Generic.List<DialogueIssue> ValidateAll()
        {
            var issues = new System.Collections.Generic.List<DialogueIssue>();
            var trees = LoadAllTrees();
            for (var i = 0; i < trees.Count; i++)
            {
                var tree = trees[i];
                if (tree == null) continue;
                var local = Validate(tree, trees);
                for (var j = 0; j < local.Count; j++)
                {
                    local[j].message = tree.name + ": " + local[j].message;
                    issues.Add(local[j]);
                }
            }
            return issues;
        }

        public static System.Collections.Generic.List<DialogueIssue> Validate(DialogueTreeAsset asset)
        {
            return Validate(asset, LoadAllTrees());
        }

        public static System.Collections.Generic.List<DialogueIssue> Validate(DialogueTreeAsset asset,
            System.Collections.Generic.List<DialogueTreeAsset> allTrees)
        {
            var issues = new System.Collections.Generic.List<DialogueIssue>();
            if (asset == null)
            {
                issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "对话资产为空"));
                return issues;
            }

            DialogueCommandRegistry.EnsureInitialized();

            // ---------- 入口 ----------
            if (asset.entries == null || asset.entries.Count == 0)
            {
                issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "没有入口（entries 为空）"));
            }
            else
            {
                var tags = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
                for (var i = 0; i < asset.entries.Count; i++)
                {
                    var entry = asset.entries[i];
                    if (entry == null) continue;
                    if (string.IsNullOrEmpty(entry.tag))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "入口 tag 为空", entry.nodeId));
                    else if (!tags.Add(entry.tag))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "入口 tag 重复: " + entry.tag, entry.nodeId));

                    var node = asset.FindNode(entry.nodeId);
                    if (node == null)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "入口指向不存在的节点: " + entry.nodeId));
                    else if (node.kind != DialogueNodeKind.Entry)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                            "入口节点不是 Entry: " + node.title, node.nodeId));
                }
            }

            // ---------- 节点 ----------
            var nodeIds = new System.Collections.Generic.HashSet<long>();
            if (asset.nodes != null)
            {
                for (var i = 0; i < asset.nodes.Count; i++)
                {
                    var node = asset.nodes[i];
                    if (node == null) continue;
                    if (node.nodeId == 0)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "节点 id=0: " + node.title));
                    else if (!nodeIds.Add(node.nodeId))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "节点 id 重复: " + node.nodeId, node.nodeId));
                }
            }

            // ---------- 边 / 端口 ----------
            var portsByNode = new System.Collections.Generic.Dictionary<long, System.Collections.Generic.HashSet<string>>();
            if (asset.nodes != null)
            {
                for (var i = 0; i < asset.nodes.Count; i++)
                {
                    var node = asset.nodes[i];
                    if (node != null) portsByNode[node.nodeId] = ValidPorts(node);
                }
            }

            var usedPorts = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            if (asset.edges != null)
            {
                for (var i = 0; i < asset.edges.Count; i++)
                {
                    var edge = asset.edges[i];
                    if (edge == null) continue;

                    var from = asset.FindNode(edge.fromNodeId);
                    var to = asset.FindNode(edge.toNodeId);
                    if (from == null)
                    {
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                            "边起点不存在: " + edge.fromNodeId + " -> " + edge.toNodeId));
                        continue;
                    }
                    if (to == null)
                    {
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                            "边终点不存在: " + edge.fromNodeId + " -> " + edge.toNodeId, from.nodeId));
                        continue;
                    }

                    System.Collections.Generic.HashSet<string> ports;
                    if (!portsByNode.TryGetValue(from.nodeId, out ports) || !ports.Contains(edge.fromPort))
                    {
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                            "非法端口 " + edge.fromPort + " @ " + from.title, from.nodeId));
                    }

                    var key = edge.fromNodeId + "|" + edge.fromPort;
                    if (!usedPorts.Add(key))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                            "同一端口有多条边: " + edge.fromPort + " @ " + from.title, from.nodeId));
                }
            }

            // ---------- 逐节点 ----------
            if (asset.nodes != null)
            {
                for (var i = 0; i < asset.nodes.Count; i++)
                {
                    var node = asset.nodes[i];
                    if (node != null) ValidateNode(asset, node, issues);
                }
            }

            // ---------- 可达性 ----------
            var reachable = new System.Collections.Generic.HashSet<long>();
            var queue = new System.Collections.Generic.Queue<long>();
            if (asset.entries != null)
            {
                for (var i = 0; i < asset.entries.Count; i++)
                {
                    var e = asset.entries[i];
                    if (e != null && nodeIds.Contains(e.nodeId) && reachable.Add(e.nodeId)) queue.Enqueue(e.nodeId);
                }
            }
            Walk(asset, queue, reachable, forward: true);

            if (asset.nodes != null)
            {
                for (var i = 0; i < asset.nodes.Count; i++)
                {
                    var node = asset.nodes[i];
                    if (node != null && !reachable.Contains(node.nodeId))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning,
                            "节点不可达（从任一入口走不到）: " + node.title, node.nodeId));
                }
            }

            // 能到达 End（或 Jump 离开本图）的节点
            var canEnd = new System.Collections.Generic.HashSet<long>();
            var endQueue = new System.Collections.Generic.Queue<long>();
            if (asset.nodes != null)
            {
                for (var i = 0; i < asset.nodes.Count; i++)
                {
                    var node = asset.nodes[i];
                    if (node == null) continue;
                    if (node.kind == DialogueNodeKind.End || node.kind == DialogueNodeKind.Jump)
                    {
                        if (canEnd.Add(node.nodeId)) endQueue.Enqueue(node.nodeId);
                    }
                }
            }
            Walk(asset, endQueue, canEnd, forward: false);

            if (asset.nodes != null)
            {
                for (var i = 0; i < asset.nodes.Count; i++)
                {
                    var node = asset.nodes[i];
                    if (node == null || !reachable.Contains(node.nodeId)) continue;
                    if (!canEnd.Contains(node.nodeId))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning,
                            "该分支无法到达 End / Jump: " + node.title, node.nodeId));
                }
            }

            // ---------- 跳转目标 ----------
            if (asset.nodes != null)
            {
                for (var i = 0; i < asset.nodes.Count; i++)
                {
                    var node = asset.nodes[i];
                    if (node == null || node.kind != DialogueNodeKind.Jump) continue;
                    DialogueTreeAsset target = null;
                    for (var t = 0; t < allTrees.Count; t++)
                    {
                        var candidate = allTrees[t];
                        if (candidate != null && candidate.dialogueId == node.targetDialogueId)
                        {
                            target = candidate;
                            break;
                        }
                    }

                    if (target == null)
                    {
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                            "Jump 目标对话不存在: " + node.targetDialogueId, node.nodeId));
                    }
                    else if (target.FindEntry(node.targetEntry) == null && target.FirstEntry() == null)
                    {
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                            "Jump 目标没有入口: " + target.name + "#" + node.targetEntry, node.nodeId));
                    }
                }
            }

            return issues;
        }

        private static void ValidateNode(DialogueTreeAsset asset, DialogueNodeData node,
            System.Collections.Generic.List<DialogueIssue> issues)
        {
            switch (node.kind)
            {
                case DialogueNodeKind.Entry:
                    RequireEdge(asset, node, DialoguePorts.Next, "Entry 缺 next 出口", issues);
                    break;

                case DialogueNodeKind.Line:
                    if (string.IsNullOrEmpty(node.locKey) && string.IsNullOrEmpty(node.fallbackText))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "Line 缺文案（locKey 与 fallback 都为空）", node.nodeId));
                    else
                        CheckLocKey(node.locKey, node.nodeId, issues);
                    if (string.IsNullOrEmpty(node.speakerId) && string.IsNullOrEmpty(node.speakerName))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning, "Line 未设置说话人", node.nodeId));
                    RequireEdge(asset, node, DialoguePorts.Next, "Line 缺 next 出口", issues);
                    break;

                case DialogueNodeKind.Choice:
                    if (node.choices == null || node.choices.Count == 0)
                    {
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "Choice 没有选项", node.nodeId));
                        break;
                    }
                    if (node.choices.Count < 2)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning, "Choice 只有 1 个选项", node.nodeId));

                    var choiceIds = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
                    for (var i = 0; i < node.choices.Count; i++)
                    {
                        var choice = node.choices[i];
                        if (choice == null) continue;
                        if (string.IsNullOrEmpty(choice.choiceId))
                            issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "选项 choiceId 为空", node.nodeId));
                        else if (!choiceIds.Add(choice.choiceId))
                            issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "选项 choiceId 重复: " + choice.choiceId, node.nodeId));

                        if (string.IsNullOrEmpty(choice.locKey) && string.IsNullOrEmpty(choice.fallbackText))
                            issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "选项缺文案: " + choice.choiceId, node.nodeId));
                        else
                            CheckLocKey(choice.locKey, node.nodeId, issues);

                        if (!HasEdge(asset, node.nodeId, DialoguePorts.Choice(choice.choiceId)))
                            issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                                "选项没有接线: " + choice.choiceId, node.nodeId));

                        ValidateClauses(choice.conditions, node.nodeId, issues);
                        ValidateEffects(choice.effects, node.nodeId, issues);
                    }
                    break;

                case DialogueNodeKind.Condition:
                    if (node.conditions == null || node.conditions.Count == 0)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning, "Condition 没有子句（恒为真）", node.nodeId));
                    ValidateClauses(node.conditions, node.nodeId, issues);
                    RequireEdge(asset, node, DialoguePorts.True, "Condition 缺 true 出口", issues);
                    RequireEdge(asset, node, DialoguePorts.False, "Condition 缺 false 出口", issues);
                    break;

                case DialogueNodeKind.Action:
                    if (node.effects == null || node.effects.Count == 0)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning, "Action 没有效果", node.nodeId));
                    ValidateEffects(node.effects, node.nodeId, issues);
                    RequireEdge(asset, node, DialoguePorts.Next, "Action 缺 next 出口", issues);
                    break;

                case DialogueNodeKind.Random:
                    if (node.randomOptions == null || node.randomOptions.Count == 0)
                    {
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "Random 没有出口", node.nodeId));
                        break;
                    }
                    if (node.randomOptions.Count < 2)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning, "Random 只有 1 个出口", node.nodeId));

                    var optionIds = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
                    for (var i = 0; i < node.randomOptions.Count; i++)
                    {
                        var option = node.randomOptions[i];
                        if (option == null) continue;
                        if (string.IsNullOrEmpty(option.optionId))
                            issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "Random optionId 为空", node.nodeId));
                        else if (!optionIds.Add(option.optionId))
                            issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "Random optionId 重复: " + option.optionId, node.nodeId));

                        if (!HasEdge(asset, node.nodeId, DialoguePorts.Random(option.optionId)))
                            issues.Add(new DialogueIssue(DialogueIssueSeverity.Error,
                                "Random 出口没有接线: " + option.optionId, node.nodeId));
                    }
                    break;

                case DialogueNodeKind.Jump:
                    if (node.targetDialogueId == 0)
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "Jump 未设置目标对话", node.nodeId));
                    if (string.IsNullOrEmpty(node.targetEntry))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning, "Jump 未设置目标入口，按 default 处理", node.nodeId));
                    break;

                case DialogueNodeKind.End:
                    if (string.IsNullOrEmpty(node.resultTag))
                        issues.Add(new DialogueIssue(DialogueIssueSeverity.Info, "End 未设置 resultTag", node.nodeId));
                    break;
            }
        }

        private static void RequireEdge(DialogueTreeAsset asset, DialogueNodeData node, string port,
            string message, System.Collections.Generic.List<DialogueIssue> issues)
        {
            if (!HasEdge(asset, node.nodeId, port))
                issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, message + " @ " + node.title, node.nodeId));
        }

        private static bool HasEdge(DialogueTreeAsset asset, long nodeId, string port)
            => asset.FindEdge(nodeId, port) != null;

        private static void ValidateClauses(System.Collections.Generic.List<DialogueClauseData> clauses,
            long nodeId, System.Collections.Generic.List<DialogueIssue> issues)
        {
            if (clauses == null) return;
            for (var i = 0; i < clauses.Count; i++)
            {
                var clause = clauses[i];
                if (clause == null) continue;
                if (string.IsNullOrEmpty(clause.source))
                    issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "条件 source 为空", nodeId));
                else if (System.Array.IndexOf(DialogueCommandRegistry.GetConditionIds(), clause.source) < 0)
                    issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "未注册的条件命令: " + clause.source, nodeId));
                if (string.IsNullOrEmpty(clause.key))
                    issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "条件 key 为空: " + clause.source, nodeId));
            }
        }

        private static void ValidateEffects(System.Collections.Generic.List<DialogueEffectData> effects,
            long nodeId, System.Collections.Generic.List<DialogueIssue> issues)
        {
            if (effects == null) return;
            for (var i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                if (effect == null) continue;
                if (string.IsNullOrEmpty(effect.command))
                    issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "效果 command 为空", nodeId));
                else if (System.Array.IndexOf(DialogueCommandRegistry.GetEffectIds(), effect.command) < 0)
                    issues.Add(new DialogueIssue(DialogueIssueSeverity.Error, "未注册的效果命令: " + effect.command, nodeId));
            }
        }

        private static void CheckLocKey(string locKey, long nodeId, System.Collections.Generic.List<DialogueIssue> issues)
        {
            if (string.IsNullOrEmpty(locKey)) return;
            var keys = HYC.Framework.Config.Editor.LocAccess.GetKeys();
            if (keys == null || keys.Length == 0) return; // 本地化表未导入时不刷警告
            if (System.Array.IndexOf(keys, locKey) < 0)
                issues.Add(new DialogueIssue(DialogueIssueSeverity.Warning,
                    "本地化表里没有 key: " + locKey, nodeId));
        }

        private static System.Collections.Generic.HashSet<string> ValidPorts(DialogueNodeData node)
        {
            var set = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            switch (node.kind)
            {
                case DialogueNodeKind.Entry:
                case DialogueNodeKind.Line:
                case DialogueNodeKind.Action:
                    set.Add(DialoguePorts.Next);
                    break;
                case DialogueNodeKind.Jump:
                    set.Add(DialoguePorts.Next);
                    break;
                case DialogueNodeKind.Condition:
                    set.Add(DialoguePorts.True);
                    set.Add(DialoguePorts.False);
                    break;
                case DialogueNodeKind.Choice:
                    if (node.choices != null)
                        for (var i = 0; i < node.choices.Count; i++)
                            if (node.choices[i] != null && !string.IsNullOrEmpty(node.choices[i].choiceId))
                                set.Add(DialoguePorts.Choice(node.choices[i].choiceId));
                    break;
                case DialogueNodeKind.Random:
                    if (node.randomOptions != null)
                        for (var i = 0; i < node.randomOptions.Count; i++)
                            if (node.randomOptions[i] != null && !string.IsNullOrEmpty(node.randomOptions[i].optionId))
                                set.Add(DialoguePorts.Random(node.randomOptions[i].optionId));
                    break;
                case DialogueNodeKind.End:
                    break;
            }
            return set;
        }

        private static void Walk(DialogueTreeAsset asset, System.Collections.Generic.Queue<long> queue,
            System.Collections.Generic.HashSet<long> visited, bool forward)
        {
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                if (asset.edges == null) continue;
                for (var i = 0; i < asset.edges.Count; i++)
                {
                    var edge = asset.edges[i];
                    if (edge == null) continue;
                    long next;
                    if (forward)
                    {
                        if (edge.fromNodeId != id) continue;
                        next = edge.toNodeId;
                    }
                    else
                    {
                        if (edge.toNodeId != id) continue;
                        next = edge.fromNodeId;
                    }
                    if (next != 0 && visited.Add(next)) queue.Enqueue(next);
                }
            }
        }

        private static System.Collections.Generic.List<DialogueTreeAsset> LoadAllTrees()
        {
            var result = new System.Collections.Generic.List<DialogueTreeAsset>();
            var guids = UnityEditor.AssetDatabase.FindAssets("t:DialogueTreeAsset");
            for (var i = 0; i < guids.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueTreeAsset>(path);
                if (tree != null) result.Add(tree);
            }
            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }
    }
}
