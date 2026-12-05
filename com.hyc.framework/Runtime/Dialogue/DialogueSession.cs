// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueSession.cs
// 说明: 等待型对话状态机。低频、托管、事件驱动; 不继承 SystemBase。
//
// 传播规则:
//   · Entry / Condition / Action / Jump / Random 立即推进（不等待）;
//   · Line 发 OnLine 后停住, 等 Advance();
//   · Choice 发 OnChoices 后停住, 等 Choose(choiceId);
//   · End 发 OnEnd(resultTag)。
// 循环保护: 单次 Run 最多跨 128 个立即节点, 防止作者连出死环把主线程钉住。
// ============================================================

namespace HYC.Framework.Dialogue
{
    public sealed class DialogueLine
    {
        public long nodeId;
        public string speakerId;
        public string speakerName;
        public string locKey;
        public string text;
        public string voice;
        public string portrait;
    }

    public sealed class DialogueChoiceView
    {
        public string choiceId;
        public int index;
        public string text;
        public string locKey;
    }

    public sealed class DialogueResult
    {
        public long dialogueId;
        public string resultTag;
        public int steps;
    }

    public sealed class DialogueSession
    {
        private const int MaxImmediateSteps = 128;

        private sealed class Frame
        {
            public DialogueTreeAsset asset;
            public long returnNodeId;
        }

        private readonly DialogueTreeAsset _rootAsset;
        private readonly System.Collections.Generic.Stack<Frame> _frames =
            new System.Collections.Generic.Stack<Frame>();

        private DialogueTreeAsset _asset;
        private DialogueNodeData _current;
        private DialogueLine _line;
        private System.Collections.Generic.List<DialogueChoiceView> _choices;
        private bool _waiting;
        private bool _finished;
        private int _steps;
        private readonly System.Random _random;

        public IDialogueContext Context { get; private set; }
        public DialogueTreeAsset RootAsset => _rootAsset;
        public DialogueTreeAsset Asset => _asset;
        public DialogueNodeData Current => _current;
        public bool IsWaiting => _waiting;
        public bool IsFinished => _finished;
        public int Steps => _steps;
        public DialogueLine CurrentLine => _line;
        public System.Collections.Generic.IReadOnlyList<DialogueChoiceView> CurrentChoices => _choices;

        /// <summary>Jump 的树解析器。默认走 DialogueManager；编辑器试运行可覆盖为「扫描工程内资产」。</summary>
        public System.Func<long, DialogueTreeAsset> TreeResolver;

        public event System.Action<DialogueNodeData> OnNode;
        public event System.Action<DialogueLine> OnLine;
        public event System.Action<System.Collections.Generic.IReadOnlyList<DialogueChoiceView>> OnChoices;
        public event System.Action<DialogueResult> OnEnd;

        /// <summary>构造但不启动；调用 <see cref="Begin"/> 或 <see cref="StartAtNode"/> 开始。</summary>
        public DialogueSession(DialogueTreeAsset asset, IDialogueContext context, int seed = 0)
        {
            _rootAsset = asset;
            _asset = asset;
            Context = context ?? new DialogueContext(new DialogueSaveData());
            _random = new System.Random(seed != 0 ? seed : System.Environment.TickCount);
        }

        /// <summary>从入口 tag 开始；找不到 tag 时回落 default，再回落第一个入口。</summary>
        public void Begin(string entryTag = "default")
        {
            if (_rootAsset == null)
            {
                Complete("no_asset");
                return;
            }

            var entry = _rootAsset.FindEntry(entryTag) ?? _rootAsset.FirstEntry();
            if (entry == null)
            {
                UnityEngine.Debug.LogError("[Dialogue] 对话没有入口: " + _rootAsset.name);
                Complete("no_entry");
                return;
            }

            _asset = _rootAsset;
            _frames.Clear();
            _finished = false;
            _waiting = false;
            _steps = 0;
            MoveTo(entry.nodeId);
            Run();
        }

        /// <summary>从指定节点开始（编辑器「从该节点试运行」用）。</summary>
        public void StartAtNode(long nodeId)
        {
            _asset = _rootAsset;
            _frames.Clear();
            _finished = false;
            _waiting = false;
            _steps = 0;
            MoveTo(nodeId);
            Run();
        }

        /// <summary>台词推进。打字机未完成时由表现层先补全再调用。</summary>
        public void Advance()
        {
            if (_finished || !_waiting || _line == null) return;
            _waiting = false;
            _line = null;
            if (!Follow(DialoguePorts.Next)) return;
            Run();
        }

        /// <summary>选择一个当前可见的选项。choiceId 不在当前列表时忽略。</summary>
        public void Choose(string choiceId)
        {
            if (_finished || !_waiting || _choices == null || _current == null) return;
            if (_current.kind != DialogueNodeKind.Choice) return;

            DialogueChoiceData picked = null;
            for (var i = 0; i < _current.choices.Count; i++)
            {
                var c = _current.choices[i];
                if (c != null && string.Equals(c.choiceId, choiceId, System.StringComparison.Ordinal))
                {
                    picked = c;
                    break;
                }
            }
            if (picked == null) return;

            ExecuteEffects(picked.effects);
            _waiting = false;
            _choices = null;
            if (!Follow(DialoguePorts.Choice(picked.choiceId))) return;
            Run();
        }

        /// <summary>主动结束（关闭窗口 / Esc）。会发 OnEnd，resultTag = stopped。</summary>
        public void Stop()
        {
            _frames.Clear();
            Complete("stopped");
        }

        private void Run()
        {
            var guard = 0;
            while (!_finished && !_waiting)
            {
                if (++guard > MaxImmediateSteps)
                {
                    UnityEngine.Debug.LogError("[Dialogue] 立即节点超过 " + MaxImmediateSteps + " 步，疑似死循环，已中止: " + _asset.name);
                    Complete("loop_guard");
                    return;
                }

                var node = _current;
                if (node == null)
                {
                    Complete("dead_end");
                    return;
                }

                switch (node.kind)
                {
                    case DialogueNodeKind.Entry:
                        if (!Follow(DialoguePorts.Next)) return;
                        break;

                    case DialogueNodeKind.Line:
                        ShowLine(node);
                        return;

                    case DialogueNodeKind.Choice:
                        if (!ShowChoices(node)) return;
                        return;

                    case DialogueNodeKind.Condition:
                        if (!Follow(ConditionsPass(node.conditions) ? DialoguePorts.True : DialoguePorts.False))
                            return;
                        break;

                    case DialogueNodeKind.Action:
                        ExecuteEffects(node.effects);
                        if (!Follow(DialoguePorts.Next)) return;
                        break;

                    case DialogueNodeKind.Random:
                        if (!FollowRandom(node)) return;
                        break;

                    case DialogueNodeKind.Jump:
                        if (!Jump(node)) return;
                        break;

                    case DialogueNodeKind.End:
                        Complete(node.resultTag);
                        return;

                    default:
                        Complete("unknown_kind");
                        return;
                }
            }
        }

        private void MoveTo(long nodeId)
        {
            var node = _asset != null ? _asset.FindNode(nodeId) : null;
            if (node == null)
            {
                UnityEngine.Debug.LogError("[Dialogue] 节点不存在: " + nodeId + " @ " + (_asset != null ? _asset.name : "null"));
                Complete("missing_node");
                return;
            }

            _current = node;
            _steps++;
            OnNode?.Invoke(node);
        }

        private bool Follow(string port)
        {
            var edge = _asset.FindEdge(_current.nodeId, port);
            if (edge == null)
            {
                Complete("dead_end");
                return false;
            }
            MoveTo(edge.toNodeId);
            return !_finished;
        }

        private void ShowLine(DialogueNodeData node)
        {
            Context.MarkSeen(node.nodeId);
            var line = new DialogueLine
            {
                nodeId = node.nodeId,
                speakerId = node.speakerId,
                speakerName = DialogueText.Speaker(node.speakerName, node.speakerId),
                locKey = node.locKey,
                text = DialogueText.Resolve(node.locKey, node.fallbackText),
                voice = node.voice,
                portrait = node.portrait,
            };

            _line = line;
            _choices = null;
            _waiting = true;
            OnLine?.Invoke(line);
        }

        private bool ShowChoices(DialogueNodeData node)
        {
            Context.MarkSeen(node.nodeId);
            var list = new System.Collections.Generic.List<DialogueChoiceView>();
            if (node.choices != null)
            {
                for (var i = 0; i < node.choices.Count; i++)
                {
                    var c = node.choices[i];
                    if (c == null || string.IsNullOrEmpty(c.choiceId)) continue;
                    if (!ConditionsPass(c.conditions)) continue;
                    list.Add(new DialogueChoiceView
                    {
                        choiceId = c.choiceId,
                        index = list.Count,
                        locKey = c.locKey,
                        text = DialogueText.Resolve(c.locKey, c.fallbackText),
                    });
                }
            }

            if (list.Count == 0)
            {
                Complete("no_choice");
                return false;
            }

            _line = null;
            _choices = list;
            _waiting = true;
            OnChoices?.Invoke(list);
            return true;
        }

        private bool ConditionsPass(System.Collections.Generic.List<DialogueClauseData> clauses)
        {
            if (clauses == null || clauses.Count == 0) return true;

            for (var i = 0; i < clauses.Count; i++)
            {
                var clause = clauses[i];
                if (clause == null) continue;

                IDialogueCondition condition;
                if (!DialogueCommandRegistry.TryGetCondition(clause.source, out condition))
                {
                    UnityEngine.Debug.LogWarning("[Dialogue] 未注册的条件命令: " + clause.source);
                    return false;
                }

                try
                {
                    if (!condition.Evaluate(Context, clause)) return false;
                }
                catch (System.Exception ex)
                {
                    UnityEngine.Debug.LogError("[Dialogue] 条件求值异常 " + clause.source + ": " + ex.Message);
                    return false;
                }
            }
            return true;
        }

        private void ExecuteEffects(System.Collections.Generic.List<DialogueEffectData> effects)
        {
            if (effects == null) return;
            for (var i = 0; i < effects.Count; i++)
            {
                var effect = effects[i];
                if (effect == null || string.IsNullOrEmpty(effect.command)) continue;

                IDialogueEffect handler;
                if (!DialogueCommandRegistry.TryGetEffect(effect.command, out handler))
                {
                    UnityEngine.Debug.LogWarning("[Dialogue] 未注册的效果命令: " + effect.command);
                    continue;
                }

                try
                {
                    if (!handler.Execute(Context, effect, this))
                        UnityEngine.Debug.LogWarning("[Dialogue] 效果执行失败: " + effect.command + " / " + effect.key);
                }
                catch (System.Exception ex)
                {
                    UnityEngine.Debug.LogError("[Dialogue] 效果执行异常 " + effect.command + ": " + ex.Message);
                }
            }
        }

        private bool FollowRandom(DialogueNodeData node)
        {
            if (node.randomOptions == null || node.randomOptions.Count == 0)
            {
                Complete("no_random");
                return false;
            }

            var total = 0;
            for (var i = 0; i < node.randomOptions.Count; i++)
            {
                var o = node.randomOptions[i];
                if (o != null) total += System.Math.Max(0, o.weight);
            }
            if (total <= 0)
            {
                Complete("no_random");
                return false;
            }

            var roll = _random.Next(0, total);
            for (var i = 0; i < node.randomOptions.Count; i++)
            {
                var o = node.randomOptions[i];
                if (o == null) continue;
                var w = o.weight > 0 ? o.weight : 1;
                if (roll < w) return Follow(DialoguePorts.Random(o.optionId));
                roll -= w;
            }
            return Follow(DialoguePorts.Random(node.randomOptions[0].optionId));
        }

        private bool Jump(DialogueNodeData node)
        {
            DialogueTreeAsset target = null;
            if (TreeResolver != null) target = TreeResolver(node.targetDialogueId);
            if (target == null) DialogueManager.TryGetTree(node.targetDialogueId, out target);

            if (target == null)
            {
                UnityEngine.Debug.LogWarning("[Dialogue] Jump 目标对话未注册: " + node.targetDialogueId + "，按 next 继续");
                return Follow(DialoguePorts.Next);
            }

            var nextEdge = _asset.FindEdge(node.nodeId, DialoguePorts.Next);
            var returnNodeId = nextEdge != null ? nextEdge.toNodeId : 0;
            _frames.Push(new Frame { asset = _asset, returnNodeId = returnNodeId });

            var entry = target.FindEntry(node.targetEntry) ?? target.FirstEntry();
            if (entry == null)
            {
                UnityEngine.Debug.LogWarning("[Dialogue] Jump 目标没有入口: " + target.name);
                _frames.Pop();
                return Follow(DialoguePorts.Next);
            }

            _asset = target;
            MoveTo(entry.nodeId);
            return !_finished;
        }

        private void Complete(string resultTag)
        {
            if (_finished) return;
            _finished = true;
            _waiting = false;
            _line = null;
            _choices = null;

            // 子对话结束：回到 Jump 的 next 继续；没有返回点则整体结束。
            if (_frames.Count > 0)
            {
                var frame = _frames.Pop();
                if (frame != null && frame.returnNodeId != 0 && frame.asset != null)
                {
                    _finished = false;
                    _asset = frame.asset;
                    MoveTo(frame.returnNodeId);
                    if (!_finished) Run();
                    return;
                }
            }

            OnEnd?.Invoke(new DialogueResult
            {
                dialogueId = _rootAsset != null ? _rootAsset.dialogueId : 0,
                resultTag = resultTag,
                steps = _steps,
            });
        }
    }
}
