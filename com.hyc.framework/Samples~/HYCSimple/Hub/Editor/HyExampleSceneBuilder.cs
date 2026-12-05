// =============================================================================
//  HYCSimple · Hub · 例子场景生成器（编辑器）
//
//  职责：把「目录 JSON + 组件类型名」变成**真实存在的场景资产**，并写进 BuildSettings。
//  这样例子场景不需要手写 .unity（YAML 里手填 GUID 极容易错，且不报编译错），
//  也不会出现「目录里写了、BuildSettings 里没有、点开一片黑」。
//
//  什么时候跑：
//    · 手动：HYC Framework/Samples/Hub/Rebuild Example Scenes
//    · 自动：宿主的 tools/25-audit.ps1 与 tools/50-build-win64.ps1（走 HyTestCli 反射调用）
// =============================================================================

namespace HYC.Simple.Editor
{
    /// <summary>例子场景生成 + 目录/BuildSettings 校验。</summary>
    public static class HyExampleSceneBuilder
    {
        /// <summary>例子目录 JSON 在宿主工程里的路径（由 Samples~ 拷贝而来）。</summary>
        public const string CatalogPath = "Assets/HYCSimple/Hub/Resources/hy-examples.json";

        /// <summary>生成/重建所有例子场景与 Hub 场景，然后写 BuildSettings。</summary>
        [UnityEditor.MenuItem("HYC Framework/Samples/Hub/Rebuild Example Scenes", false, 30)]
        public static void RebuildAll()
        {
            RebuildInternal(true);
        }

        /// <summary>只校验：目录里的场景是否都在、BuildSettings 是否齐全/顺序对。</summary>
        [UnityEditor.MenuItem("HYC Framework/Samples/Hub/Validate Catalog And Build Settings", false, 31)]
        public static void ValidateOnly()
        {
            RebuildInternal(false);
        }

        private static void RebuildInternal(bool rebuildScenes)
        {
            var catalog = LoadCatalog();
            if (catalog == null) return;

            var generated = 0;
            var missing = 0;

            // 1) 例子场景
            var exampleScenes = new System.Collections.Generic.List<string>();
            for (var i = 0; i < catalog.examples.Length; i++)
            {
                var entry = catalog.examples[i];
                if (entry == null || string.IsNullOrEmpty(entry.scene))
                {
                    UnityEngine.Debug.LogWarning("[HYC-Hub] 第 " + i + " 个例子没有 scene 字段，跳过");
                    continue;
                }

                var exists = System.IO.File.Exists(entry.scene);
                if (!exists && !string.IsNullOrEmpty(entry.builder))
                {
                    if (!rebuildScenes)
                    {
                        UnityEngine.Debug.LogWarning("[HYC-Hub] 缺场景（未生成）：" + entry.scene
                            + "（跑 Rebuild Example Scenes 可生成）");
                        missing++;
                        continue;
                    }
                    CreateExampleScene(entry);
                    exists = true;
                    generated++;
                }

                if (!exists)
                {
                    UnityEngine.Debug.LogWarning("[HYC-Hub] 缺场景且没有 builder：" + entry.scene);
                    missing++;
                    continue;
                }
                exampleScenes.Add(entry.scene);
            }

            // 2) Hub 场景
            var hubExists = System.IO.File.Exists(catalog.hubScene);
            if (!hubExists && rebuildScenes)
            {
                CreateHubScene(catalog.hubScene);
                hubExists = true;
                generated++;
            }
            if (!hubExists)
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub] 缺 Hub 场景：" + catalog.hubScene);
                missing++;
            }

            // 2.5) 例子自带的编辑器预处理（如 SceneContent 需要先造 prefab 再导出 blob）
            if (rebuildScenes)
            {
                for (var i = 0; i < catalog.examples.Length; i++)
                {
                    var e = catalog.examples[i];
                    if (e == null || string.IsNullOrEmpty(e.prep)) continue;
                    RunPrep(e.id, e.prep);
                }
            }
            // 3) BuildSettings：Hub 放第 0 位（player 启动进总览），其余按目录顺序
            var list = new System.Collections.Generic.List<UnityEditor.EditorBuildSettingsScene>();
            if (hubExists) list.Add(new UnityEditor.EditorBuildSettingsScene(catalog.hubScene, true));
            for (var i = 0; i < exampleScenes.Count; i++)
            {
                list.Add(new UnityEditor.EditorBuildSettingsScene(exampleScenes[i], true));
            }
            UnityEditor.EditorBuildSettings.scenes = list.ToArray();

            UnityEngine.Debug.Log("[HYC-Hub] 场景清单：生成 " + generated + "，缺失 " + missing
                + "，BuildSettings " + list.Count + " 项（Hub 在 index 0）");
            for (var i = 0; i < list.Count; i++)
            {
                UnityEngine.Debug.Log("[HYC-Hub] build[" + i + "] " + list[i].path);
            }

            if (missing > 0)
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 有 " + missing + " 个场景缺失，打包会失败");
            }
        }

        private static HYC.Simple.Hub.HyExampleCatalog LoadCatalog()
        {
            if (!System.IO.File.Exists(CatalogPath))
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 找不到例子目录：" + CatalogPath
                    + "（样例是否已导入？HYC Framework/Samples/Import HYCSimple）");
                return null;
            }
            var text = System.IO.File.ReadAllText(CatalogPath, System.Text.Encoding.UTF8);
            var catalog = UnityEngine.JsonUtility.FromJson<HYC.Simple.Hub.HyExampleCatalog>(text);
            if (catalog == null || catalog.examples == null)
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 目录 JSON 解析失败：" + CatalogPath);
                return null;
            }
            return catalog;
        }

        private static void CreateExampleScene(HYC.Simple.Hub.HyExampleEntry entry)
        {
            var type = ResolveType(entry.builder);
            if (type == null)
            {
                UnityEngine.Debug.LogError("[HYC-Hub] 找不到组件类型：" + entry.builder + "（场景 " + entry.scene + "）");
                return;
            }
            if (!typeof(UnityEngine.MonoBehaviour).IsAssignableFrom(type))
            {
                UnityEngine.Debug.LogError("[HYC-Hub] " + entry.builder + " 不是 MonoBehaviour，无法挂到场景");
                return;
            }

            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            AddCamera();
            var go = new UnityEngine.GameObject("Example · " + entry.title);
            go.AddComponent(type);

            EnsureFolder(entry.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, entry.scene);
            UnityEngine.Debug.Log("[HYC-Hub] 生成场景：" + entry.scene + "（挂 " + entry.builder + "）");
        }

        private static void CreateHubScene(string hubScenePath)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            AddCamera();
            var go = new UnityEngine.GameObject("HYC Example Hub");
            go.AddComponent<HYC.Simple.Hub.HyHubScene>();

            EnsureFolder(hubScenePath);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, hubScenePath);
            UnityEngine.Debug.Log("[HYC-Hub] 生成 Hub 场景：" + hubScenePath);
        }

        private static void AddCamera()
        {
            var camGo = new UnityEngine.GameObject("Main Camera", typeof(UnityEngine.Camera));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<UnityEngine.Camera>();
            cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
            cam.backgroundColor = new UnityEngine.Color(0.035f, 0.04f, 0.05f);
            camGo.transform.position = new UnityEngine.Vector3(0f, 0f, -10f);
        }

        /// <summary>把 "Assets/A/B/C.unity" 的目录部分建出来（AssetDatabase 不会自动建父目录）。</summary>
        private static void EnsureFolder(string assetPath)
        {
            var folder = System.IO.Path.GetDirectoryName(assetPath);
            if (string.IsNullOrEmpty(folder) || System.IO.Directory.Exists(folder)) return;
            System.IO.Directory.CreateDirectory(folder);
            UnityEditor.AssetDatabase.Refresh();
        }

        /// <summary>按 "完整类型名.静态方法名" 反射调用一次编辑器预处理；失败只告警，不阻断场景生成。</summary>
        private static void RunPrep(string exampleId, string prep)
        {
            var dot = prep.LastIndexOf('.');
            if (dot <= 0)
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub] prep 写法应为 类型.方法：" + prep + "（例子 " + exampleId + "）");
                return;
            }
            var typeName = prep.Substring(0, dot);
            var methodName = prep.Substring(dot + 1);
            var type = ResolveType(typeName);
            if (type == null)
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub] prep 类型找不到：" + typeName + "（例子 " + exampleId + "）");
                return;
            }
            var method = type.GetMethod(methodName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (method == null)
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub] prep 方法找不到：" + prep);
                return;
            }
            try
            {
                method.Invoke(null, null);
                UnityEngine.Debug.Log("[HYC-Hub] 已跑预处理：" + prep + "（例子 " + exampleId + "）");
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogWarning("[HYC-Hub] 预处理失败（已忽略）：" + prep + " → " + ex.GetBaseException().Message);
            }
        }
        /// <summary>按全名找类型（跨程序集；GetType 对样例程序集不一定可靠）。</summary>
        private static System.Type ResolveType(string fullName)
        {
            var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            for (var i = 0; i < assemblies.Length; i++)
            {
                System.Type[] types;
                try { types = assemblies[i].GetTypes(); }
                catch (System.Reflection.ReflectionTypeLoadException) { continue; }

                for (var t = 0; t < types.Length; t++)
                {
                    if (types[t].FullName == fullName) return types[t];
                }
            }
            return null;
        }
    }
}
