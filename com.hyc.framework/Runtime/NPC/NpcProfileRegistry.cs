// ============================================================
// HYC Framework - NPC 模块(Runtime)
// 文件: Runtime/NPC/NpcProfileRegistry.cs
// 说明: npcId → NpcProfileAsset 的进程级注册表。
//       SceneContent 的 payload 只能带 npcId（long），运行期靠它换回档案。
// ============================================================

namespace HYC.Framework.NPC
{
    public static class NpcProfileRegistry
    {
        private static readonly System.Collections.Generic.Dictionary<long, NpcProfileAsset> Profiles =
            new System.Collections.Generic.Dictionary<long, NpcProfileAsset>();

        public static int Count => Profiles.Count;

        public static void Register(NpcProfileAsset profile)
        {
            if (profile == null || profile.npcId == 0) return;
            Profiles[profile.npcId] = profile;
        }

        public static void Unregister(long npcId) => Profiles.Remove(npcId);

        public static void Clear() => Profiles.Clear();

        public static bool TryGet(long npcId, out NpcProfileAsset profile)
            => Profiles.TryGetValue(npcId, out profile) && profile != null;
    }
}
