// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentLinkLayer.cs
// 说明: 连线层 —— 「自动画线」的入口。给一张「谁连谁」的表, 它负责建线、跟随卡片移动、
//       按状态上色, 并保证连线绘制在卡片**下面**。
//
// 两种渲染模式(见 TalentLinkRenderMode):
//   · LineRenderer(默认, 当前采用) —— LineRenderer + useWorldSpace=false(局部坐标)
//   · UiGraphic —— 自定义 MaskableGraphic 网格(Overlay 画布可用、支持真虚线)
//
// 用法(编辑器里就能看到, 不需要进 Play):
//   1. 天赋面板根节点下建空子物体, 命名 Links, 拖到第 0 个子节点(线在卡片下面)。
//   2. 挂 TalentLinkLayer。
//   3. Bindings 里逐行拖 from / to 两个卡片, 选状态。
//   4. 拖动卡片 —— 线自动跟随。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>连线渲染实现。</summary>
    public enum TalentLinkRenderMode
    {
        /// <summary><see cref="UnityEngine.LineRenderer"/> + 局部坐标。当前默认; 需 Canvas 非 Overlay 才稳妥。</summary>
        LineRenderer,

        /// <summary>UGUI 图元。三种 Canvas 模式都可用; 实现为「曲线分段 → 每段一个 Image」, 与卡片同一渲染路径。</summary>
        UiGraphic,
    }

    /// <summary>一条连线绑定: 从 <see cref="from"/> 画到 <see cref="to"/>, 按 <see cref="state"/> 上色。</summary>
    [System.Serializable]
    public class TalentLinkBinding
    {
        /// <summary>起点卡片(前置节点)。</summary>
        public UnityEngine.RectTransform from;

        /// <summary>终点卡片(后继节点)。</summary>
        public UnityEngine.RectTransform to;

        /// <summary>可视状态。默认锁定态。</summary>
        public SlotState state = SlotState.Locked;

        public TalentLinkBinding() { }

        public TalentLinkBinding(UnityEngine.RectTransform from, UnityEngine.RectTransform to, SlotState state)
        {
            this.from = from;
            this.to = to;
            this.state = state;
        }
    }

    /// <summary>
    /// 连线层: 一个绑定列表 → 一组连线对象。
    ///
    /// <para>每帧只比较两端 <c>position</c>, 变了才让对应的线重算 —— 静止时零开销。</para>
    /// </summary>
    [UnityEngine.AddComponentMenu("HYC/Talent/Talent Link Layer")]
    [UnityEngine.ExecuteInEditMode]
    public class TalentLinkLayer : UnityEngine.MonoBehaviour
    {
        /// <summary>渲染实现。切换它需要 Rebuild。</summary>
        [UnityEngine.SerializeField]
        private TalentLinkRenderMode m_Mode = TalentLinkRenderMode.LineRenderer;

        /// <summary>全局连线样式。改它会即时反映到已生成的线上。</summary>
        [UnityEngine.SerializeField]
        private TalentLinkStyle m_Style = new TalentLinkStyle();

        /// <summary>「谁连谁」。</summary>
        [UnityEngine.SerializeField]
        private System.Collections.Generic.List<TalentLinkBinding> m_Bindings =
            new System.Collections.Generic.List<TalentLinkBinding>();

        /// <summary>锁定态的线是否直接隐藏(默认画灰线/半透明, 更利于表达"路线存在但走不通")。</summary>
        [UnityEngine.SerializeField]
        private bool m_HideLocked;

        /// <summary>是否在启用时把自己挪到父节点第 0 位(线在卡片下面)。</summary>
        [UnityEngine.SerializeField]
        private bool m_BringToBack = true;

        /// <summary>生成的子物体名前缀。</summary>
        [UnityEngine.SerializeField]
        private string m_NamePrefix = "Link_";

        private readonly System.Collections.Generic.List<ITalentLinkView> m_Views =
            new System.Collections.Generic.List<ITalentLinkView>();

        /// <summary>上一次的两端世界坐标(from,to 交错存)。</summary>
        private readonly System.Collections.Generic.List<UnityEngine.Vector3> m_LastPos =
            new System.Collections.Generic.List<UnityEngine.Vector3>();

        private bool m_NeedRebuild = true;

        public TalentLinkStyle Style { get { return m_Style; } }
        public TalentLinkRenderMode Mode { get { return m_Mode; } }
        public int Count { get { return m_Views.Count; } }
        public System.Collections.Generic.IList<TalentLinkBinding> Bindings { get { return m_Bindings; } }

        /// <summary>
        /// 把连线层的当前状态打到 Console（编辑器与运行时都能点）——排查「看不到线」用。
        /// <para>检查项：绑定数 / 视图数 / 视图是否真的绑到卡片 / 视图矩形是否为零 / 图形是否启用。
        /// 发现问题走 <see cref="HYC.Framework.Diagnostics.HycDiag"/>，问题会在 Play 里持续可见。</para>
        /// </summary>
        [UnityEngine.ContextMenu("诊断连线")]
        public void Diagnose()
        {
            var rt = transform as UnityEngine.RectTransform;
            int nullEnds = 0;
            for (int i = 0; i < m_Bindings.Count; i++)
            {
                var b = m_Bindings[i];
                if (b == null || b.from == null || b.to == null) nullEnds++;
            }

            var canvas = GetComponentInParent<UnityEngine.Canvas>();
            string firstMaterial = "(none)";
            for (int i = 0; i < transform.childCount && i < 5; i++)
            {
                var child = transform.GetChild(i);
                var g = child.GetComponent<UnityEngine.UI.Graphic>();
                var crt = child as UnityEngine.RectTransform;
                string extra = "";
                var sv = child.GetComponent<TalentLinkSegmentView>();
                if (sv != null)
                {
                    extra = " from=" + (sv.From != null ? sv.From.name : "null") +
                            " to=" + (sv.To != null ? sv.To.name : "null") +
                            " 分段=" + sv.SegmentCount;
                }
                if (i == 0 && g != null)
                {
                    var mat = g.material;
                    firstMaterial = mat != null ? mat.name : "(默认 UI 材质)";
                }
                UnityEngine.Debug.Log(
                    "[HYC/TALENT]   子[" + i + "] " + child.name +
                    " 组件=" + (g != null ? g.GetType().Name : "(无 Graphic)") +
                    " enabled=" + (g != null && g.enabled) +
                    " color.a=" + (g != null ? g.color.a : 0f) +
                    " rect=" + (crt != null ? crt.rect.ToString() : "(非 RectTransform)") + extra, child);
            }

            // 强制重建一次：改过样式/绑定但画面没刷时，这一步能确认"是不是没重建"。
            for (int i = 0; i < transform.childCount; i++)
            {
                var g = transform.GetChild(i).GetComponent<UnityEngine.UI.Graphic>();
                if (g != null) g.SetAllDirty();
            }
            UnityEngine.Canvas.ForceUpdateCanvases();

            // 汇总放在最后一行：Console 默认滚到底，保证这条一定看得见。
            var sb = new System.Text.StringBuilder(512);
            sb.Append("[HYC/TALENT] 诊断汇总：mode=").Append(m_Mode)
              .Append(" bindings=").Append(m_Bindings.Count)
              .Append(" views=").Append(m_Views.Count)
              .Append(" 空端点=").Append(nullEnds)
              .Append(" children=").Append(transform.childCount)
              .Append(" hideLocked=").Append(m_HideLocked)
              .Append(" rect=").Append(rt != null ? rt.rect.ToString() : "(非 RectTransform)")
              .Append(" canvas=").Append(canvas != null ? canvas.renderMode.ToString() : "(无)")
              .Append(" sorting=").Append(canvas != null ? canvas.sortingOrder : 0)
              .Append(" canvasEnabled=").Append(canvas != null && canvas.enabled)
              .Append(" cam=").Append(canvas != null && canvas.worldCamera != null ? canvas.worldCamera.name : "null")
              .Append(" scale=").Append(transform.lossyScale.ToString())
              .Append(" mat=").Append(firstMaterial);
            UnityEngine.Debug.Log(sb.ToString(), this);

            if (m_Bindings.Count == 0 && transform.childCount == 0)
            {
                HYC.Framework.Diagnostics.HycDiag.Error(
                    "HYC/TALENT-003",
                    "连线层是空的：没有任何绑定，也没有生成的线条对象",
                    "绑定表为空通常意味着面板是旧版生成器产出的（当年没有连线的生成逻辑），或绑定在场景重载时丢了。",
                    "选中天赋面板执行 HYC Framework/Talent/Generate UI (Selected) 重新生成（会重建卡片与连线）；" +
                    "重新生成后记得保存场景，否则下次打开仍是旧面板。",
                    key: "talent:empty");
            }
            else if (m_Bindings.Count > 0 && nullEnds == m_Bindings.Count)
            {
                HYC.Framework.Diagnostics.HycDiag.Error(
                    "HYC/TALENT-004",
                    "连线绑定全部指向空卡片（from/to 都被销毁了），线画不出来",
                    "卡片被重新生成或删除后，旧的绑定仍指向已销毁的 RectTransform；重建时没有重新绑定。",
                    "重新生成 UI（Generate UI (Selected)）让绑定指向新卡片。",
                    key: "talent:dangling");
            }
        }

        private void OnEnable()
        {
            if (m_BringToBack) transform.SetSiblingIndex(0);
            m_NeedRebuild = true;
        }

        private void OnValidate()
        {
            // 改 Inspector 里的样式/绑定 ⇒ 下一帧重建。不在 OnValidate 里直接建对象:
            // 资产导入期间创建 GameObject 会污染导入流程。
            m_NeedRebuild = true;
        }

        private void LateUpdate()
        {
            if (m_NeedRebuild)
            {
                m_NeedRebuild = false;
                Rebuild();
                return;
            }

            if (m_Views.Count != m_Bindings.Count)
            {
                Rebuild();
                return;
            }

            for (int i = 0; i < m_Bindings.Count; i++)
            {
                TalentLinkBinding b = m_Bindings[i];
                if (b == null || b.from == null || b.to == null) continue;

                int k = i * 2;
                if (m_LastPos.Count < k + 2)
                {
                    Rebuild();
                    return;
                }

                UnityEngine.Vector3 p0 = b.from.position;
                UnityEngine.Vector3 p1 = b.to.position;
                if ((p0 - m_LastPos[k]).sqrMagnitude > 0.0001f
                    || (p1 - m_LastPos[k + 1]).sqrMagnitude > 0.0001f)
                {
                    m_LastPos[k] = p0;
                    m_LastPos[k + 1] = p1;
                    ITalentLinkView v = i < m_Views.Count ? m_Views[i] : null;
                    if (v != null) v.MarkDirty();
                }
            }
        }

        /// <summary>按当前绑定全量重建线条对象。</summary>
        public void Rebuild()
        {
            ClearViews();

            m_LastPos.Clear();
            for (int i = 0; i < m_Bindings.Count; i++)
            {
                TalentLinkBinding b = m_Bindings[i];
                if (b == null) continue;

                ITalentLinkView v = CreateView(b, i);
                if (v == null) continue;

                m_Views.Add(v);
                m_LastPos.Add(b.from != null ? b.from.position : UnityEngine.Vector3.zero);
                m_LastPos.Add(b.to != null ? b.to.position : UnityEngine.Vector3.zero);
            }
        }

        /// <summary>新增一条连线并立即建对象。返回新建的视图, 失败返回 null。</summary>
        public ITalentLinkView Add(UnityEngine.RectTransform from, UnityEngine.RectTransform to, SlotState state)
        {
            if (from == null || to == null) return null;

            m_Bindings.Add(new TalentLinkBinding(from, to, state));
            Rebuild();

            return m_Views.Count > 0 ? m_Views[m_Views.Count - 1] : null;
        }

        /// <summary>清空绑定并销毁已生成的线条。</summary>
        public void Clear()
        {
            m_Bindings.Clear();
            ClearViews();
            m_LastPos.Clear();
        }

        /// <summary>换全局样式: 拷进本层再批量下发。</summary>
        public void ApplyStyle(TalentLinkStyle style)
        {
            if (style == null) return;
            m_Style.CopyFrom(style);
            for (int i = 0; i < m_Views.Count; i++)
            {
                if (m_Views[i] != null) m_Views[i].SetStyle(m_Style);
            }
        }

        /// <summary>换渲染实现(需要重建)。</summary>
        public void SetMode(TalentLinkRenderMode mode)
        {
            if (m_Mode == mode) return;
            m_Mode = mode;
            Rebuild();
        }

        /// <summary>把绑定表里的状态同步到线条(状态机变化后调它)。</summary>
        public void RefreshStates()
        {
            int n = UnityEngine.Mathf.Min(m_Views.Count, m_Bindings.Count);
            for (int i = 0; i < n; i++)
            {
                ITalentLinkView v = m_Views[i];
                TalentLinkBinding b = m_Bindings[i];
                if (v == null || b == null) continue;

                v.SetState(b.state);
                v.Visible = !(m_HideLocked && b.state == SlotState.Locked);
            }
        }

        private ITalentLinkView CreateView(TalentLinkBinding b, int index)
        {
            string fromName = b.from != null ? b.from.name : "null";
            string toName = b.to != null ? b.to.name : "null";
            string goName = m_NamePrefix + fromName + "_" + toName;

            UnityEngine.GameObject go = new UnityEngine.GameObject(goName, typeof(UnityEngine.RectTransform));
            go.layer = gameObject.layer;

            UnityEngine.RectTransform rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(transform, false);
            rt.anchorMin = UnityEngine.Vector2.zero;
            rt.anchorMax = UnityEngine.Vector2.one;
            rt.offsetMin = UnityEngine.Vector2.zero;
            rt.offsetMax = UnityEngine.Vector2.zero;

            ITalentLinkView view;
            if (m_Mode == TalentLinkRenderMode.UiGraphic)
                view = go.AddComponent<TalentLinkSegmentView>();
            else
                view = go.AddComponent<TalentLinkLineRenderer>();

            view.Bind(b.from, b.to, b.state, m_Style);
            view.Visible = !(m_HideLocked && b.state == SlotState.Locked);

            go.transform.SetSiblingIndex(index);
            return view;
        }

        private void ClearViews()
        {
            for (int i = 0; i < m_Views.Count; i++)
            {
                ITalentLinkView v = m_Views[i];
                if (v == null || v.GameObject == null) continue;
                DestroyObject(v.GameObject);
            }
            m_Views.Clear();

            // 兜底：域重载 / 切模式后 m_Views 是空的，但上一轮生成的线条子物体还在场景里（不进 m_Views），
            // 会越积越多（每进一次 Play 多 5 个）。这里按组件类型把遗留对象一并清掉。
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Transform child = transform.GetChild(i);
                if (child.GetComponent<TalentLinkSegmentView>() == null
                    && child.GetComponent<TalentLinkLineRenderer>() == null) continue;
                DestroyObject(child.gameObject);
            }
        }

        private static void DestroyObject(UnityEngine.Object o)
        {
            if (o == null) return;
            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(o);
                return;
            }
#if UNITY_EDITOR
            // 编辑器(非 Play)下 Destroy 不会立即生效, 必须 DestroyImmediate, 否则 Rebuild 会叠对象。
            UnityEngine.Object.DestroyImmediate(o);
#endif
        }
    }
}

