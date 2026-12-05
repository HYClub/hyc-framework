// =============================================================================
// HYCSimple · Dialogue 示例 · 自包含对话数据
// 说明: 不依赖任何 .asset/.prefab —— 运行时在内存里建一张 15 节点的对话图,
//       样例编辑器菜单也可以把同一份数据落到 DialogueTreeAsset 上供画布编辑。
// 文案: 只填 fallbackText（中文），locKey 保留给真实项目导入本地化表后覆盖。
// =============================================================================

namespace HYC.Simple
{
    public static class HYCSimpleDialogueContent
    {
        public const long SampleDialogueId = 9001;
        public const long SampleNpcId = 9101;

        public static HYC.Framework.Dialogue.DialogueTreeAsset CreateRuntimeTree()
        {
            var tree = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Dialogue.DialogueTreeAsset>();
            tree.name = "HYCSimpleMaraDialogue";
            tree.dialogueId = SampleDialogueId;
            tree.displayName = "旅店老板 · 玛拉";
            tree.group = "主线";
            Build(tree);
            return tree;
        }

        public static HYC.Framework.NPC.NpcProfileAsset CreateRuntimeProfile()
        {
            var profile = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.NPC.NpcProfileAsset>();
            profile.name = "HYCSimpleMara";
            profile.npcId = SampleNpcId;
            profile.displayName = "玛拉";
            profile.fallbackName = "玛拉";
            profile.fallbackTitle = "旅店老板";
            profile.dialogueId = SampleDialogueId;
            profile.defaultEntry = "default";
            profile.interactRadius = 2.6f;
            profile.facingAngle = 70f;
            profile.fallbackPrompt = "交谈";
            return profile;
        }

        public static void Build(HYC.Framework.Dialogue.DialogueTreeAsset tree)
        {
            tree.EnsureLists();
            tree.nodes.Clear();
            tree.edges.Clear();
            tree.entries.Clear();
            tree.entries.Add(new HYC.Framework.Dialogue.DialogueEntryData
            {
                tag = "default",
                nodeId = 1,
            });

            Add(tree, 1, HYC.Framework.Dialogue.DialogueNodeKind.Entry, "入口", 40f, 360f);
            Add(tree, 2, HYC.Framework.Dialogue.DialogueNodeKind.Line, "招呼", 300f, 330f,
                "玛拉", "旅店老板",
                "又是一个赶路的。风雪这么大，先坐下喝口热的吧。",
                "npc/sample/mara/greet");
            Add(tree, 3, HYC.Framework.Dialogue.DialogueNodeKind.Choice, "开场选项", 620f, 280f,
                "玛拉", "旅店老板", "你想怎么开口？", "npc/sample/mara/choice_open");

            var choice = tree.FindNode(3);
            choice.choices.Add(Choice("road", "打听北边的路", "npc/sample/mara/opt_road"));
            choice.choices.Add(Choice("food", "来点热汤和面包", "npc/sample/mara/opt_food"));
            choice.choices.Add(Choice("scar", "（打量她的伤疤）", "npc/sample/mara/opt_scar"));
            var caravan = Choice("caravan", "“你听说过失踪的商队吗？”", "npc/sample/mara/opt_caravan");
            caravan.conditions.Add(Clause("flag", "met_mara", HYC.Framework.Dialogue.DialogueCompareOp.GreaterOrEqual, 1));
            choice.choices.Add(caravan);

            Add(tree, 4, HYC.Framework.Dialogue.DialogueNodeKind.Condition, "声望判定", 960f, 90f);
            tree.FindNode(4).conditions.Add(Clause("flag", "mara_rep", HYC.Framework.Dialogue.DialogueCompareOp.GreaterOrEqual, 10));

            Add(tree, 5, HYC.Framework.Dialogue.DialogueNodeKind.Line, "北边的路", 1240f, 70f,
                "玛拉", "旅店老板",
                "北边？那条路三个月前就封了。你要真想走，先去找守夜人。",
                "npc/sample/mara/north");
            Add(tree, 6, HYC.Framework.Dialogue.DialogueNodeKind.Line, "拒绝", 1240f, 240f,
                "玛拉", "旅店老板",
                "先证明你不是路过的土匪。这年头，好心也得有个分寸。",
                "npc/sample/mara/refuse");
            Add(tree, 7, HYC.Framework.Dialogue.DialogueNodeKind.Line, "热汤与面包", 960f, 410f,
                "玛拉", "旅店老板",
                "一碗汤，两块面包。三个铜板，先付。",
                "npc/sample/mara/food");
            Add(tree, 8, HYC.Framework.Dialogue.DialogueNodeKind.Action, "记录线索", 1520f, 80f);
            tree.FindNode(8).effects.Add(Effect("setFlag", "north_known", 1));
            Add(tree, 9, HYC.Framework.Dialogue.DialogueNodeKind.Line, "伤疤", 960f, 600f,
                "玛拉", "旅店老板",
                "（她的目光在你脸上停了一瞬，又移回炉火。）",
                "npc/sample/mara/scar");
            Add(tree, 10, HYC.Framework.Dialogue.DialogueNodeKind.End, "结束", 1900f, 260f);
            tree.FindNode(10).resultTag = "conversation_end";
            Add(tree, 11, HYC.Framework.Dialogue.DialogueNodeKind.Action, "打开商店", 1240f, 420f);
            tree.FindNode(11).effects.Add(Effect("openShop", "mara_kitchen", 0));
            Add(tree, 12, HYC.Framework.Dialogue.DialogueNodeKind.Line, "商队", 960f, 790f,
                "玛拉", "旅店老板",
                "你也听说了？三天前出发，再没回来。守夜人科恩昨晚还来问过。",
                "npc/sample/mara/caravan");
            Add(tree, 13, HYC.Framework.Dialogue.DialogueNodeKind.Choice, "要问吗？", 1240f, 590f,
                "玛拉", "旅店老板", "要问吗？", "npc/sample/mara/choice_scar");
            var past = tree.FindNode(13);
            past.choices.Add(Choice("war", "问她手上的伤", "npc/sample/mara/opt_war"));
            past.choices.Add(Choice("drop", "算了，换个话题", "npc/sample/mara/opt_drop"));
            Add(tree, 14, HYC.Framework.Dialogue.DialogueNodeKind.Line, "战争", 1520f, 570f,
                "玛拉", "旅店老板",
                "战争留下的。别问了。",
                "npc/sample/mara/war");
            Add(tree, 15, HYC.Framework.Dialogue.DialogueNodeKind.Action, "接取支线", 1240f, 800f);
            tree.FindNode(15).effects.Add(Effect("startQuest", "missing_caravan", 1));

            Edge(tree, 1, HYC.Framework.Dialogue.DialoguePorts.Next, 2);
            Edge(tree, 2, HYC.Framework.Dialogue.DialoguePorts.Next, 3);
            Edge(tree, 3, HYC.Framework.Dialogue.DialoguePorts.Choice("road"), 4);
            Edge(tree, 3, HYC.Framework.Dialogue.DialoguePorts.Choice("food"), 7);
            Edge(tree, 3, HYC.Framework.Dialogue.DialoguePorts.Choice("scar"), 9);
            Edge(tree, 3, HYC.Framework.Dialogue.DialoguePorts.Choice("caravan"), 12);
            Edge(tree, 4, HYC.Framework.Dialogue.DialoguePorts.True, 5);
            Edge(tree, 4, HYC.Framework.Dialogue.DialoguePorts.False, 6);
            Edge(tree, 5, HYC.Framework.Dialogue.DialoguePorts.Next, 8);
            Edge(tree, 6, HYC.Framework.Dialogue.DialoguePorts.Next, 10);
            Edge(tree, 7, HYC.Framework.Dialogue.DialoguePorts.Next, 11);
            Edge(tree, 8, HYC.Framework.Dialogue.DialoguePorts.Next, 10);
            Edge(tree, 9, HYC.Framework.Dialogue.DialoguePorts.Next, 13);
            Edge(tree, 11, HYC.Framework.Dialogue.DialoguePorts.Next, 10);
            Edge(tree, 12, HYC.Framework.Dialogue.DialoguePorts.Next, 15);
            Edge(tree, 13, HYC.Framework.Dialogue.DialoguePorts.Choice("war"), 14);
            Edge(tree, 13, HYC.Framework.Dialogue.DialoguePorts.Choice("drop"), 10);
            Edge(tree, 14, HYC.Framework.Dialogue.DialoguePorts.Next, 10);
            Edge(tree, 15, HYC.Framework.Dialogue.DialoguePorts.Next, 10);
        }

        private static void Add(HYC.Framework.Dialogue.DialogueTreeAsset tree, long id,
            HYC.Framework.Dialogue.DialogueNodeKind kind, string title, float x, float y,
            string speakerId = null, string speakerName = null, string fallback = null, string locKey = null)
        {
            tree.nodes.Add(new HYC.Framework.Dialogue.DialogueNodeData
            {
                nodeId = id,
                kind = kind,
                title = title,
                position = new UnityEngine.Vector2(x, y),
                speakerId = speakerId,
                speakerName = speakerName,
                fallbackText = fallback,
                locKey = locKey,
            });
        }

        private static HYC.Framework.Dialogue.DialogueChoiceData Choice(string id, string text, string locKey)
        {
            return new HYC.Framework.Dialogue.DialogueChoiceData
            {
                choiceId = id,
                fallbackText = text,
                locKey = locKey,
            };
        }

        private static HYC.Framework.Dialogue.DialogueClauseData Clause(string source, string key,
            HYC.Framework.Dialogue.DialogueCompareOp op, int value)
        {
            return new HYC.Framework.Dialogue.DialogueClauseData
            {
                source = source,
                key = key,
                op = op,
                value = value,
            };
        }

        private static HYC.Framework.Dialogue.DialogueEffectData Effect(string command, string key, int value)
        {
            return new HYC.Framework.Dialogue.DialogueEffectData
            {
                command = command,
                key = key,
                value = value,
            };
        }

        private static void Edge(HYC.Framework.Dialogue.DialogueTreeAsset tree, long from, string port, long to)
        {
            tree.edges.Add(new HYC.Framework.Dialogue.DialogueEdgeData
            {
                fromNodeId = from,
                fromPort = port,
                toNodeId = to,
            });
        }
    }
}

