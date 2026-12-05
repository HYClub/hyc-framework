// =============================================================================
//  HYCSimple · 天赋树示例 · 运行期演示
//
//  演示什么：把 TalentTreeView 挂上真正的状态机，点卡片推进四态。
//      Locked ──(前置满足 & 点数够)──> Available ──点──> Upgradable ──点──> Unlocked
//  与 BT / Attr 示例的区别：天赋树**不需要导出 Blob** ——
//  TalentTreeAsset 在 Runtime 程序集，打包即用（设计取向见 TalentTreeAsset.cs 顶部注释）。
//
//  谁创建这些物体：HYCSimpleTalentSampleBuilder（编辑器菜单
//  「HYC Framework/Samples/Talent/创建示例天赋面板」），
//  它会建好 树资产 + 样式资产 + Canvas + 面板，并把本组件挂上去、把 view 指好。
//
//  ⚠ 本示例只碰"传进来的那个 view"，不碰任何框架全局单例，所以不会污染宿主。
//  ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名，不引入 using 命名空间。
// =============================================================================

namespace HYC.Simple
{
    /// <summary>
    /// 天赋面板示例控制器：给 <see cref="HYC.Framework.Talent.TalentTreeView"/> 注入一个
    /// "点数从哪来"的实现，并提供几个调试入口。
    /// </summary>
    [UnityEngine.AddComponentMenu("HYC Simple/Talent/Talent Demo")]
    public class HYCSimpleTalentDemo : UnityEngine.MonoBehaviour
    {
        /// <summary>要驱动的天赋面板(由示例生成器填好)。</summary>
        public HYC.Framework.Talent.TalentTreeView view;

        /// <summary>进 Play 时自动 Initialize。关掉它就可以手动调 <see cref="Initialize"/> 做对照实验。</summary>
        public bool autoInitialize = true;

        /// <summary>示例点数池。天赋树不认识"技能点"是什么，它只按 attrKey 问你要数量。</summary>
        public int skillPoints = 6;

        private Provider m_Provider;

        private void Start()
        {
            if (!autoInitialize) return;
            Initialize();
        }

        /// <summary>手动初始化(关掉 autoInitialize 时用)。</summary>
        public void Initialize()
        {
            if (view == null)
            {
                UnityEngine.Debug.LogWarning("[HYCSimple] HYCSimpleTalentDemo 没有指定 view。");
                return;
            }
            if (m_Provider == null) m_Provider = new Provider(this);
            view.Initialize(m_Provider);
            UnityEngine.Debug.Log("[HYCSimple] 天赋面板已初始化，初始点数 = " + skillPoints +
                                  "。点卡片即可解锁/升级(四态: 锁定→可解锁→可升级→满级)。");
        }

        /// <summary>加/减点数后重新刷新四态(直接改 public 字段不会自动触发)。</summary>
        public void AddPoints(int delta)
        {
            skillPoints = UnityEngine.Mathf.Max(0, skillPoints + delta);
            if (view != null && view.Runtime != null) view.RefreshAll();
            UnityEngine.Debug.Log("[HYCSimple] 点数 = " + skillPoints);
        }

        [UnityEngine.ContextMenu("+3 点数")]
        private void CtxAddPoints() { AddPoints(3); }

        [UnityEngine.ContextMenu("-3 点数")]
        private void CtxSpendPoints() { AddPoints(-3); }

        [UnityEngine.ContextMenu("全部重置(重新初始化)")]
        private void CtxReset()
        {
            m_Provider = null;
            Initialize();
        }

        /// <summary>点数提供器：天赋树只认 attrKey，"技能点"这个语义属于游戏侧。</summary>
        private sealed class Provider : HYC.Framework.Talent.ITalentResourceProvider
        {
            private readonly HYCSimpleTalentDemo m_Owner;

            public Provider(HYCSimpleTalentDemo owner) { m_Owner = owner; }

            public int GetAvailable(string attrKey) { return m_Owner.skillPoints; }

            public bool Consume(string attrKey, int amount)
            {
                if (m_Owner.skillPoints < amount) return false;
                m_Owner.skillPoints -= amount;
                return true;
            }
        }
    }
}
