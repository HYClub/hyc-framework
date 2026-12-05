// ============================================================
// HYC Framework - NPC 模块(Runtime)
// 文件: Runtime/NPC/NpcSpawnMarker.cs
// 说明: SceneContent 的 NPC 摆点标记。挂到关卡里的 NPC 出生点 GameObject 上,
//       导出器扫到 ISceneContentMarker 后把 npcId/半径/朝向写进 payload。
//
// 注意: ContentTypeId 是「标记类型」的稳定 int（类名 FNV-1a），同一类型的所有摆点共享；
//       npcId 是每个摆点的实例差异，必须走 payload，不能塞进 ContentTypeId。
// ============================================================

namespace HYC.Framework.NPC
{
    [UnityEngine.AddComponentMenu("HYC/NPC/NPC Spawn Marker")]
    public sealed class NpcSpawnMarker : HYC.Framework.SceneContent.SceneContentMarkerBase,
        HYC.Framework.SceneContent.ISceneContentMarker,
        HYC.Framework.SceneContent.ISceneContentMarkerPayload
    {
        public long npcId;
        [UnityEngine.Min(0.1f)] public float interactRadius = 2.4f;
        [UnityEngine.Range(-180f, 180f)] public float facingDegrees;

        private static readonly int s_contentTypeId =
            HYC.Framework.SceneContent.SceneContentTypeId.Compute(nameof(NpcSpawnMarker));

        /// <summary>标记类型的稳定 id（类名 FNV-1a）；spawner 按它分派。</summary>
        public static int TypeId => s_contentTypeId;

        public int ContentTypeId => s_contentTypeId;

        public string ToPayloadJson(UnityEngine.GameObject levelRoot,
            HYC.Framework.SceneContent.SceneContentSide side)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            return "{\"npcId\":" + npcId.ToString(culture) +
                   ",\"interactRadius\":" + interactRadius.ToString("0.###", culture) +
                   ",\"facing\":" + facingDegrees.ToString("0.###", culture) + "}";
        }
    }
}
