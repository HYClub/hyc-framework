// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentLinkSegmentView.cs
// 说明: 连线的「分段 Image」实现 —— 把一条曲线切成若干段，每段是一个普通 UnityEngine.UI.Image
//       （矩形 + 旋转 + 颜色）。它和卡片底图 / 按钮走的是**同一条 UGUI 渲染路径**，
//       因此不会出现"自定义 MaskableGraphic 在本工程的 Canvas 下不显示"这类问题。
//
// 分工:
//   · 本实现：每段一个 Image，对象多（一条 16 段线 ≈ 16 个 Image），但渲染路径最稳；
//   · TalentLinkLineRenderer：单对象 LineRenderer，适合 Screen Space - Camera / World Space 且要箭头；
//   ⇒ 图层的 UiGraphic 模式用本实现。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名，不引入命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 一条连线 = 曲线被切成若干段 Image。端点换算与曲线几何复用 <see cref="TalentLinkGeometry"/>，
    /// 与自绘实现完全一致，只是"画"这一步换成了最普通的 Image。
    /// </summary>
    [UnityEngine.AddComponentMenu("HYC/Talent/Talent Link Segment View")]
    [UnityEngine.ExecuteInEditMode]
    public class TalentLinkSegmentView : UnityEngine.MonoBehaviour, ITalentLinkView
    {
        private UnityEngine.RectTransform m_From;
        private UnityEngine.RectTransform m_To;
        private SlotState m_State = SlotState.Locked;
        private TalentLinkStyle m_Style = new TalentLinkStyle();

        private readonly System.Collections.Generic.List<UnityEngine.Vector2> m_Points =
            new System.Collections.Generic.List<UnityEngine.Vector2>(64);

        private readonly System.Collections.Generic.List<UnityEngine.UI.Image> m_Segments =
            new System.Collections.Generic.List<UnityEngine.UI.Image>(32);

        private bool m_Dirty = true;

        public UnityEngine.GameObject GameObject { get { return gameObject; } }

        public bool Visible
        {
            get { return gameObject.activeSelf; }
            set { if (gameObject.activeSelf != value) gameObject.SetActive(value); }
        }

        public UnityEngine.RectTransform From { get { return m_From; } }
        public UnityEngine.RectTransform To { get { return m_To; } }
        public SlotState State { get { return m_State; } }

        /// <summary>当前生效的分段数（诊断用；虚线时只算生效的段）。</summary>
        public int SegmentCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < m_Segments.Count; i++)
                {
                    if (m_Segments[i] != null && m_Segments[i].gameObject.activeSelf) n++;
                }
                return n;
            }
        }

        public void Bind(
            UnityEngine.RectTransform from,
            UnityEngine.RectTransform to,
            SlotState state,
            TalentLinkStyle style)
        {
            m_From = from;
            m_To = to;
            m_State = state;
            if (style != null) m_Style = style;
            m_Dirty = true;
            Apply();
        }

        public void SetState(SlotState state)
        {
            if (m_State == state) return;
            m_State = state;
            m_Dirty = true;
        }

        public void SetStyle(TalentLinkStyle style)
        {
            if (style == null) return;
            m_Style = style;
            m_Dirty = true;
        }

        public void MarkDirty() { m_Dirty = true; }

        private void LateUpdate()
        {
            if (m_Dirty) Apply();
        }

        private void Apply()
        {
            if (m_From == null || m_To == null || m_Style == null)
            {
                HideFrom(0);
                return;
            }
            m_Dirty = false;

            UnityEngine.RectTransform space = (UnityEngine.RectTransform)transform;
            UnityEngine.Vector2 a = ToLocal(space, m_From, new UnityEngine.Vector2(0.5f, 0f));
            UnityEngine.Vector2 b = ToLocal(space, m_To, new UnityEngine.Vector2(0.5f, 1f));

            TalentLinkGeometry.BuildCurve(m_Points, a, b, m_Style.curveTension, m_Style.curveSamples);
            TalentLinkGeometry.TrimEnds(m_Points, m_Style.startGap, m_Style.endGap);

            UnityEngine.Color endColor = m_Style.ColorOf(m_State);
            UnityEngine.Color startColor = endColor;
            startColor.a *= 1f - UnityEngine.Mathf.Clamp01(m_Style.gradientTowardsParent) * 0.75f;

            float width = m_Style.width < 1f ? 1f : m_Style.width;
            int total = m_Points.Count;
            int used = 0;

            // 虚线：按弧长分段（每段 Image 本身就是一段 dash），视觉接近自绘实现。
            bool dashed = m_Style.IsDashed(m_State) && m_Style.dashLength > 0f;
            float dash = m_Style.dashLength < 1f ? 1f : m_Style.dashLength;
            float gap = m_Style.gapLength > 0f ? m_Style.gapLength : dash;
            float period = dash + gap;
            float walked = 0f;

            for (int i = 1; i < total; i++)
            {
                UnityEngine.Vector2 p = m_Points[i - 1];
                UnityEngine.Vector2 q = m_Points[i];
                UnityEngine.Vector2 d = q - p;
                float len = d.magnitude;
                if (len < 0.01f) continue;

                float walked0 = walked;
                walked += len;

                if (dashed && period > 0.01f && (walked0 + len * 0.5f) % period >= dash)
                    continue;

                float r = total > 2 ? (float)(i - 1) / (total - 2) : 0f;
                UnityEngine.Color c = UnityEngine.Color.Lerp(startColor, endColor, UnityEngine.Mathf.Clamp01(r));

                UnityEngine.UI.Image img = Segment(used++);
                UnityEngine.RectTransform rt = (UnityEngine.RectTransform)img.transform;
                rt.anchoredPosition = (p + q) * 0.5f;
                rt.sizeDelta = new UnityEngine.Vector2(len, width);
                rt.localRotation = UnityEngine.Quaternion.Euler(
                    0f, 0f, UnityEngine.Mathf.Atan2(d.y, d.x) * UnityEngine.Mathf.Rad2Deg);
                img.color = c;
            }

            HideFrom(used);
        }

        private UnityEngine.UI.Image Segment(int index)
        {
            while (m_Segments.Count <= index)
            {
                UnityEngine.GameObject go = new UnityEngine.GameObject(
                    "Seg", typeof(UnityEngine.RectTransform), typeof(UnityEngine.UI.Image));
                UnityEngine.RectTransform rt = (UnityEngine.RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.anchorMin = new UnityEngine.Vector2(0.5f, 0.5f);
                rt.anchorMax = new UnityEngine.Vector2(0.5f, 0.5f);
                rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);

                UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
                img.raycastTarget = false;
                m_Segments.Add(img);
            }

            UnityEngine.UI.Image seg = m_Segments[index];
            if (!seg.gameObject.activeSelf) seg.gameObject.SetActive(true);
            return seg;
        }

        private void HideFrom(int index)
        {
            for (int i = index; i < m_Segments.Count; i++)
            {
                if (m_Segments[i] != null && m_Segments[i].gameObject.activeSelf)
                    m_Segments[i].gameObject.SetActive(false);
            }
        }

        /// <summary>把目标矩形上的归一化点换算到 <paramref name="space"/> 的局部坐标。</summary>
        private static UnityEngine.Vector2 ToLocal(
            UnityEngine.RectTransform space,
            UnityEngine.RectTransform target,
            UnityEngine.Vector2 anchor)
        {
            UnityEngine.Rect r = target.rect;
            UnityEngine.Vector3 local = new UnityEngine.Vector3(
                r.xMin + r.width * anchor.x,
                r.yMin + r.height * anchor.y,
                0f);
            UnityEngine.Vector3 world = target.TransformPoint(local);
            return space.InverseTransformPoint(world);
        }
    }
}
