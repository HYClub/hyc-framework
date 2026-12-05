// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentStyleProfile.cs
// 说明: 四态视觉的**单一真源**: 底图/边框/角标/色调/标题色/按钮文案。
//       挂到 TalentTreeView 上一个引用即可; 多棵树共用同一份 ⇒ 换肤 = 换资产。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 一种状态的视觉定义。
    ///
    /// <para><b>底图与边框都建议做成九宫格(Sprite Border)</b>, 并在 Image 上设 <c>type = Sliced</c>:
    /// 卡片尺寸改变时不会糊、不会把圆角拉成椭圆。</para>
    /// </summary>
    [System.Serializable]
    public class TalentStateVisual
    {
        /// <summary>对应哪一态(四态各一条)。</summary>
        public SlotState state = SlotState.Locked;

        /// <summary>卡片底图(九宫格)。</summary>
        public UnityEngine.Sprite background;

        /// <summary>卡片边框(九宫格)。可与底图合一, 也可以单独一层做描边/外发光。</summary>
        public UnityEngine.Sprite border;

        /// <summary>右上角状态角标(锁 / ↑ / ✓)。可留空。</summary>
        public UnityEngine.Sprite badgeIcon;

        /// <summary>叠在底图上的色调(白 = 原色)。</summary>
        public UnityEngine.Color backgroundTint = UnityEngine.Color.white;

        /// <summary>标题文字颜色。</summary>
        public UnityEngine.Color titleColor = new UnityEngine.Color(0.9f, 0.9f, 0.9f, 1f);

        /// <summary>
        /// 按钮文案模板。<c>{cost}</c> 会被替换成本节点的总消耗点数。
        /// 例: <c>解锁 · {cost} 点</c> / <c>升级 · {cost} 点</c> / <c>已完成</c>。
        /// </summary>
        public string buttonLabel = "解锁 · {cost} 点";

        /// <summary>该态下按钮是否可点。</summary>
        public bool interactable;

        /// <summary>该态下节点图标是否去饱和(锁定态常用)。</summary>
        public bool desaturateIcon;

        /// <summary>该态下是否给图标加高亮描边(满级态常用)。</summary>
        public bool glowIcon;
    }

    /// <summary>
    /// 四态视觉资产。由生成器读取(烘焙进卡片), 也由运行期读取(换肤不必重新生成)。
    ///
    /// <para><b>为什么不做成组件内联字段:</b>四态 × 3 张贴图 × 多棵树 = 每个 prefab 各存一份,
    /// 改一次要改 N 处, 美术交付时也没法一次给全。</para>
    /// </summary>
    [UnityEngine.CreateAssetMenu(menuName = "HYC Framework/Talent/Style Profile", fileName = "NewTalentStyle")]
    public class TalentStyleProfile : UnityEngine.ScriptableObject
    {
        /// <summary>四态视觉(按 <see cref="SlotState"/> 查找, 不依赖数组顺序)。</summary>
        [UnityEngine.SerializeField]
        private System.Collections.Generic.List<TalentStateVisual> m_States =
            new System.Collections.Generic.List<TalentStateVisual>();

        /// <summary>节点没配 <see cref="TalentNode.icon"/> 时的兜底图(美术未出图阶段用)。</summary>
        public UnityEngine.Sprite defaultNodeIcon;

        /// <summary>节点卡片的默认尺寸(生成器用它铺初版布局)。</summary>
        public UnityEngine.Vector2 nodeSize = new UnityEngine.Vector2(150f, 96f);

        /// <summary>节点图标方块边长。</summary>
        public float iconSize = 34f;

        /// <summary>四态条目(只读)。</summary>
        public System.Collections.Generic.IList<TalentStateVisual> States { get { return m_States; } }

        /// <summary>四态缺失时的运行期兜底(静态缓存, 避免 Play 时把资产标脏 + 每帧分配)。</summary>
        private static readonly TalentStateVisual[] s_Fallback = new TalentStateVisual[4];

        /// <summary>
        /// 取某状态的视觉定义, <b>永远返回非 null</b> —— 调用方不必写判空分支。
        ///
        /// <para>缺失时的行为分两种: <b>编辑器里</b>就地补一条进资产(这样 Inspector 能看到并填图);
        /// <b>运行期</b>只返回静态兜底、<b>不改资产</b>(Play 时改 ScriptableObject 会标脏且每帧分配)。</para>
        /// </summary>
        public TalentStateVisual Get(SlotState state)
        {
            if (m_States == null) m_States = new System.Collections.Generic.List<TalentStateVisual>();

            for (int i = 0; i < m_States.Count; i++)
            {
                if (m_States[i] != null && m_States[i].state == state) return m_States[i];
            }

            if (UnityEngine.Application.isPlaying)
            {
                int idx = (int)state;
                if (idx < 0 || idx >= s_Fallback.Length) idx = 0;
                if (s_Fallback[idx] == null) s_Fallback[idx] = CreateDefault(state);
                return s_Fallback[idx];
            }

            TalentStateVisual v = CreateDefault(state);
            m_States.Add(v);
            return v;
        }

        /// <summary>补齐四态(编辑器菜单用; 幂等)。</summary>
        public void EnsureAllStates()
        {
            Get(SlotState.Locked);
            Get(SlotState.Available);
            Get(SlotState.Upgradable);
            Get(SlotState.Unlocked);
        }

        /// <summary>给某状态造一条出厂默认视觉(文案/色值开箱可用, 贴图留空待美术填)。</summary>
        public static TalentStateVisual CreateDefault(SlotState state)
        {
            TalentStateVisual v = new TalentStateVisual();
            v.state = state;

            switch (state)
            {
                case SlotState.Available:
                    v.titleColor = new UnityEngine.Color(0.85f, 0.95f, 0.82f, 1f);
                    v.buttonLabel = "解锁 · {cost} 点";
                    v.interactable = true;
                    break;

                case SlotState.Upgradable:
                    v.titleColor = new UnityEngine.Color(0.96f, 0.91f, 0.78f, 1f);
                    v.buttonLabel = "升级 · {cost} 点";
                    v.interactable = true;
                    break;

                case SlotState.Unlocked:
                    v.titleColor = new UnityEngine.Color(0.98f, 0.94f, 0.84f, 1f);
                    v.buttonLabel = "已完成";
                    v.interactable = false;
                    v.glowIcon = true;
                    break;

                default: // Locked
                    v.titleColor = new UnityEngine.Color(0.62f, 0.62f, 0.62f, 1f);
                    v.backgroundTint = new UnityEngine.Color(0.85f, 0.85f, 0.85f, 1f);
                    v.buttonLabel = "前置未满足";
                    v.interactable = false;
                    v.desaturateIcon = true;
                    break;
            }
            return v;
        }
    }
}
