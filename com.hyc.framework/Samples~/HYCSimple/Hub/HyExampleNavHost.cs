// =============================================================================
//  HYCSimple · Hub · HYC UI 宿主（常驻）
//
//  这个类只做一件事：当 `AbsUISystem.Open(Type, parent, view, args)` 的**父系统**，
//  并保证它的 Canvas 在切场景时不消失（DontDestroyOnLoad）。
//  另外它替例子们保管窗口生命周期（OpenKept）——见下面「为什么不能 Close」。
//
//  ⚠️ 为什么不能 Close/Destroy 窗口系统（踩过）：
//     AbsUISystem.Close(child) 会 World.DestroySystemManaged(child)。如果这一刻
//     UIManager.GetSystemGroup 返回的组和 child 所在的 World 不是同一个（Default World
//     在引导期被换掉时会发生），组的更新列表里就会留下一个 m_StatePtr 已释放的托管系统，
//     下一帧 ComponentSystemGroup.SortSystems 直接 NullReferenceException。
//     症状极隐蔽：日志里是 Entities 内部栈，跟你写的 UI 代码毫无关系。
//    ⇒ 做法：窗口只建一次（按类型），之后**换视图 + 重新 OnViewOpen**，从不销毁系统。
//
//  ⚠️ 与 Dialogue 示例同构：不加载 prefab（PrefabKey = null），界面由代码搭好后
//     以 Embedded 方式 Open，所以不需要 Addressables 构建。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>Hub 的常驻 HYC UI 宿主：持有导航条 + 各例子窗口，跨场景存活。</summary>
    [Unity.Entities.DisableAutoCreation]
    public sealed partial class HyExampleNavHost : HYC.Framework.UI.AbsUISystem
    {
        private static HyExampleNavHost s_instance;
        private static bool s_ensuring;

        private HyHubWindow _hub;
        private HyNavBarWindow _navBar;

        // 按窗口类型保管实例：只建一次，之后复用（绝不 DestroySystemManaged）
        private readonly System.Collections.Generic.Dictionary<System.Type, HYC.Framework.UI.AbsUISystem> _kept =
            new System.Collections.Generic.Dictionary<System.Type, HYC.Framework.UI.AbsUISystem>();

        /// <summary>没有 prefab（界面代码搭）。</summary>
        public override string PrefabKey => null;

        /// <summary>当前总览窗口（未打开则为 null）。</summary>
        public HyHubWindow HubWindow => _hub;

        /// <summary>导航条窗口（未打开则为 null）。</summary>
        public HyNavBarWindow NavBar => _navBar;

        /// <summary>确保宿主存在（幂等、可重入）。会顺带建 World / UIGroup / Canvas，并初始化路由。</summary>
        public static HyExampleNavHost Ensure()
        {
            if (s_instance != null && s_instance.View != null) return s_instance;
            if (s_ensuring) return s_instance;   // 挡住 Ensure → Initialize → Sync → Ensure 的递归
            s_ensuring = true;
            try
            {
                var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (world == null || !world.IsCreated)
                {
                    world = new Unity.Entities.World("HYCSimpleHubWorld");
                    Unity.Entities.World.DefaultGameObjectInjectionWorld = world;
                }
                world.GetOrCreateSystemManaged<HYC.Framework.UI.UIGroup>();

                var root = new UnityEngine.GameObject("HYCExampleNavHost");
                UnityEngine.Object.DontDestroyOnLoad(root);
                var canvasGo = HyUiKit.CreateCanvas("HYCExampleNavCanvas", root.transform, 200);
                HyUiKit.EnsureEventSystem();

                var host = world.CreateSystemManaged<HyExampleNavHost>();
                host.View = root;
                host.Loaded = true;
                host.Canvas = canvasGo.GetComponent<UnityEngine.Canvas>();

                s_instance = host;
                HyExampleRouter.Changed += host.OnRouteChanged;
                HyExampleRouter.Initialize();
                host.RefreshNavBar();

                if (HYC.Simple.Hub.HySelfTestRunner.Requested() && root.GetComponent<HYC.Simple.Hub.HySelfTestRunner>() == null)
                {
                    root.AddComponent<HYC.Simple.Hub.HySelfTestRunner>();
                }
                return host;
            }
            finally
            {
                s_ensuring = false;
            }
        }

        /// <summary>
        /// 打开（或**复用**）一个窗口：同类窗口只建一个 system，每次进来换新视图并重新 OnViewOpen。
        /// 例子用它打开自己的窗口，就不必自己管「关不关、什么时候关」。
        /// </summary>
        public T OpenKept<T>(params object[] args) where T : HYC.Framework.UI.AbsUISystem
        {
            var view = NewView(typeof(T).Name + "View");
            HYC.Framework.UI.AbsUISystem existing;
            if (_kept.TryGetValue(typeof(T), out existing) && existing != null)
            {
                var oldView = existing.View;
                existing.OnViewClose();          // 重置 Binder、释放热键（Embedded 不会动焦点）
                existing.View = view;
                existing.Loaded = true;
                existing.OnViewOpen(args ?? new object[0]);
                if (oldView != null) UnityEngine.Object.Destroy(oldView);
                return (T)existing;
            }

            var created = Open(typeof(T), Canvas != null ? Canvas.transform : View.transform, view.transform, args);
            _kept[typeof(T)] = created;
            return (T)created;
        }

        /// <summary>打开（或刷新）总览窗口。</summary>
        public HyHubWindow OpenHub()
        {
            _hub = OpenKept<HyHubWindow>();
            return _hub;
        }

        /// <summary>隐藏总览（不销毁）—— 例子界面盖上来时用。</summary>
        public void HideHub()
        {
            if (_hub != null && _hub.View != null) _hub.View.SetActive(false);
        }

        /// <summary>确保导航条存在（只在例子场景里显示）。</summary>
        public HyNavBarWindow EnsureNavBar()
        {
            if (_navBar != null && _navBar.View != null) return _navBar;
            _navBar = OpenKept<HyNavBarWindow>();
            return _navBar;
        }

        /// <summary>按当前路由状态刷新导航条（Hub 场景隐藏、例子场景显示并更新文案）。</summary>
        public void RefreshNavBar()
        {
            if (HyExampleRouter.IsHub)
            {
                if (_navBar != null && _navBar.View != null) _navBar.SetVisible(false);
                return;
            }
            var bar = EnsureNavBar();
            if (bar != null)
            {
                bar.SetVisible(true);
                bar.Refresh();
            }
        }

        private UnityEngine.GameObject NewView(string name)
        {
            var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.anchorMin = UnityEngine.Vector2.zero;
            rt.anchorMax = UnityEngine.Vector2.one;
            rt.offsetMin = UnityEngine.Vector2.zero;
            rt.offsetMax = UnityEngine.Vector2.zero;
            rt.SetParent(Canvas != null ? Canvas.transform : View.transform, false);
            return go;
        }

        private void OnRouteChanged()
        {
            RefreshNavBar();

            // ⚠️ 总览必须随场景显隐：它的视图挂在 DontDestroyOnLoad 宿主上，不会随场景卸载。
            // 不隐藏的话，进任何例子都会看到「Hub 的列表/背景 + 例子自己的 UI」叠在一起
            // （尤其 Cinemachine 样例用 IMGUI，会画在 Canvas 之上，看起来像例子没打开）。
            if (_hub != null && _hub.View != null)
            {
                var inHub = HyExampleRouter.IsHub;
                if (_hub.View.activeSelf != inHub) _hub.View.SetActive(inHub);
                if (inHub) _hub.Refresh();
            }
        }

        /// <summary>世界销毁（退出 Play）时退订静态事件，避免静态路由持有已销毁的 system。</summary>
        protected override void OnDestroy()
        {
            base.OnDestroy();
            HyExampleRouter.Changed -= OnRouteChanged;
            _kept.Clear();
            if (s_instance == this) s_instance = null;
        }
    }
}
