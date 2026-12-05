// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentLinkLineRenderer.cs
// 说明: 连线的 LineRenderer 实现(当前默认实现)。
//
// 关于坐标模式(官方文档实测):
//   LineRenderer.useWorldSpace —— "If enabled, the lines are defined in world space.
//   This means the object's position is ignored, and the lines are rendered around world origin."
//   即: 关掉它, positions 就是**本地坐标**(局部空间是默认值), 线会跟随 transform 的位移/旋转/缩放。
//   所以本实现固定 useWorldSpace = false, 并把自己挂在 Canvas 下 —— CanvasScaler 缩放时线一起缩放,
//   不需要手工换算世界单位。
//
// 提交给它的点仍用 InverseTransformPoint 算到"本 transform 的局部空间":
// 这样无论父级是 RectTransform 还是普通 Transform、有没有偏移, 位置都对得上。
//
// ⚠ 已知边界: LineRenderer 是通过相机渲染的 Renderer。
//   Canvas 为 Screen Space - Overlay 时, UI 在相机之后合成, 线会被压在整层 UI 下面(不一定看得见)。
//   稳妥组合是 Screen Space - Camera / World Space, 或者改用 TalentLinkSegmentView(Image 分段, 任意 Canvas 可用)。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 用 <see cref="UnityEngine.LineRenderer"/> 画一根曲线连线。
    /// 箭头用一个子物体上的第二根 LineRenderer 画成"V"形(LineRenderer 本身画不出实心三角)。
    /// </summary>
    [UnityEngine.AddComponentMenu("HYC/Talent/Talent Link (LineRenderer)")]
    public class TalentLinkLineRenderer : UnityEngine.MonoBehaviour, ITalentLinkView
    {
        /// <summary>线的起点(通常是前置节点卡片)。</summary>
        [UnityEngine.SerializeField]
        private UnityEngine.RectTransform m_From;

        /// <summary>线的终点(通常是后继节点卡片)。</summary>
        [UnityEngine.SerializeField]
        private UnityEngine.RectTransform m_To;

        /// <summary>起点在 <see cref="m_From"/> 矩形内的归一化锚点。</summary>
        [UnityEngine.SerializeField]
        private UnityEngine.Vector2 m_FromAnchor = new UnityEngine.Vector2(0.5f, 0f);

        /// <summary>终点在 <see cref="m_To"/> 矩形内的归一化锚点。</summary>
        [UnityEngine.SerializeField]
        private UnityEngine.Vector2 m_ToAnchor = new UnityEngine.Vector2(0.5f, 1f);

        /// <summary>可视状态。</summary>
        [UnityEngine.SerializeField]
        private SlotState m_State = SlotState.Locked;

        /// <summary>样式。</summary>
        [UnityEngine.SerializeField]
        private TalentLinkStyle m_Style = new TalentLinkStyle();

        private UnityEngine.LineRenderer m_Line;
        private UnityEngine.LineRenderer m_Arrow;

        private readonly System.Collections.Generic.List<UnityEngine.Vector2> m_Points =
            new System.Collections.Generic.List<UnityEngine.Vector2>(64);

        /// <summary>兜底材质(Sprites/Default), 全进程只建一次。</summary>
        private static UnityEngine.Material s_FallbackMaterial;

        public UnityEngine.GameObject GameObject { get { return gameObject; } }

        public bool Visible
        {
            get { return enabled; }
            set { enabled = value; }
        }

        public UnityEngine.RectTransform From { get { return m_From; } }
        public UnityEngine.RectTransform To { get { return m_To; } }
        public SlotState State { get { return m_State; } }

        private UnityEngine.LineRenderer Line
        {
            get
            {
                if (m_Line == null) m_Line = EnsureLine(gameObject, true);
                return m_Line;
            }
        }

        private UnityEngine.LineRenderer ArrowLine
        {
            get
            {
                if (m_Arrow == null)
                {
                    UnityEngine.Transform t = transform.Find("Arrow");
                    UnityEngine.GameObject go;
                    if (t == null)
                    {
                        go = new UnityEngine.GameObject("Arrow");
                        go.layer = gameObject.layer;
                        go.transform.SetParent(transform, false);
                    }
                    else
                    {
                        go = t.gameObject;
                    }
                    m_Arrow = EnsureLine(go, false);
                }
                return m_Arrow;
            }
        }

        private void OnEnable()
        {
            MarkDirty();
        }

        private void OnValidate()
        {
            MarkDirty();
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
            MarkDirty();
        }

        public void SetAnchors(UnityEngine.Vector2 fromAnchor, UnityEngine.Vector2 toAnchor)
        {
            m_FromAnchor = fromAnchor;
            m_ToAnchor = toAnchor;
            MarkDirty();
        }

        public void SetState(SlotState state)
        {
            if (m_State == state) return;
            m_State = state;
            MarkDirty();
        }

        public void SetStyle(TalentLinkStyle style)
        {
            if (style == null) return;
            m_Style = style;
            MarkDirty();
        }

        public void MarkDirty()
        {
            if (!isActiveAndEnabled) return;
            Rebuild();
        }

        private void Rebuild()
        {
            if (m_From == null || m_To == null || m_Style == null) return;

            UnityEngine.LineRenderer lr = Line;

            UnityEngine.Vector2 a = ToLocal(transform, m_From, m_FromAnchor);
            UnityEngine.Vector2 b = ToLocal(transform, m_To, m_ToAnchor);

            TalentLinkGeometry.BuildCurve(m_Points, a, b, m_Style.curveTension, m_Style.curveSamples);
            TalentLinkGeometry.TrimEnds(m_Points, m_Style.startGap, m_Style.endGap);
            if (m_Points.Count < 2) return;

            UnityEngine.Color end = m_Style.ColorOf(m_State);
            UnityEngine.Color start = end;
            start.a *= 1f - UnityEngine.Mathf.Clamp01(m_Style.gradientTowardsParent) * 0.75f;

            // LineRenderer 没有真虚线: 锁定态要么贴图平铺, 要么降透明度。这里做后者(零额外资产依赖)。
            bool dim = m_Style.IsDashed(m_State);
            if (dim && m_Style.dashTexture == null)
            {
                start.a *= 0.65f;
                end.a *= 0.65f;
            }

            lr.widthMultiplier = m_Style.width;
            lr.numCornerVertices = m_Style.cornerVertices;
            lr.numCapVertices = m_Style.capVertices;
            lr.startColor = start;
            lr.endColor = end;
            lr.material = ResolveMaterial();
            ApplySorting(lr);

            if (m_Style.dashTexture != null)
            {
                // 真虚线需要材质上就带这张"实-空"贴图; 这里只切贴图模式, 不去改材质实例
                // (每帧重建时改 mainTexture 会共享材质、还会产生分配)。
                lr.textureMode = UnityEngine.LineTextureMode.Tile;
            }
            else
            {
                lr.textureMode = UnityEngine.LineTextureMode.Stretch;
            }

            lr.positionCount = m_Points.Count;
            for (int i = 0; i < m_Points.Count; i++)
            {
                UnityEngine.Vector2 p = m_Points[i];
                lr.SetPosition(i, new UnityEngine.Vector3(p.x, p.y, 0f));
            }

            RebuildArrow(end);
        }

        /// <summary>箭头: 用第二根 LineRenderer 画 V 形(三段点), 贴在终点外侧。</summary>
        private void RebuildArrow(UnityEngine.Color color)
        {
            if (m_Style.arrowSize <= 0f || m_Points.Count < 2)
            {
                if (m_Arrow != null) m_Arrow.positionCount = 0;
                return;
            }

            UnityEngine.Vector2 tip = m_Points[m_Points.Count - 1];
            UnityEngine.Vector2 dir = UnityEngine.Vector2.zero;
            for (int i = m_Points.Count - 2; i >= 0; i--)
            {
                UnityEngine.Vector2 d = tip - m_Points[i];
                if (d.sqrMagnitude > 0.000001f)
                {
                    dir = d.normalized;
                    break;
                }
            }
            if (dir == UnityEngine.Vector2.zero)
            {
                if (m_Arrow != null) m_Arrow.positionCount = 0;
                return;
            }

            float size = m_Style.arrowSize;
            float halfWidth = size * m_Style.arrowWidthRatio * 0.5f;
            UnityEngine.Vector2 nrm = new UnityEngine.Vector2(-dir.y, dir.x) * halfWidth;
            UnityEngine.Vector2 back = tip - dir * size;

            UnityEngine.LineRenderer ar = ArrowLine;
            ar.widthMultiplier = m_Style.width;
            ar.numCapVertices = 0;
            ar.numCornerVertices = 0;
            ar.startColor = color;
            ar.endColor = color;
            ar.material = ResolveMaterial();
            ar.textureMode = UnityEngine.LineTextureMode.Stretch;
            ApplySorting(ar);

            ar.positionCount = 3;
            ar.SetPosition(0, new UnityEngine.Vector3(back.x + nrm.x, back.y + nrm.y, 0f));
            ar.SetPosition(1, new UnityEngine.Vector3(tip.x, tip.y, 0f));
            ar.SetPosition(2, new UnityEngine.Vector3(back.x - nrm.x, back.y - nrm.y, 0f));
        }

        /// <summary>创建/初始化一个 LineRenderer: 关掉世界坐标(用局部坐标)、关阴影。</summary>
        private static UnityEngine.LineRenderer EnsureLine(UnityEngine.GameObject go, bool mainLine)
        {
            UnityEngine.LineRenderer lr = go.GetComponent<UnityEngine.LineRenderer>();
            if (lr == null) lr = go.AddComponent<UnityEngine.LineRenderer>();

            lr.useWorldSpace = false;   // 局部坐标: 跟随 transform(含 CanvasScaler 的缩放)
            lr.alignment = UnityEngine.LineAlignment.View;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.generateLightingData = false;
            lr.loop = false;
            if (mainLine) lr.textureMode = UnityEngine.LineTextureMode.Stretch;
            return lr;
        }

        private void ApplySorting(UnityEngine.LineRenderer lr)
        {
            int baseOrder = 0;
            UnityEngine.Canvas canvas = GetComponentInParent<UnityEngine.Canvas>();
            if (canvas != null) baseOrder = canvas.sortingOrder;

            if (!string.IsNullOrEmpty(m_Style.sortingLayerName))
                lr.sortingLayerName = m_Style.sortingLayerName;

            lr.sortingOrder = baseOrder + m_Style.orderInLayerOffset;
        }

        private UnityEngine.Material ResolveMaterial()
        {
            if (m_Style != null && m_Style.material != null) return m_Style.material;

            if (s_FallbackMaterial == null)
            {
                UnityEngine.Shader shader = UnityEngine.Shader.Find("Sprites/Default");
                if (shader != null) s_FallbackMaterial = new UnityEngine.Material(shader);
            }
            return s_FallbackMaterial;
        }

        /// <summary>把目标矩形上的归一化点换算到 <paramref name="space"/> 的局部坐标。</summary>
        private static UnityEngine.Vector2 ToLocal(
            UnityEngine.Transform space,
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
