// ============================================================
// HYC Framework - NPC 模块(Editor)
// 文件: Editor/Dialogue/NpcProfileFactory.cs
// 说明: NPC 档案资产唯一创建入口（npcId 由工厂派发）。
// ============================================================

namespace HYC.Framework.NPC.Editor
{
    public static class NpcProfileFactory
    {
        public const string Root = "Assets/HYCNpcs";
        private const int LocalSeqBits = 20;
        private const long LocalSeqMask = (1L << LocalSeqBits) - 1;
        private static long? s_seed;

        public static NpcProfileAsset Create(string assetName, string folder = null)
        {
            if (string.IsNullOrEmpty(assetName)) assetName = "NewNpc";
            var target = string.IsNullOrEmpty(folder) ? Root : folder.Replace('\\', '/').Trim('/');
            HYC.Framework.Dialogue.Editor.DialogueAssetFactory.EnsureFolder(target);

            var path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(
                target + "/" + HYC.Framework.Dialogue.Editor.DialogueAssetFactory.SanitizeFileName(assetName) + ".asset");
            var profile = UnityEngine.ScriptableObject.CreateInstance<NpcProfileAsset>();
            profile.name = System.IO.Path.GetFileNameWithoutExtension(path);
            profile.displayName = assetName;
            profile.fallbackName = assetName;
            profile.npcId = NextNpcId();

            UnityEditor.AssetDatabase.CreateAsset(profile, path);
            UnityEditor.AssetDatabase.SaveAssets();
            return profile;
        }

        [UnityEditor.MenuItem("HYC Framework/Dialogue/New NPC Profile", false, 16)]
        public static void CreateFromMenu()
        {
            var profile = Create("NewNpc");
            UnityEditor.Selection.activeObject = profile;
            UnityEditor.EditorGUIUtility.PingObject(profile);
        }

        public static long NextNpcId()
        {
            var used = new System.Collections.Generic.HashSet<long>();
            var guids = UnityEditor.AssetDatabase.FindAssets("t:NpcProfileAsset");
            for (var i = 0; i < guids.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var p = UnityEditor.AssetDatabase.LoadAssetAtPath<NpcProfileAsset>(path);
                if (p != null) used.Add(p.npcId);
            }

            var seed = Seed();
            for (long seq = 1; seq <= LocalSeqMask; seq++)
            {
                var candidate = seed | seq;
                if (candidate != 0 && !used.Contains(candidate)) return candidate;
            }

            long fallback = 1;
            while (used.Contains(fallback)) fallback++;
            return fallback;
        }

        private static long Seed()
        {
            if (s_seed.HasValue) return s_seed.Value;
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
                for (var i = 0; i < name.Length; i++) { hash ^= (byte)name[i]; hash *= 1099511628211UL; }
                mac = hash & 0xFFFFFFFFFFFFUL;
            }

            var seed = ((long)(mac << LocalSeqBits)) & 0x7FFFFFFFFFFFFFFF;
            s_seed = seed;
            return seed;
        }
    }
}
