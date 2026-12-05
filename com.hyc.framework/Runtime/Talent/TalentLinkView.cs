// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentLinkView.cs
// 说明: 连线的"视图"抽象 —— 让 TalentLinkLayer 可以同时支持多种渲染实现:
//         · TalentLinkLineRenderer  —— LineRenderer(useWorldSpace=false, 本地坐标)
//         · TalentLinkSegmentView   —— 曲线分段, 每段一个 Image(任意 Canvas 可用)
//       两者几何算法完全相同(TalentLinkGeometry), 只差"最后怎么提交给显卡"。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 一根连线的视图接口。<see cref="TalentLinkLayer"/> 只认这个接口, 不认具体实现,
    /// 于是"换渲染方式"不牵动上层(生成器/状态机都不用改)。
    /// </summary>
    public interface ITalentLinkView
    {
        /// <summary>所属 GameObject(销毁用)。</summary>
        UnityEngine.GameObject GameObject { get; }

        /// <summary>绑两端 + 状态 + 样式。</summary>
        void Bind(
            UnityEngine.RectTransform from,
            UnityEngine.RectTransform to,
            SlotState state,
            TalentLinkStyle style);

        /// <summary>只换状态(不重建对象)。</summary>
        void SetState(SlotState state);

        /// <summary>只换样式。</summary>
        void SetStyle(TalentLinkStyle style);

        /// <summary>端点移动后请求重算几何。</summary>
        void MarkDirty();

        /// <summary>显隐(锁定态整体隐藏时用)。</summary>
        bool Visible { get; set; }
    }
}
