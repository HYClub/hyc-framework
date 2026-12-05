// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentLinkStyle.cs
// 说明: 连线可视样式(宽度/曲率/采样/虚线/四态颜色/箭头/排序)。纯数据, 不含绘制代码。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 连线样式。挂在 <see cref="TalentLinkLayer"/> 上, 由它复制给每根生成的线。
    ///
    /// <para><b>尺寸单位是 UI 局部单位(像素)</b>, 与 Canvas 参考分辨率一致。
    /// 两种渲染实现(<see cref="TalentLinkLineRenderer"/> / <see cref="TalentLinkSegmentView"/>)共用本样式。</para>
    /// </summary>
    [System.Serializable]
    public class TalentLinkStyle
    {
        /// <summary>线宽(像素)。建议 2~6。</summary>
        public float width = 4f;

        /// <summary>曲线张力: 0 = 直线, 0.5 = 标准 S 形, 1 = 夸张大弯。</summary>
        [UnityEngine.Range(0f, 1f)]
        public float curveTension = 0.5f;

        /// <summary>贝塞尔采样段数。8 段在 900px 长的连线上肉眼可见折角, 16 段足够。</summary>
        public int curveSamples = 16;

        /// <summary>
        /// 虚线段长(像素)。0 = 实线。
        /// <para><b>只在 <see cref="TalentLinkRenderMode.UiGraphic"/> 下有效</b> —— UGUI 网格能按弧长切虚线。
        /// LineRenderer 做不到真虚线(它只能靠贴图平铺), 那边用 <see cref="dashTexture"/> 或降透明度代替。</para>
        /// </summary>
        public float dashLength = 12f;

        /// <summary>虚线间隔(像素)。</summary>
        public float gapLength = 8f;

        /// <summary>
        /// 虚线贴图(<b>LineRenderer 模式专用</b>)。配一长段"实-空"纹理 + textureMode=Tile 可近似虚线;
        /// 留空则锁定态画成实线但半透明。
        /// </summary>
        public UnityEngine.Sprite dashTexture;

        /// <summary>箭头长度(像素)。0 = 不画箭头。</summary>
        public float arrowSize = 12f;

        /// <summary>箭头宽度相对长度的比例。</summary>
        public float arrowWidthRatio = 0.55f;

        /// <summary>起点缩进(像素): 线从父卡片边缘再退这么多才开始, 否则线头被卡片边框压住。</summary>
        public float startGap = 4f;

        /// <summary>
        /// 终点缩进(像素): 线在子卡片外这么多就停。
        /// <para><b>箭头必须有它</b> —— 箭头画在终点, 不缩进会被卡片整块盖掉(渲染核对时发现)。</para>
        /// </summary>
        public float endGap = 8f;

        /// <summary>锁定态颜色(灰)。</summary>
        public UnityEngine.Color lockedColor = new UnityEngine.Color(0.42f, 0.42f, 0.42f, 1f);

        /// <summary>可解锁态颜色(绿)。</summary>
        public UnityEngine.Color availableColor = new UnityEngine.Color(0.486f, 0.765f, 0.416f, 1f);

        /// <summary>可升级态颜色(暖金)。</summary>
        public UnityEngine.Color upgradableColor = new UnityEngine.Color(0.788f, 0.631f, 0.227f, 1f);

        /// <summary>已满级态颜色(亮金)。</summary>
        public UnityEngine.Color completedColor = new UnityEngine.Color(0.878f, 0.71f, 0.32f, 1f);

        /// <summary>起点淡化程度: 0 = 整根同色, 0.35 左右能看出"从父节点来"。</summary>
        [UnityEngine.Range(0f, 1f)]
        public float gradientTowardsParent = 0.35f;

        /// <summary>锁定态是否画成虚线/半透明(表达"路线存在但走不通")。</summary>
        public bool dashLocked = true;

        /// <summary>可选材质。留空时: UiGraphic 用 UGUI 默认材质, LineRenderer 用 Sprites/Default。</summary>
        public UnityEngine.Material material;

        // ---- 以下仅 LineRenderer 模式使用 ----

        /// <summary>排序层名。留空 = 不设置(沿用 Canvas 所在层)。</summary>
        public string sortingLayerName = "";

        /// <summary>相对排序偏移。线要画在卡片<b>下面</b>, 通常填 -1。</summary>
        public int orderInLayerOffset = -1;

        /// <summary>拐角平滑段数(LineRenderer 的 numCornerVertices)。</summary>
        public int cornerVertices = 4;

        /// <summary>端点圆头段数(LineRenderer 的 numCapVertices)。</summary>
        public int capVertices = 2;

        /// <summary>该状态下的颜色。</summary>
        public UnityEngine.Color ColorOf(SlotState state)
        {
            switch (state)
            {
                case SlotState.Available: return availableColor;
                case SlotState.Upgradable: return upgradableColor;
                case SlotState.Unlocked: return completedColor;
                default: return lockedColor;
            }
        }

        /// <summary>该状态是否画虚线(UiGraphic 模式真虚线; LineRenderer 模式靠贴图/半透明)。</summary>
        public bool IsDashed(SlotState state)
        {
            return dashLocked && state == SlotState.Locked;
        }

        /// <summary>把另一份样式的值全部拷进来(全局换肤时用)。</summary>
        public void CopyFrom(TalentLinkStyle other)
        {
            if (other == null) return;
            width = other.width;
            curveTension = other.curveTension;
            curveSamples = other.curveSamples;
            dashLength = other.dashLength;
            gapLength = other.gapLength;
            dashTexture = other.dashTexture;
            arrowSize = other.arrowSize;
            arrowWidthRatio = other.arrowWidthRatio;
            startGap = other.startGap;
            endGap = other.endGap;
            lockedColor = other.lockedColor;
            availableColor = other.availableColor;
            upgradableColor = other.upgradableColor;
            completedColor = other.completedColor;
            gradientTowardsParent = other.gradientTowardsParent;
            dashLocked = other.dashLocked;
            material = other.material;
            sortingLayerName = other.sortingLayerName;
            orderInLayerOffset = other.orderInLayerOffset;
            cornerVertices = other.cornerVertices;
            capVertices = other.capVertices;
        }
    }
}
