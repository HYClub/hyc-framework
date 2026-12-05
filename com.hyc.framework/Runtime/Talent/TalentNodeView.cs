// ============================================================
// HYC Framework - 天赋树模块(Runtime)
// 文件: Runtime/Talent/TalentNodeView.cs
// 说明: 单张天赋卡片的运行期控制器 —— 持有本卡的图/文/按钮引用, 按状态刷新外观。
//       由生成器(TalentUIHierarchyBuilder)填好这些引用, 也可手工挂。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent
{
    /// <summary>
    /// 一张天赋卡片。职责只有两件: ① 把节点的静态数据(标题/描述/图标/消耗)填上去;
    /// ② 按 <see cref="SlotState"/> 换底图/边框/角标/标题色/按钮文案。
    ///
    /// <para><b>不带业务逻辑:</b>能不能点、点了做什么, 全部转给 <see cref="TalentTreeView"/> ——
    /// 卡片不知道也不该知道解锁规则。</para>
    /// </summary>
    [UnityEngine.AddComponentMenu("HYC/Talent/Talent Node View")]
    public class TalentNodeView : UnityEngine.MonoBehaviour
    {
        /// <summary>本卡对应的节点 id(生成器按树资产自动填; 改树后重生成会更新)。</summary>
        public int nodeId;

        /// <summary>底层节点引用(运行期取标题/消耗用)。</summary>
        public TalentNode node;

        /// <summary>所属树(点击回调转交给它)。</summary>
        public TalentTreeView owner;

        [UnityEngine.Header("外观引用（生成器自动填）")]
        /// <summary>底图(九宫格)。</summary>
        public UnityEngine.UI.Image background;

        /// <summary>边框(九宫格)。</summary>
        public UnityEngine.UI.Image border;

        /// <summary>本体图标。</summary>
        public UnityEngine.UI.Image icon;

        /// <summary>右上角状态角标(锁 / ↑ / ✓)。</summary>
        public UnityEngine.UI.Image badge;

        /// <summary>标题。</summary>
        public TMPro.TMP_Text title;

        /// <summary>等级行(Lv 2 / 3)。</summary>
        public TMPro.TMP_Text level;

        /// <summary>消耗行。</summary>
        public TMPro.TMP_Text cost;

        /// <summary>描述行(可空)。</summary>
        public TMPro.TMP_Text desc;

        /// <summary>按钮。</summary>
        public UnityEngine.UI.Button button;

        /// <summary>按钮文案。</summary>
        public TMPro.TMP_Text buttonLabel;

        /// <summary>当前显示的状态(点击时用来决定"解锁"还是"升级")。</summary>
        public SlotState State { get; private set; }

        private void Awake()
        {
            if (button != null) button.onClick.AddListener(OnClicked);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(OnClicked);
        }

        /// <summary>填静态数据(标题/图标/消耗)。生成器构建层级后调一次。</summary>
        public void BindStatic(TalentNode n, TalentStyleProfile profile)
        {
            node = n;
            if (n == null) return;
            nodeId = n.id;

            if (title != null) title.text = string.IsNullOrEmpty(n.title) ? "(未命名)" : n.title;

            if (desc != null)
            {
                string d = n.descText;
                if (string.IsNullOrEmpty(d) && !string.IsNullOrEmpty(n.descLocKey))
                    d = HYC.Framework.Loc.LocalizationManager.GetText(n.descLocKey);
                desc.text = d ?? "";
                desc.enabled = !string.IsNullOrEmpty(desc.text);
            }

            if (cost != null) cost.text = BuildCostText(n);

            if (icon != null)
            {
                UnityEngine.Sprite sp = n.icon;
                if (sp == null && profile != null) sp = profile.defaultNodeIcon;
                icon.sprite = sp;
                icon.enabled = sp != null;
            }
        }

        /// <summary>按状态刷新外观。四态视觉全部来自 <paramref name="profile"/>。</summary>
        public void Apply(SlotState state, TalentRuntime rt, TalentStyleProfile profile)
        {
            State = state;

            if (profile == null) return;
            TalentStateVisual v = profile.Get(state);

            if (background != null)
            {
                if (v.background != null) background.sprite = v.background;
                background.color = v.backgroundTint;
                background.type = v.background != null && v.background.border != UnityEngine.Vector4.zero
                    ? UnityEngine.UI.Image.Type.Sliced
                    : UnityEngine.UI.Image.Type.Simple;
            }

            if (border != null)
            {
                border.enabled = v.border != null;
                if (v.border != null)
                {
                    border.sprite = v.border;
                    border.type = v.border.border != UnityEngine.Vector4.zero
                        ? UnityEngine.UI.Image.Type.Sliced
                        : UnityEngine.UI.Image.Type.Simple;
                }
            }

            if (badge != null)
            {
                badge.enabled = v.badgeIcon != null;
                if (v.badgeIcon != null) badge.sprite = v.badgeIcon;
            }

            if (title != null) title.color = v.titleColor;

            if (icon != null)
            {
                icon.color = v.desaturateIcon
                    ? new UnityEngine.Color(0.45f, 0.45f, 0.45f, 1f)
                    : UnityEngine.Color.white;
            }

            if (level != null) level.text = BuildLevelText(rt);

            if (button != null)
            {
                button.interactable = v.interactable;
            }

            if (buttonLabel != null)
            {
                buttonLabel.text = v.buttonLabel.Replace("{cost}", TotalCost(node).ToString());
            }
        }

        private string BuildLevelText(TalentRuntime rt)
        {
            if (node == null) return "";
            int lv = rt != null ? rt.LevelOf(node.id) : 0;
            int max = UnityEngine.Mathf.Max(1, node.maxLevel);
            if (lv >= max) return "Lv " + max + " / " + max + " · 已满级";
            if (lv <= 0) return "Lv 0 / " + max + " · 未解锁";
            return "Lv " + lv + " / " + max;
        }

        private static string BuildCostText(TalentNode n)
        {
            if (n == null || n.costs == null || n.costs.Count == 0) return "无消耗";
            string s = "";
            for (int i = 0; i < n.costs.Count; i++)
            {
                var c = n.costs[i];
                if (c == null) continue;
                if (s.Length > 0) s += "  ";
                s += c.attrKey + " ×" + c.amount;
            }
            return s;
        }

        /// <summary>本节点一次动作的总消耗(按钮文案里的 {cost})。</summary>
        private static int TotalCost(TalentNode n)
        {
            if (n == null || n.costs == null) return 0;
            int sum = 0;
            for (int i = 0; i < n.costs.Count; i++)
            {
                if (n.costs[i] != null) sum += n.costs[i].amount;
            }
            return sum;
        }

        private void OnClicked()
        {
            if (owner != null) owner.RequestAction(nodeId);
        }
    }
}
