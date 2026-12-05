// ============================================================
// HYC Framework - Dialogue 模块(Editor)
// 文件: Editor/Dialogue/DialogueAssetFactory.cs
// 说明: 对话资产唯一创建入口。dialogueId / nodeId 由工厂派发,
//       禁止 ScriptableObject.CreateInstance<DialogueTreeAsset>() + 手填 id。
//
// 身份空间:
//   dialogueId 是独立 long 空间（不接 ConfigIdService）, 与 BT 的 TreeId 同族:
//   高 48 位 = 本机 MAC, 低 15 位 = 本机序号, 跨机天然隔离。
// ============================================================

namespace HYC.Framework.Dialogue.Editor
{
    [UnityEditor.InitializeOnLoad]
    public static class DialogueAssetFactory
    {
        public const string DialogueRoot = "Assets/HYCDialogues";
        public const string CatalogRoot = "Assets/HYCDialogues";

        private const int LocalSeqBits = 15;
        private const long LocalSeqMask = (1L << LocalSeqBits) - 1;
        private static long? s_machineSeed;

        static DialogueAssetFactory()
        {
            // 仅用于类型加载后的菜单/资产索引刷新, 无副作用。
        }

        /// <summary>创建一张对话图并派发唯一 dialogueId；默认带一个 default 入口。</summary>
        public static DialogueTreeAsset Create(string assetName, string folder = null, bool withEntry = true)
        {
            if (string.IsNullOrEmpty(assetName)) assetName = "NewDialogue";
            var target = string.IsNullOrEmpty(folder) ? DialogueRoot : Normalize(folder);
            EnsureFolder(target);

            var fileName = SanitizeFileName(assetName);
            var path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(target + "/" + fileName + ".asset");
            var tree = UnityEngine.ScriptableObject.CreateInstance<DialogueTreeAsset>();
            tree.name = System.IO.Path.GetFileNameWithoutExtension(path);
            tree.displayName = assetName;
            tree.dialogueId = NextDialogueId();

            if (withEntry)
            {
                var entry = new DialogueNodeData
                {
                    nodeId = 1,
                    kind = DialogueNodeKind.Entry,
                    title = "入口",
                    position = new UnityEngine.Vector2(40f, 160f),
                };
                tree.nodes.Add(entry);
                tree.entries.Add(new DialogueEntryData { tag = "default", nodeId = entry.nodeId });
            }

            UnityEditor.AssetDatabase.CreateAsset(tree, path);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
            return tree;
        }

        /// <summary>创建对话目录资产（引导期 Register 用）。</summary>
        public static DialogueCatalogAsset CreateCatalog(string assetName = "DialogueCatalog", string folder = null)
        {
            var target = string.IsNullOrEmpty(folder) ? CatalogRoot : Normalize(folder);
            EnsureFolder(target);
            var path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(
                target + "/" + SanitizeFileName(assetName) + ".asset");
            var catalog = UnityEngine.ScriptableObject.CreateInstance<DialogueCatalogAsset>();
            catalog.name = System.IO.Path.GetFileNameWithoutExtension(path);
            UnityEditor.AssetDatabase.CreateAsset(catalog, path);
            UnityEditor.AssetDatabase.SaveAssets();
            return catalog;
        }

        [UnityEditor.MenuItem("HYC Framework/Dialogue/New Dialogue", false, 14)]
        public static void CreateFromMenu()
        {
            var tree = Create("NewDialogue");
            UnityEditor.Selection.activeObject = tree;
            UnityEditor.EditorGUIUtility.PingObject(tree);
            DialogueGraphWindow.OpenAsset(tree);
        }

        [UnityEditor.MenuItem("HYC Framework/Dialogue/New Catalog", false, 17)]
        public static void CreateCatalogFromMenu()
        {
            var catalog = CreateCatalog("DialogueCatalog");
            UnityEditor.Selection.activeObject = catalog;
            UnityEditor.EditorGUIUtility.PingObject(catalog);
        }

        /// <summary>本树内最小未占用正整数；外部不得手填 nodeId。</summary>
        public static long NextNodeId(DialogueTreeAsset tree)
        {
            var used = new System.Collections.Generic.HashSet<long>();
            if (tree != null && tree.nodes != null)
            {
                for (var i = 0; i < tree.nodes.Count; i++)
                {
                    var n = tree.nodes[i];
                    if (n != null && n.nodeId != 0) used.Add(n.nodeId);
                }
            }

            long id = 1;
            while (used.Contains(id)) id++;
            return id;
        }

        /// <summary>派发全局唯一 dialogueId（MAC 高 48 位 + 本机序号）。</summary>
        public static long NextDialogueId()
        {
            var used = new System.Collections.Generic.HashSet<long>();
            var guids = UnityEditor.AssetDatabase.FindAssets("t:DialogueTreeAsset");
            for (var i = 0; i < guids.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueTreeAsset>(path);
                if (tree != null) used.Add(tree.dialogueId);
            }

            var seed = MachineSeed();
            for (long seq = 1; seq <= LocalSeqMask; seq++)
            {
                var candidate = seed | seq;
                if (candidate != 0 && !used.Contains(candidate)) return candidate;
            }

            long fallback = 1;
            while (used.Contains(fallback)) fallback++;
            return fallback;
        }

        private static long MachineSeed()
        {
            if (s_machineSeed.HasValue) return s_machineSeed.Value;
            ulong mac = 0;
            try
            {
                var interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
                for (var i = 0; i < interfaces.Length; i++)
                {
                    var ni = interfaces[i];
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                    var bytes = ni.GetPhysicalAddress().GetAddressBytes();
                    if (bytes.Length != 6) continue;
                    ulong value = 0;
                    for (var b = 0; b < bytes.Length; b++) value = (value << 8) | bytes[b];
                    if (value != 0) { mac = value; break; }
                }
            }
            catch { }

            if (mac == 0)
            {
                var name = System.Environment.MachineName;
                ulong hash = 1469598103934665603UL;
                for (var i = 0; i < name.Length; i++)
                {
                    hash ^= (byte)name[i];
                    hash *= 1099511628211UL;
                }
                mac = hash & 0xFFFFFFFFFFFFUL;
            }

            var seed = ((long)(mac << LocalSeqBits)) & 0x7FFFFFFFFFFFFFFF;
            s_machineSeed = seed;
            return seed;
        }

        public static string Normalize(string folder)
            => folder.Replace('\\', '/').Trim('/');

        public static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder)) return;
            folder = Normalize(folder);
            if (UnityEditor.AssetDatabase.IsValidFolder(folder)) return;

            var parts = folder.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!UnityEditor.AssetDatabase.IsValidFolder(next))
                    UnityEditor.AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        public static string SanitizeFileName(string value)
        {
            if (string.IsNullOrEmpty(value)) return "NewDialogue";
            var invalid = System.IO.Path.GetInvalidFileNameChars();
            var chars = value.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                for (var j = 0; j < invalid.Length; j++)
                {
                    if (chars[i] != invalid[j]) continue;
                    chars[i] = '_';
                    break;
                }
            }
            var result = new string(chars).Trim();
            return string.IsNullOrEmpty(result) ? "NewDialogue" : result;
        }
    }
}

