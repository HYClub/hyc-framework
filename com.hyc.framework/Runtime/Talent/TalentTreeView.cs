// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentTreeView.cs
// 说明: 天赋面板根组件 —— 「一键生成」的落点、也是运行期的总装。
//
// 职责:
//   1. 持有树资产 + 样式资产 + 默认状态(root 预设) + 连线层;
//   2. 建/接 TalentRuntime, 把四态算出来分发给每张卡片(TalentNodeView);
//   3. 把卡片状态映射到连线状态;
//   4. 接住卡片点击 → 解锁 / 升级。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 天赋树面板根组件。
    ///
    /// <para><b>root 预设:</b><see cref="defaultState"/> + <see cref="styleProfile"/> 决定"还没接运行期时"
    /// 所有卡片长什么样 —— 生成完在 Editor 里就能看到成品外观, 不必进 Play。</para>
    /// </summary>
    [UnityEngine.AddComponentMenu("HYC/Talent/Talent Tree View")]
    [UnityEngine.ExecuteInEditMode]
    public class TalentTreeView : UnityEngine.MonoBehaviour
    {
        [UnityEngine.Header("数据")]
        /// <summary>要展示的天赋树。</summary>
        public TalentTreeAsset treeAsset;

        /// <summary>四态视觉资产(换肤 = 换它)。</summary>
        public TalentStyleProfile styleProfile;

        [UnityEngine.Header("root 预设（生成/未初始化时的默认外观）")]
        /// <summary>未接运行期时所有卡片显示的默认状态。</summary>
        public SlotState defaultState = SlotState.Locked;

        [UnityEngine.Header("连线")]
        /// <summary>连线层。留空则生成器会新建一个。</summary>
        public TalentLinkLayer linkLayer;

        /// <summary>连线用目标节点的状态着色(而不是固定一种色)。</summary>
        public bool colorLinksByState = true;

        /// <summary>卡片列表(生成器负责填)。</summary>
        [UnityEngine.SerializeField]
        private System.Collections.Generic.List<TalentNodeView> m_Nodes =
            new System.Collections.Generic.List<TalentNodeView>();

        /// <summary>运行期状态机。未初始化时为 null。</summary>
        public TalentRuntime Runtime { get; private set; }

        /// <summary>已登记的卡片(只读)。</summary>
        public System.Collections.Generic.IList<TalentNodeView> Nodes { get { return m_Nodes; } }

        private void OnEnable()
        {
            // 编辑期也给个可看的外观(不建运行期)。
            ApplyStaticVisuals();
        }

        private void OnValidate()
        {
            ApplyStaticVisuals();
        }

        /// <summary>从子节点重新收集卡片(生成器 / 手工重排后调用)。</summary>
        public void CollectNodes()
        {
            m_Nodes.Clear();
            TalentNodeView[] found = GetComponentsInChildren<TalentNodeView>(true);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] == null) continue;
                m_Nodes.Add(found[i]);
            }
        }

        /// <summary>初始化: 建运行期状态机 + 注入资源提供器 + 首次刷新。</summary>
        public void Initialize(ITalentResourceProvider provider)
        {
            if (treeAsset == null) return;
            TalentRuntime rt = new TalentRuntime();
            rt.Bind(TalentTree.Build(treeAsset));
            rt.Resources = provider;
            Bind(rt);
        }

        /// <summary>初始化(重载): 直接接收一个已建好的运行期状态机。</summary>
        public void Initialize(TalentRuntime rt)
        {
            if (treeAsset == null || rt == null) return;
            if (rt.Tree == null) rt.Bind(TalentTree.Build(treeAsset));
            Bind(rt);
        }

        private void Bind(TalentRuntime rt)
        {
            Runtime = rt;
            Runtime.OnChanged += OnRuntimeChanged;
            RefreshAll();
        }

        private void OnDisable()
        {
            if (Runtime != null) Runtime.OnChanged -= OnRuntimeChanged;
        }

        private void OnRuntimeChanged(int nodeId)
        {
            RefreshAll();
        }

        /// <summary>重算全部卡片与连线。</summary>
        public void RefreshAll()
        {
            if (m_Nodes.Count == 0) CollectNodes();

            EnsureLinks();

            for (int i = 0; i < m_Nodes.Count; i++)
            {
                TalentNodeView v = m_Nodes[i];
                if (v == null) continue;

                // 节点引用丢了(例如重生成后 id 变了)就用 id 重新绑一次。
                if (v.node == null && treeAsset != null) v.node = treeAsset.NodeById(v.nodeId);
                if (v.node == null) continue;

                SlotState state = Runtime != null ? Runtime.GetSlotState(v.node.id) : defaultState;
                v.BindStatic(v.node, styleProfile);
                v.Apply(state, Runtime, styleProfile);
            }

            SyncLinkStates();
        }

        /// <summary>把每张卡片的状态同步到指向它的那条线(线表达"目标可达性")。</summary>
        public void SyncLinkStates()
        {
            if (linkLayer == null) return;

            var bindings = linkLayer.Bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                TalentLinkBinding b = bindings[i];
                if (b == null || b.to == null) continue;

                TalentNodeView target = FindViewByRect(b.to);
                if (target == null) continue;

                b.state = colorLinksByState
                    ? (Runtime != null ? Runtime.GetSlotState(target.nodeId) : defaultState)
                    : SlotState.Unlocked;
            }

            linkLayer.RefreshStates();
        }

        /// <summary>
        /// 运行期自愈：树里有前置关系、但连线层的绑定表为空时，按节点视图重建绑定并重画。
        /// <para>只补「空绑定表」这一种情况，绝不覆盖已有绑定；旧版生成器产出的面板 / 绑定丢失时靠它兜底。</para>
        /// </summary>
        private void EnsureLinks()
        {
            if (treeAsset == null || treeAsset.links == null || treeAsset.links.Count == 0) return;
            if (m_Nodes.Count == 0) return;

            if (linkLayer == null)
            {
                HYC.Framework.Diagnostics.HycDiag.Error(
                    "HYC/TALENT-001",
                    "天赋面板没有连线层（TalentTreeView.linkLayer 为空），前置关系画不出来",
                    "面板可能是旧版生成器产出的（没有 Links 容器），或连线层被删掉了。",
                    "选中面板执行 HYC Framework/Talent/Generate UI (Selected) 重新生成；" +
                    "或手工建子物体挂 TalentLinkLayer 并拖到 linkLayer 字段。",
                    key: "talent:linklayer");
                return;
            }

            if (linkLayer.Bindings.Count > 0) return;

            var byId = new System.Collections.Generic.Dictionary<int, UnityEngine.RectTransform>();
            for (int i = 0; i < m_Nodes.Count; i++)
            {
                TalentNodeView v = m_Nodes[i];
                if (v == null) continue;
                if (v.transform is UnityEngine.RectTransform rt) byId[v.nodeId] = rt;
            }

            int added = 0;
            for (int i = 0; i < treeAsset.links.Count; i++)
            {
                TalentLink link = treeAsset.links[i];
                if (link == null) continue;
                if (!byId.TryGetValue(link.from, out var from)) continue;
                if (!byId.TryGetValue(link.to, out var to)) continue;
                linkLayer.Bindings.Add(new TalentLinkBinding(from, to, defaultState));
                added++;
            }

            if (added == 0) return;

            linkLayer.Rebuild();
            HYC.Framework.Diagnostics.HycDiag.Warn(
                "HYC/TALENT-002",
                "连线绑定表为空，已按天赋树自动重建 " + added + " 根线（仅本次运行有效）",
                "绑定通常在场景重载 / 旧版生成器产出的面板上丢失；自愈只补运行时，不会写回场景。",
                "选中面板执行 HYC Framework/Talent/Generate UI (Selected) 重新生成并保存场景，绑定才会持久化。",
                key: "talent:relink");
        }


        /// <summary>卡片被点击: 按当前状态决定解锁还是升级。</summary>
        public void RequestAction(int nodeId)
        {
            if (Runtime == null) return;

            SlotState state = Runtime.GetSlotState(nodeId);
            if (state == SlotState.Available) Runtime.TryUnlock(nodeId);
            else if (state == SlotState.Upgradable) Runtime.TryLevelUp(nodeId);
            // Locked / Unlocked: 不做事(按钮本来就不可点, 这里再兜一层)
        }

        private TalentNodeView FindViewByRect(UnityEngine.RectTransform rt)
        {
            if (rt == null) return null;
            for (int i = 0; i < m_Nodes.Count; i++)
            {
                TalentNodeView v = m_Nodes[i];
                if (v == null) continue;
                if (v.transform as UnityEngine.RectTransform == rt) return v;
            }
            return null;
        }

        /// <summary>
        /// 不接运行期的纯外观刷新: 全部卡片按 <see cref="defaultState"/> 上色。
        /// <para><b>这就是"生成完在 Editor 里就能看到成品"的实现</b> —— 它走的还是同一套
        /// <see cref="TalentStyleProfile"/> 视觉, 所以看到的与真机一致。</para>
        /// </summary>
        public void ApplyStaticVisuals()
        {
            if (styleProfile == null) return;
            if (m_Nodes.Count == 0) CollectNodes();

            for (int i = 0; i < m_Nodes.Count; i++)
            {
                TalentNodeView v = m_Nodes[i];
                if (v == null) continue;
                if (v.node == null && treeAsset != null) v.node = treeAsset.NodeById(v.nodeId);
                if (v.node == null) continue;

                v.BindStatic(v.node, styleProfile);
                v.Apply(defaultState, null, styleProfile);
            }
        }

        /// <summary>供生成器把卡片列表写进序列化字段。</summary>
        public void SetNodes(System.Collections.Generic.List<TalentNodeView> nodes)
        {
            m_Nodes.Clear();
            if (nodes == null) return;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null) m_Nodes.Add(nodes[i]);
            }
        }
    }
}
