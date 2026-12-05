// =============================================================================
//  HYCSimple · Hub · 例子路由（场景切换 + 当前进度）
//
//  为什么单独一个静态路由：
//    Hub 窗口、常驻导航条、每个例子场景都要知道「我现在是第几个、下一个是谁」。
//    这些状态不能挂在某个场景对象上——切场景就没了。路由是进程级静态，切场景自愈。
//
//  ⚠️ 加载只用**场景名**（SceneName），不用路径：
//    编辑期 Scene.path 是 "Assets/..."，但出包后 Scene.path 为空串；
//    按名字加载在编辑器和玩家端都成立（前提：场景在 BuildSettings 里，且名字唯一）。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>例子路由：加载目录、跟踪当前例子、前后切换、回总览。</summary>
    public static class HyExampleRouter
    {
        private static HyExampleCatalog s_catalog;
        private static bool s_hooked;
        private static bool s_initialized;
        private static bool s_loading;

        /// <summary>目录（首次访问时加载并缓存）。</summary>
        public static HyExampleCatalog Catalog
        {
            get
            {
                if (s_catalog == null) s_catalog = HyExampleCatalogLoader.Load();
                return s_catalog;
            }
        }

        /// <summary>当前例子下标；在 Hub 场景或未知场景为 -1。</summary>
        public static int CurrentIndex { get; private set; } = -1;

        /// <summary>当前是否在 Hub 场景。</summary>
        public static bool IsHub { get; private set; }

        /// <summary>例子数量。</summary>
        public static int Count => Catalog.examples != null ? Catalog.examples.Length : 0;

        /// <summary>路由状态变化（切场景完成 / 手动刷新）时触发，UI 据此刷新。</summary>
        public static event System.Action Changed;

        /// <summary>初始化：读目录 + 订阅 sceneLoaded + 同步当前场景（幂等；可重入安全）。</summary>
        public static void Initialize()
        {
            if (!s_hooked)
            {
                s_hooked = true;
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            }
            if (s_initialized) return;
            s_initialized = true;
            SyncFromActiveScene();
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            s_loading = false;
            Sync(scene.name);
        }

        /// <summary>按名字判断当前在哪个例子（Hub 场景 / 第 N 个例子 / 未知）。</summary>
        public static void SyncFromActiveScene()
        {
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Sync(active.IsValid() ? active.name : "");
        }

        private static void Sync(string sceneName)
        {
            var catalog = Catalog;
            IsHub = !string.IsNullOrEmpty(sceneName) && sceneName == catalog.HubSceneName;
            CurrentIndex = IsHub ? -1 : HyExampleCatalogLoader.IndexOfSceneName(catalog, sceneName);
            if (Changed != null) Changed();

            // 进到目录里的例子场景时，确保常驻导航条在（例子场景自己不认识 Hub）。
            // 这里有重入风险：Ensure → Initialize → Sync → Ensure，靠 HyExampleNavHost 的引导标志挡住。
            if (CurrentIndex >= 0)
            {
                var host = HyExampleNavHost.Ensure();
                if (host != null) host.RefreshNavBar();
            }
        }

        /// <summary>当前例子条目（不在例子场景时返回 null）。</summary>
        public static HyExampleEntry Current
        {
            get
            {
                var catalog = Catalog;
                if (catalog.examples == null) return null;
                return CurrentIndex >= 0 && CurrentIndex < catalog.examples.Length ? catalog.examples[CurrentIndex] : null;
            }
        }

        /// <summary>打开第 index 个例子（越界自动回绕）。</summary>
        public static bool OpenIndex(int index)
        {
            var catalog = Catalog;
            var count = catalog.examples != null ? catalog.examples.Length : 0;
            if (count == 0) { UnityEngine.Debug.LogWarning("[HYC-Hub] 例子目录为空，无法打开"); return false; }
            if (s_loading) { UnityEngine.Debug.Log("[HYC-Hub] 正在切换场景，忽略本次请求"); return false; }

            index = ((index % count) + count) % count;   // 支持负数与回绕
            var entry = catalog.examples[index];
            if (entry == null || string.IsNullOrEmpty(entry.scene))
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub] 第 " + index + " 个例子缺少 scene 字段");
                return false;
            }
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(entry.SceneName))
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 场景没进 BuildSettings：" + entry.scene
                    + "（跑 HYC Framework/Samples/Hub/检查目录与 BuildSettings）");
                return false;
            }

            s_loading = true;
            var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(entry.SceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
            if (op == null)
            {
                s_loading = false;
                UnityEngine.Debug.LogError("[HYC-Hub] LoadSceneAsync 失败：" + entry.SceneName);
                return false;
            }
            return true;
        }

        /// <summary>下一个（回绕；在 Hub 里调 = 进第一个）。</summary>
        public static void Next()
        {
            if (IsHub || CurrentIndex < 0) { OpenIndex(0); return; }
            OpenIndex(CurrentIndex + 1);
        }

        /// <summary>上一个（回绕）。</summary>
        public static void Prev()
        {
            if (IsHub || CurrentIndex < 0) { OpenIndex(Count - 1); return; }
            OpenIndex(CurrentIndex - 1);
        }

        /// <summary>回总览。</summary>
        public static void OpenHub()
        {
            var catalog = Catalog;
            var hub = catalog.HubSceneName;
            if (string.IsNullOrEmpty(hub))
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 目录里没配 hubScene");
                return;
            }
            if (IsHub) return;
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(hub))
            {
                UnityEngine.Debug.LogError("[HYC-Hub] Hub 场景没进 BuildSettings：" + catalog.hubScene);
                return;
            }
            if (s_loading) return;
            s_loading = true;
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(hub, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }
    }
}
