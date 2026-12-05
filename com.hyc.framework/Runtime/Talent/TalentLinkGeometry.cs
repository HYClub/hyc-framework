// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentLinkGeometry.cs
// 说明: 连线的**纯几何**部分 —— 曲线采样 / 带状网格 / 虚线 / 箭头, 全部写进 UGUI 的 VertexHelper。
//
// 设计要点:
//   · 所有坐标都是"线所在的 RectTransform 的局部坐标", 与相机、Canvas 渲染模式无关
//     ⇒ Screen Space - Overlay / Camera / World Space 三种画布都能用(LineRenderer 只能后两种)。
//   · 不做自己的 Mesh 资产、不开新的 CanvasRenderer 批次: 顶点直接进 UGUI 合批,
//     同一图集/材质的线会被 Canvas 合并成一个 DrawCall。
//   · 每个三角面单独 4 顶点(而不是共享顶点索引): 换来"每段独立法线 + 独立颜色",
//     代价是顶点量约 ×1.5 —— 一条 16 段的线约 130 顶点, 百来根线仍在 UGUI 常规量级内。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 连线几何工具。全部静态方法, 无状态, 可被任意连线视图共用。
    /// </summary>
    public static class TalentLinkGeometry
    {
        /// <summary>折线总长(像素)。虚线按弧长切分、渐变按弧长插值都依赖它。</summary>
        public static float TotalLength(System.Collections.Generic.List<UnityEngine.Vector2> pts)
        {
            if (pts == null || pts.Count < 2) return 0f;
            float sum = 0f;
            for (int i = 1; i < pts.Count; i++)
                sum += UnityEngine.Vector2.Distance(pts[i - 1], pts[i]);
            return sum;
        }

        /// <summary>
        /// 三次贝塞尔采样成折线(默认 S 形)。
        /// <para>控制点沿<b>主轴</b>偏移 <c>tension</c> 倍: 竖直布局时沿 Y、水平布局时沿 X。
        /// 这样"上下相连"的线呈 S 形、"左右相连"的线呈波纹, 都不会出现直角折线。</para>
        /// </summary>
        public static void BuildCurve(
            System.Collections.Generic.List<UnityEngine.Vector2> outPoints,
            UnityEngine.Vector2 from,
            UnityEngine.Vector2 to,
            float tension,
            int samples)
        {
            if (outPoints == null) return;
            outPoints.Clear();

            int n = samples < 1 ? 1 : samples;

            float dx = (to.x - from.x) * UnityEngine.Mathf.Clamp01(tension);
            float dy = (to.y - from.y) * UnityEngine.Mathf.Clamp01(tension);

            UnityEngine.Vector2 c1;
            UnityEngine.Vector2 c2;
            if (UnityEngine.Mathf.Abs(dy) >= UnityEngine.Mathf.Abs(dx))
            {
                c1 = new UnityEngine.Vector2(from.x, from.y + dy);
                c2 = new UnityEngine.Vector2(to.x, to.y - dy);
            }
            else
            {
                c1 = new UnityEngine.Vector2(from.x + dx, from.y);
                c2 = new UnityEngine.Vector2(to.x - dx, to.y);
            }

            for (int i = 0; i <= n; i++)
            {
                float t = n == 0 ? 0f : (float)i / n;
                outPoints.Add(CubicBezier(from, c1, c2, to, t));
            }
        }

        /// <summary>
        /// 把折线两端各缩进一段弧长(起点 gap 从父卡片边缘退、终点 gap 让箭头落在卡片外)。
        /// <para>无法缩进(线比 gap 还短)时保持原样, 绝不返回少于 2 个点的折线 —— 调用方可以直接当它成功。</para>
        /// </summary>
        public static void TrimEnds(System.Collections.Generic.List<UnityEngine.Vector2> pts, float startGap, float endGap)
        {
            if (pts == null || pts.Count < 2) return;
            if (startGap > 0f) TrimFront(pts, startGap);
            if (endGap > 0f) TrimBack(pts, endGap);
        }

        /// <summary>三次贝塞尔求值。</summary>
        public static UnityEngine.Vector2 CubicBezier(
            UnityEngine.Vector2 p0, UnityEngine.Vector2 p1, UnityEngine.Vector2 p2, UnityEngine.Vector2 p3, float t)
        {
            float u = 1f - t;
            float uu = u * u;
            float tt = t * t;
            float a = uu * u;
            float b = 3f * uu * t;
            float c = 3f * u * tt;
            float d = tt * t;
            return new UnityEngine.Vector2(
                a * p0.x + b * p1.x + c * p2.x + d * p3.x,
                a * p0.y + b * p1.y + c * p2.y + d * p3.y);
        }

        /// <summary>从起点切掉 <paramref name="amount"/> 弧长; 切不动就原样保留。</summary>
        private static void TrimFront(System.Collections.Generic.List<UnityEngine.Vector2> pts, float amount)
        {
            float acc = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float len = UnityEngine.Vector2.Distance(pts[i - 1], pts[i]);
                if (acc + len >= amount)
                {
                    float t = len <= 0.0001f ? 0f : (amount - acc) / len;
                    UnityEngine.Vector2 cut = UnityEngine.Vector2.Lerp(pts[i - 1], pts[i], t);
                    // 至少留两点, 否则线会整根消失(极短连线 + 大 gap 时会发生)。
                    if (pts.Count - i + 1 < 2) return;
                    pts.RemoveRange(0, i);
                    pts.Insert(0, cut);
                    return;
                }
                acc += len;
            }
        }

        /// <summary>从终点切掉 <paramref name="amount"/> 弧长; 切不动就原样保留。</summary>
        private static void TrimBack(System.Collections.Generic.List<UnityEngine.Vector2> pts, float amount)
        {
            float acc = 0f;
            for (int i = pts.Count - 1; i >= 1; i--)
            {
                float len = UnityEngine.Vector2.Distance(pts[i - 1], pts[i]);
                if (acc + len >= amount)
                {
                    float t = len <= 0.0001f ? 0f : (amount - acc) / len;
                    UnityEngine.Vector2 cut = UnityEngine.Vector2.Lerp(pts[i], pts[i - 1], t);
                    if (i < 2) return;
                    pts.RemoveRange(i, pts.Count - i);
                    pts.Add(cut);
                    return;
                }
                acc += len;
            }
        }

        /// <summary>把折线扩成带宽度与渐变的实线(每段一个四边形)。</summary>
        public static void EmitRibbon(
            UnityEngine.UI.VertexHelper vh,
            System.Collections.Generic.List<UnityEngine.Vector2> pts,
            float width,
            UnityEngine.Color startColor,
            UnityEngine.Color endColor)
        {
            if (vh == null || pts == null || pts.Count < 2) return;

            // 先清空: Graphic 的约定是 OnPopulateMesh 负责产出**全量**顶点, 而不是追加。
            vh.Clear();

            float total = TotalLength(pts);
            float walked = 0f;

            for (int i = 1; i < pts.Count; i++)
            {
                UnityEngine.Vector2 a = pts[i - 1];
                UnityEngine.Vector2 b = pts[i];
                float len = UnityEngine.Vector2.Distance(a, b);
                if (len < 0.0001f) continue;

                float r0 = total <= 0f ? 0f : walked / total;
                float r1 = total <= 0f ? 1f : (walked + len) / total;

                EmitQuad(vh, a, b, width,
                    UnityEngine.Color.Lerp(startColor, endColor, r0),
                    UnityEngine.Color.Lerp(startColor, endColor, r1));

                walked += len;
            }
        }

        /// <summary>虚线: 按弧长在 on/off 之间切换, 只在 on 段发四边形。折角处不留缝隙。</summary>
        public static void EmitDashed(
            UnityEngine.UI.VertexHelper vh,
            System.Collections.Generic.List<UnityEngine.Vector2> pts,
            float width,
            float dash,
            float gap,
            UnityEngine.Color startColor,
            UnityEngine.Color endColor)
        {
            if (vh == null || pts == null || pts.Count < 2) return;

            // 虚线参数非法 ⇒ 退化成实线, 不画一根空线。
            if (dash <= 0f)
            {
                EmitRibbon(vh, pts, width, startColor, endColor);
                return;
            }

            vh.Clear();

            float total = TotalLength(pts);
            float gapLen = gap <= 0f ? dash : gap;
            float walked = 0f;
            float phase = 0f;
            bool on = true;

            for (int i = 1; i < pts.Count; i++)
            {
                UnityEngine.Vector2 p = pts[i - 1];
                UnityEngine.Vector2 q = pts[i];
                float len = UnityEngine.Vector2.Distance(p, q);
                if (len < 0.0001f) continue;

                UnityEngine.Vector2 dir = (q - p) / len;
                float t = 0f;

                while (t < len - 0.0001f)
                {
                    float segLen = on ? dash : gapLen;
                    float remain = segLen - phase;
                    if (remain <= 0.0001f)
                    {
                        on = !on;
                        phase = 0f;
                        continue;
                    }

                    float step = UnityEngine.Mathf.Min(remain, len - t);

                    if (on && step > 0.5f)
                    {
                        UnityEngine.Vector2 s0 = p + dir * t;
                        UnityEngine.Vector2 s1 = p + dir * (t + step);
                        float r0 = total <= 0f ? 0f : (walked + t) / total;
                        float r1 = total <= 0f ? 0f : (walked + t + step) / total;
                        EmitQuad(vh, s0, s1, width,
                            UnityEngine.Color.Lerp(startColor, endColor, r0),
                            UnityEngine.Color.Lerp(startColor, endColor, r1));
                    }

                    t += step;
                    phase += step;
                    if (phase >= segLen - 0.0001f)
                    {
                        on = !on;
                        phase = 0f;
                    }
                }

                walked += len;
            }
        }

        /// <summary>在折线末端画一个指向终点的等腰三角形箭头。</summary>
        public static void EmitArrow(
            UnityEngine.UI.VertexHelper vh,
            System.Collections.Generic.List<UnityEngine.Vector2> pts,
            float size,
            float widthRatio,
            UnityEngine.Color color)
        {
            if (vh == null || pts == null || pts.Count < 2 || size <= 0f) return;

            UnityEngine.Vector2 tip = pts[pts.Count - 1];

            // 方向取"最后一段非零向量": 终点重合时(卡片上下叠在一起)不会除零。
            UnityEngine.Vector2 dir = UnityEngine.Vector2.zero;
            for (int i = pts.Count - 2; i >= 0; i--)
            {
                UnityEngine.Vector2 d = tip - pts[i];
                if (d.sqrMagnitude > 0.000001f)
                {
                    dir = d.normalized;
                    break;
                }
            }
            if (dir == UnityEngine.Vector2.zero) return;

            UnityEngine.Vector2 back = tip - dir * size;
            UnityEngine.Vector2 nrm = new UnityEngine.Vector2(-dir.y, dir.x) * (size * widthRatio * 0.5f);

            int b0 = vh.currentVertCount;
            vh.AddVert(new UnityEngine.Vector3(back.x - nrm.x, back.y - nrm.y, 0f), color, UnityEngine.Vector2.zero);
            vh.AddVert(new UnityEngine.Vector3(back.x + nrm.x, back.y + nrm.y, 0f), color, UnityEngine.Vector2.zero);
            vh.AddVert(new UnityEngine.Vector3(tip.x, tip.y, 0f), color, UnityEngine.Vector2.zero);
            vh.AddTriangle(b0, b0 + 1, b0 + 2);
        }

        /// <summary>一段带宽度的四边形(a→b), 两端各带一个颜色。</summary>
        private static void EmitQuad(
            UnityEngine.UI.VertexHelper vh,
            UnityEngine.Vector2 a,
            UnityEngine.Vector2 b,
            float width,
            UnityEngine.Color colorA,
            UnityEngine.Color colorB)
        {
            UnityEngine.Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.0001f) return;

            float half = (width < 0.5f ? 0.5f : width) * 0.5f;
            UnityEngine.Vector2 nrm = new UnityEngine.Vector2(-d.y / len, d.x / len) * half;

            int i0 = vh.currentVertCount;
            vh.AddVert(new UnityEngine.Vector3(a.x - nrm.x, a.y - nrm.y, 0f), colorA, UnityEngine.Vector2.zero);
            vh.AddVert(new UnityEngine.Vector3(a.x + nrm.x, a.y + nrm.y, 0f), colorA, UnityEngine.Vector2.zero);
            vh.AddVert(new UnityEngine.Vector3(b.x + nrm.x, b.y + nrm.y, 0f), colorB, UnityEngine.Vector2.zero);
            vh.AddVert(new UnityEngine.Vector3(b.x - nrm.x, b.y - nrm.y, 0f), colorB, UnityEngine.Vector2.zero);

            vh.AddTriangle(i0, i0 + 1, i0 + 2);
            vh.AddTriangle(i0, i0 + 2, i0 + 3);
        }
    }
}
