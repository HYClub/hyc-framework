// ============================================================
// HYC Framework - Dialogue 模块(Editor Tests)
// 文件: Tests/Editor/DialogueSystemTests.cs
// 说明: 不依赖 Unity 场景/资产的纯逻辑测试：Session 推进、条件过滤、效果写旗标、校验器。
// ============================================================

namespace HYC.Framework.Tests
{
    public sealed class DialogueSystemTests
    {
        private static HYC.Framework.Dialogue.DialogueTreeAsset BuildLinearTree()
        {
            var tree = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Dialogue.DialogueTreeAsset>();
            tree.dialogueId = 42;
            tree.displayName = "Test";
            tree.EnsureLists();
            tree.entries.Add(new HYC.Framework.Dialogue.DialogueEntryData { tag = "default", nodeId = 1 });

            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            {
                nodeId = 1,
                kind = HYC.Framework.Dialogue.DialogueNodeKind.Entry,
                title = "Entry",
            });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            {
                nodeId = 2,
                kind = HYC.Framework.Dialogue.DialogueNodeKind.Line,
                title = "Line",
                speakerName = "NPC",
                fallbackText = "hello",
            });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            {
                nodeId = 3,
                kind = HYC.Framework.Dialogue.DialogueNodeKind.Choice,
                title = "Choice",
                fallbackText = "pick",
            });
            tree.nodes[2].choices.Add(new HYC.Framework.Dialogue.DialogueChoiceData
            {
                choiceId = "a",
                fallbackText = "A",
            });
            tree.nodes[2].choices.Add(new HYC.Framework.Dialogue.DialogueChoiceData
            {
                choiceId = "b",
                fallbackText = "B",
            });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            {
                nodeId = 4,
                kind = HYC.Framework.Dialogue.DialogueNodeKind.End,
                title = "EndA",
                resultTag = "a",
            });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            {
                nodeId = 5,
                kind = HYC.Framework.Dialogue.DialogueNodeKind.End,
                title = "EndB",
                resultTag = "b",
            });

            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 1, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 2 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 2, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 3 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 3, fromPort = HYC.Framework.Dialogue.DialoguePorts.Choice("a"), toNodeId = 4 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 3, fromPort = HYC.Framework.Dialogue.DialoguePorts.Choice("b"), toNodeId = 5 });
            return tree;
        }

        [NUnit.Framework.Test]
        public void 线性推进_台词_选项_结束()
        {
            var tree = BuildLinearTree();
            var context = new HYC.Framework.Dialogue.DialogueContext(new HYC.Framework.Dialogue.DialogueSaveData());
            var session = new HYC.Framework.Dialogue.DialogueSession(tree, context);

            HYC.Framework.Dialogue.DialogueLine line = null;
            System.Collections.Generic.IReadOnlyList<HYC.Framework.Dialogue.DialogueChoiceView> choices = null;
            HYC.Framework.Dialogue.DialogueResult result = null;

            session.OnLine += l => line = l;
            session.OnChoices += c => choices = c;
            session.OnEnd += r => result = r;

            session.Begin("default");
            NUnit.Framework.Assert.IsNotNull(line);
            NUnit.Framework.Assert.AreEqual("hello", line.text);
            NUnit.Framework.Assert.IsTrue(session.IsWaiting);

            session.Advance();
            NUnit.Framework.Assert.IsNotNull(choices);
            NUnit.Framework.Assert.AreEqual(2, choices.Count);

            session.Choose("a");
            NUnit.Framework.Assert.IsNotNull(result);
            NUnit.Framework.Assert.AreEqual("a", result.resultTag);
            NUnit.Framework.Assert.IsTrue(session.IsFinished);
        }

        [NUnit.Framework.Test]
        public void 条件为假_走false分支()
        {
            var tree = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Dialogue.DialogueTreeAsset>();
            tree.dialogueId = 43;
            tree.EnsureLists();
            tree.entries.Add(new HYC.Framework.Dialogue.DialogueEntryData { tag = "default", nodeId = 1 });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 1, kind = HYC.Framework.Dialogue.DialogueNodeKind.Entry, title = "Entry" });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 2, kind = HYC.Framework.Dialogue.DialogueNodeKind.Condition, title = "Cond" });
            tree.nodes[1].conditions.Add(new HYC.Framework.Dialogue.DialogueClauseData
            { source = "flag", key = "rep", op = HYC.Framework.Dialogue.DialogueCompareOp.GreaterOrEqual, value = 10 });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 3, kind = HYC.Framework.Dialogue.DialogueNodeKind.Line, title = "True", fallbackText = "T" });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 4, kind = HYC.Framework.Dialogue.DialogueNodeKind.Line, title = "False", fallbackText = "F" });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 5, kind = HYC.Framework.Dialogue.DialogueNodeKind.End, title = "End" });

            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 1, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 2 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 2, fromPort = HYC.Framework.Dialogue.DialoguePorts.True, toNodeId = 3 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 2, fromPort = HYC.Framework.Dialogue.DialoguePorts.False, toNodeId = 4 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 3, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 5 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 4, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 5 });

            var context = new HYC.Framework.Dialogue.DialogueContext(new HYC.Framework.Dialogue.DialogueSaveData());
            context.SetFlag("rep", 3);
            var session = new HYC.Framework.Dialogue.DialogueSession(tree, context);
            HYC.Framework.Dialogue.DialogueLine line = null;
            session.OnLine += l => line = l;
            session.Begin("default");
            NUnit.Framework.Assert.IsNotNull(line);
            NUnit.Framework.Assert.AreEqual("F", line.text);
        }

        [NUnit.Framework.Test]
        public void 选项条件过滤_旗标变化后可见()
        {
            var tree = BuildLinearTree();
            tree.nodes[2].choices[1].conditions.Add(new HYC.Framework.Dialogue.DialogueClauseData
            { source = "flag", key = "met", op = HYC.Framework.Dialogue.DialogueCompareOp.GreaterOrEqual, value = 1 });

            var context = new HYC.Framework.Dialogue.DialogueContext(new HYC.Framework.Dialogue.DialogueSaveData());
            var session = new HYC.Framework.Dialogue.DialogueSession(tree, context);
            System.Collections.Generic.IReadOnlyList<HYC.Framework.Dialogue.DialogueChoiceView> choices = null;
            session.OnChoices += c => choices = c;
            session.Begin("default");
            session.Advance();
            NUnit.Framework.Assert.AreEqual(1, choices.Count);

            context.SetFlag("met", 1);
            session = new HYC.Framework.Dialogue.DialogueSession(tree, context);
            session.OnChoices += c => choices = c;
            session.Begin("default");
            session.Advance();
            NUnit.Framework.Assert.AreEqual(2, choices.Count);
        }

        [NUnit.Framework.Test]
        public void 效果_setFlag_写回上下文()
        {
            var tree = BuildLinearTree();
            tree.nodes[2].choices[0].effects.Add(new HYC.Framework.Dialogue.DialogueEffectData
            { command = "setFlag", key = "north", value = 1 });

            var context = new HYC.Framework.Dialogue.DialogueContext(new HYC.Framework.Dialogue.DialogueSaveData());
            var session = new HYC.Framework.Dialogue.DialogueSession(tree, context);
            session.Begin("default");
            session.Advance();
            session.Choose("a");
            NUnit.Framework.Assert.AreEqual(1, context.GetFlag("north"));
        }

        [NUnit.Framework.Test]
        public void 校验器_发现选项缺边()
        {
            var tree = BuildLinearTree();
            tree.edges.RemoveAt(tree.edges.Count - 1);
            var issues = HYC.Framework.Dialogue.Editor.DialogueValidator.Validate(tree);
            var found = false;
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].severity == HYC.Framework.Dialogue.Editor.DialogueIssueSeverity.Error
                    && issues[i].message.Contains("选项没有接线"))
                {
                    found = true;
                    break;
                }
            }
            NUnit.Framework.Assert.IsTrue(found);
        }

        [NUnit.Framework.Test]
        public void 存档数据_旗标与已读()
        {
            var data = new HYC.Framework.Dialogue.DialogueSaveData();
            data.SetFlag("a", 3);
            data.SetFlag("a", 4);
            data.SetFlagIfAbsent("a", 99);
            data.SetFlagIfAbsent("b", 7);
            data.MarkSeen(12);
            data.MarkSeen(12);

            NUnit.Framework.Assert.AreEqual(4, data.GetFlag("a"));
            NUnit.Framework.Assert.AreEqual(7, data.GetFlag("b"));
            NUnit.Framework.Assert.IsTrue(data.HasSeen(12));
            NUnit.Framework.Assert.AreEqual(1, data.seenNodes.Count);
        }

        [NUnit.Framework.TearDown]
        public void TearDown()
        {
            HYC.Framework.Dialogue.DialogueManager.UnregisterAll();
        }

        [NUnit.Framework.Test]
        public void 子对话Jump_结束后回到父对话next()
        {
            var parent = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Dialogue.DialogueTreeAsset>();
            parent.dialogueId = 101;
            parent.EnsureLists();
            parent.entries.Add(new HYC.Framework.Dialogue.DialogueEntryData { tag = "default", nodeId = 1 });
            parent.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 1, kind = HYC.Framework.Dialogue.DialogueNodeKind.Entry, title = "Entry" });
            parent.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 2, kind = HYC.Framework.Dialogue.DialogueNodeKind.Line, title = "Before", fallbackText = "before" });
            parent.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            {
                nodeId = 3,
                kind = HYC.Framework.Dialogue.DialogueNodeKind.Jump,
                title = "Jump",
                targetDialogueId = 102,
                targetEntry = "default",
            });
            parent.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 4, kind = HYC.Framework.Dialogue.DialogueNodeKind.Line, title = "After", fallbackText = "after" });
            parent.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 5, kind = HYC.Framework.Dialogue.DialogueNodeKind.End, title = "End", resultTag = "parent" });
            parent.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 1, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 2 });
            parent.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 2, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 3 });
            parent.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 3, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 4 });
            parent.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 4, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 5 });

            var child = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Dialogue.DialogueTreeAsset>();
            child.dialogueId = 102;
            child.EnsureLists();
            child.entries.Add(new HYC.Framework.Dialogue.DialogueEntryData { tag = "default", nodeId = 1 });
            child.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 1, kind = HYC.Framework.Dialogue.DialogueNodeKind.Entry, title = "Entry" });
            child.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 2, kind = HYC.Framework.Dialogue.DialogueNodeKind.Line, title = "Child", fallbackText = "child" });
            child.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 3, kind = HYC.Framework.Dialogue.DialogueNodeKind.End, title = "End", resultTag = "child" });
            child.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 1, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 2 });
            child.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 2, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 3 });

            HYC.Framework.Dialogue.DialogueManager.Register(parent);
            HYC.Framework.Dialogue.DialogueManager.Register(child);

            var lines = new System.Collections.Generic.List<string>();
            var session = new HYC.Framework.Dialogue.DialogueSession(
                parent, new HYC.Framework.Dialogue.DialogueContext(new HYC.Framework.Dialogue.DialogueSaveData()));
            session.OnLine += l => lines.Add(l.text);
            session.Begin("default");
            NUnit.Framework.Assert.AreEqual("before", lines[0]);
            session.Advance();
            NUnit.Framework.Assert.AreEqual("child", lines[1]);
            session.Advance();
            NUnit.Framework.Assert.AreEqual("after", lines[2]);
            session.Advance();
            NUnit.Framework.Assert.IsTrue(session.IsFinished);
        }

        [NUnit.Framework.Test]
        public void Random_零权重分支不被选中()
        {
            var tree = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Dialogue.DialogueTreeAsset>();
            tree.dialogueId = 103;
            tree.EnsureLists();
            tree.entries.Add(new HYC.Framework.Dialogue.DialogueEntryData { tag = "default", nodeId = 1 });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 1, kind = HYC.Framework.Dialogue.DialogueNodeKind.Entry, title = "Entry" });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 2, kind = HYC.Framework.Dialogue.DialogueNodeKind.Random, title = "Random" });
            tree.nodes[1].randomOptions.Add(new HYC.Framework.Dialogue.DialogueRandomOptionData
            { optionId = "a", weight = 10 });
            tree.nodes[1].randomOptions.Add(new HYC.Framework.Dialogue.DialogueRandomOptionData
            { optionId = "b", weight = 0 });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 3, kind = HYC.Framework.Dialogue.DialogueNodeKind.Line, title = "A", fallbackText = "A" });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 4, kind = HYC.Framework.Dialogue.DialogueNodeKind.Line, title = "B", fallbackText = "B" });
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            { nodeId = 5, kind = HYC.Framework.Dialogue.DialogueNodeKind.End, title = "End" });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 1, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 2 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 2, fromPort = HYC.Framework.Dialogue.DialoguePorts.Random("a"), toNodeId = 3 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 2, fromPort = HYC.Framework.Dialogue.DialoguePorts.Random("b"), toNodeId = 4 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 3, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 5 });
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            { fromNodeId = 4, fromPort = HYC.Framework.Dialogue.DialoguePorts.Next, toNodeId = 5 });

            var session = new HYC.Framework.Dialogue.DialogueSession(
                tree,
                new HYC.Framework.Dialogue.DialogueContext(new HYC.Framework.Dialogue.DialogueSaveData()),
                seed: 7);
            HYC.Framework.Dialogue.DialogueLine line = null;
            session.OnLine += l => line = l;
            session.Begin("default");
            NUnit.Framework.Assert.IsNotNull(line);
            NUnit.Framework.Assert.AreEqual("A", line.text);
        }
        [NUnit.Framework.Test]
        public void 配置字段_对话树生成long与选择特性()
        {
            var template = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Config.ConfigTemplate>();
            template.className = "DialogueFieldConfig";
            template.displayName = "测试/对话字段";
            template.fields = new System.Collections.Generic.List<HYC.Framework.Config.ConfigTemplateField>
            {
                new HYC.Framework.Config.ConfigTemplateField
                {
                    name = "Talk",
                    type = HYC.Framework.Config.ConfigFieldType.DialogueTree,
                },
            };

            var code = HYC.Framework.Config.Editor.ConfigTemplateCodeGen.GenerateCode(template, out var error);
            NUnit.Framework.Assert.IsNotNull(code, error ?? "GenerateCode 失败");
            NUnit.Framework.StringAssert.Contains("[DialogueTreeField]", code);
            NUnit.Framework.StringAssert.Contains("public long Talk;", code);
        }
    }
}
