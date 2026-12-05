// =============================================================================
//  HYCSimple · Examples · SceneContent 编辑器预处理
//
//  为什么 SceneContent 需要一个「编辑器预处理」：
//    导出（SceneContentExporter）与建类型（SceneContentFactory）都在 Editor 程序集；
//    运行期只能加载已导出的 blob。所以例子场景生成时顺手造一个关卡 prefab 并导出一次，
//    这样打开例子就有数据可加载，不需要用户先去点十步菜单。
//
//  产物：
//    Assets/HYCSimple/Examples/SceneContent/HyLevelDemo.prefab       （关卡资产，挂标记组件）
//    Assets/StreamingAssets/SceneContent/<guid>.blob + index.json    （客户端产物）
//    Exports/Server/SceneContent/<guid>.json                         （服务端产物，不进包体）
// =============================================================================

namespace HYC.Simple.Examples.SceneContent.Editor
{
    /// <summary>生成示例关卡 prefab 并导出 SceneContent 数据。</summary>
    public static class HySceneContentPrep
    {
        public const string LevelPrefabPath = "Assets/HYCSimple/Examples/SceneContent/HyLevelDemo.prefab";

        /// <summary>运行期用的业务 key（与例子窗口里的 LevelKey 必须一致）。</summary>
        public const string Alias = "hy/level-demo";

        [UnityEditor.MenuItem("HYC Framework/Samples/SceneContent/Create Level Prefab And Export", false, 32)]
        public static void Prepare()
        {
            EnsureFolder();

            if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(LevelPrefabPath) != null)
            {
                UnityEditor.AssetDatabase.DeleteAsset(LevelPrefabPath);
            }

            var root = new UnityEngine.GameObject("HyLevelDemo");

            AddChest(root, "Chest_A", new UnityEngine.Vector3(-2f, 0.4f, 0f), "宝箱 A", 100, "loot/common");
            AddChest(root, "Chest_B", new UnityEngine.Vector3(0f, 0.4f, 1.5f), "宝箱 B", 250, "loot/rare");
            AddChest(root, "Chest_C", new UnityEngine.Vector3(2f, 0.4f, 0f), "宝箱 C", 999, "loot/boss");

            var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, LevelPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEditor.AssetDatabase.SaveAssets();

            if (prefab == null)
            {
                UnityEngine.Debug.LogError("[HYC-Hub][SceneContent] 关卡 prefab 保存失败：" + LevelPrefabPath);
                return;
            }

            var ok = HYC.Framework.SceneContent.Editor.SceneContentExporter.Export(prefab, Alias);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
            if (ok) PruneStaleBlobs();
            UnityEngine.Debug.Log("[HYC-Hub][SceneContent] 导出" + (ok ? "成功" : "失败")
                + "：prefab=" + LevelPrefabPath + " alias=" + Alias
                + "（客户端 blob → Assets/StreamingAssets/SceneContent/）");
        }

        /// <summary>
        /// 清掉本目录里**没被 index.json 引用**的旧 blob。
        ///
        /// 为什么需要：每次重导（重建 prefab → 新 GUID → 再 Export）都会多出一个 <guid>.blob，
        /// index.json 只指向最新那份；旧文件留在 StreamingAssets 里会**跟着打进包体**。
        /// 索引里还有别的关卡时不会误删（只删未被引用的）。
        /// </summary>
        private static void PruneStaleBlobs()
        {
            const string blobDir = "Assets/StreamingAssets/SceneContent";
            var manifestPath = System.IO.Path.Combine(blobDir, "index.json");
            if (!System.IO.File.Exists(manifestPath)) return;

            var json = System.IO.File.ReadAllText(manifestPath);
            var referenced = new System.Collections.Generic.HashSet<string>();
            var matches = System.Text.RegularExpressions.Regex.Matches(json, "\"guid\"\\s*:\\s*\"([0-9a-fA-F]{32})\"");
            foreach (System.Text.RegularExpressions.Match m in matches)
            {
                referenced.Add(m.Groups[1].Value);
            }

            var pruned = 0;
            foreach (var file in System.IO.Directory.GetFiles(blobDir, "*.blob"))
            {
                var name = System.IO.Path.GetFileNameWithoutExtension(file);
                if (referenced.Contains(name)) continue;
                System.IO.File.Delete(file);
                if (System.IO.File.Exists(file + ".meta")) System.IO.File.Delete(file + ".meta");
                pruned++;
            }
            if (pruned > 0)
            {
                UnityEditor.AssetDatabase.Refresh();
                UnityEngine.Debug.Log("[HYC-Hub][SceneContent] 清理过期 blob " + pruned + " 个（未被 index.json 引用）");
            }
        }
        private static void AddChest(UnityEngine.GameObject root, string name, UnityEngine.Vector3 localPos,
            string label, int price, string lootKey)
        {
            var go = new UnityEngine.GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = localPos;
            var marker = go.AddComponent<HySceneChestMarker>();
            marker.label = label;
            marker.price = price;
            marker.lootKey = lootKey;
        }

        private static void EnsureFolder()
        {
            const string folder = "Assets/HYCSimple/Examples/SceneContent";
            if (System.IO.Directory.Exists(folder)) return;
            System.IO.Directory.CreateDirectory(folder);
            UnityEditor.AssetDatabase.Refresh();
        }
    }
}
