// =============================================================================
//  HYCSimple · Hub · 常驻导航条（HYC UI 窗口，跨场景存活）
//
//  它挂在常驻宿主（HyExampleNavHost）下，所以切场景不会被销毁：
//    ◀ [A]   交互 · NPC 对话与交互        3/4      [D] ▶      [Esc] 总览
//
//  键位（与 Hub 一致）：A / ← 上一个，D / → 下一个，Esc 回总览。
//  用 InputSystem 直接读键，是因为导航条不依赖宿主的输入资产配置（样例要能空场景直接跑）。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>导航条的绑定（路径固定，不需要生成器）。</summary>
    public sealed class HyNavBarBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Category;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Progress;
        public UnityEngine.UI.Button Prev;
        public UnityEngine.UI.Button Next;
        public UnityEngine.UI.Button Hub;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Category = FindText(root, "Bar/Category");
            Title = FindText(root, "Bar/Title");
            Progress = FindText(root, "Bar/Progress");
            Prev = FindButton(root, "Bar/Prev");
            Next = FindButton(root, "Bar/Next");
            Hub = FindButton(root, "Bar/Hub");
        }

        private static UnityEngine.GameObject Find(UnityEngine.GameObject root, string path)
        {
            var t = root.transform.Find(path);
            return t != null ? t.gameObject : null;
        }

        private static UnityEngine.UI.Text FindText(UnityEngine.GameObject root, string path)
            => Find(root, path) == null ? null : Find(root, path).GetComponent<UnityEngine.UI.Text>();

        private static UnityEngine.UI.Button FindButton(UnityEngine.GameObject root, string path)
            => Find(root, path) == null ? null : Find(root, path).GetComponent<UnityEngine.UI.Button>();
    }

    /// <summary>常驻导航条窗口。</summary>
    public sealed partial class HyNavBarWindow : HYC.Framework.UI.BaseWindowSystem<HyNavBarBinder>
    {
        public override string PrefabKey => null;
        public override bool Focusable => false;   // 不抢焦点：例子场景自己的 UI 才是焦点

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();

            if (Binder.Prev != null) Binder.Prev.onClick.AddListener(() => HyExampleRouter.Prev());
            if (Binder.Next != null) Binder.Next.onClick.AddListener(() => HyExampleRouter.Next());
            if (Binder.Hub != null) Binder.Hub.onClick.AddListener(() => HyExampleRouter.OpenHub());
            Refresh();
        }

        public override void OnViewClose()
        {
            base.OnViewClose();
        }

        /// <summary>显示/隐藏（Hub 场景里隐藏，因为总览自己有导航）。</summary>
        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        /// <summary>按路由状态刷新文案。</summary>
        public void Refresh()
        {
            if (View == null) return;
            var entry = HyExampleRouter.Current;
            if (Binder.Category != null) Binder.Category.text = entry != null ? entry.category : "";
            if (Binder.Title != null) Binder.Title.text = entry != null ? entry.title : "";
            if (Binder.Progress != null)
            {
                Binder.Progress.text = HyExampleRouter.Count > 0
                    ? (HyExampleRouter.CurrentIndex + 1) + " / " + HyExampleRouter.Count
                    : "";
            }
        }

        /// <summary>键盘导航：A/← 上一个、D/→ 下一个、Esc 回总览。</summary>
        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) HyExampleRouter.Prev();
            else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) HyExampleRouter.Next();
            else if (keyboard.escapeKey.wasPressedThisFrame) HyExampleRouter.OpenHub();
        }

        /// <summary>代码搭导航条（零 prefab）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;

            // 顶部居中的胶囊条
            const float barW = 1240f;
            const float barH = 58f;
            HyUiKit.Panel(root, "Bar/Bg", (HyUiKit.RefWidth - barW) * 0.5f, 14f, barW, barH,
                new UnityEngine.Color(0.07f, 0.08f, 0.10f, 0.92f));

            HyUiKit.Button(root, "Bar/Prev", (HyUiKit.RefWidth - barW) * 0.5f + 10f, 20f, 96f, 46f,
                "◀ A", () => HyExampleRouter.Prev());

            var barLeft = (HyUiKit.RefWidth - barW) * 0.5f + 118f;
            HyUiKit.Text(root, "Bar/Category", barLeft, 16f, 200f, 26f, "", 15,
                new UnityEngine.Color(0.55f, 0.72f, 0.95f), UnityEngine.TextAnchor.MiddleLeft);
            HyUiKit.Text(root, "Bar/Title", barLeft, 38f, 520f, 28f, "", 20,
                new UnityEngine.Color(0.90f, 0.93f, 0.97f), UnityEngine.TextAnchor.MiddleLeft);
            HyUiKit.Text(root, "Bar/Progress", barLeft + 540f, 20f, 160f, 30f, "", 17,
                new UnityEngine.Color(0.62f, 0.66f, 0.74f), UnityEngine.TextAnchor.MiddleCenter);

            var right = (HyUiKit.RefWidth + barW) * 0.5f;
            HyUiKit.Button(root, "Bar/Next", right - 106f, 20f, 96f, 46f,
                "D ▶", () => HyExampleRouter.Next());
            HyUiKit.Button(root, "Bar/Hub", right - 236f, 20f, 120f, 46f,
                "Esc 总览", () => HyExampleRouter.OpenHub(),
                new UnityEngine.Color(0.13f, 0.20f, 0.16f, 0.98f));
        }
    }
}
