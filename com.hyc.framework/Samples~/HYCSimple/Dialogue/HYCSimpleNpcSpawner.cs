// =============================================================================
// HYCSimple · Dialogue 示例 · SceneContent spawner
// 把 NpcSpawnMarker 导出的 payload（npcId / interactRadius / facing）解析成场景 NPC。
// 真实项目通常按业务 key 注册 profile（配置表/Addressables），这里用 NpcProfileRegistry。
// =============================================================================

namespace HYC.Simple
{
    [System.Serializable]
    public sealed class HYCSimpleNpcSpawnPayload
    {
        public long npcId;
        public float interactRadius;
        public float facing;
    }

    public sealed class HYCSimpleNpcSpawner : HYC.Framework.SceneContent.ISceneContentSpawner
    {
        public void Spawn(int contentTypeId, Unity.Mathematics.float3 position,
            Unity.Mathematics.quaternion rotation, Unity.Mathematics.float3 scale,
            Unity.Collections.NativeArray<byte> payload)
        {
            if (contentTypeId != HYC.Framework.NPC.NpcSpawnMarker.TypeId) return;

            HYCSimpleNpcSpawnPayload data = null;
            if (payload.Length > 0)
            {
                var json = System.Text.Encoding.UTF8.GetString(payload.ToArray());
                data = UnityEngine.JsonUtility.FromJson<HYCSimpleNpcSpawnPayload>(json);
            }
            if (data == null) return;

            HYC.Framework.NPC.NpcProfileAsset profile;
            if (!HYC.Framework.NPC.NpcProfileRegistry.TryGet(data.npcId, out profile))
            {
                UnityEngine.Debug.LogWarning("[HYCSimple] NPC profile 未注册: " + data.npcId);
                return;
            }

            var go = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Capsule);
            go.name = "NPC_" + profile.name;
            var pos = new UnityEngine.Vector3(position.x, position.y, position.z);
            var rot = new UnityEngine.Quaternion(rotation.value.x, rotation.value.y,
                rotation.value.z, rotation.value.w);
            var scl = new UnityEngine.Vector3(scale.x, scale.y, scale.z);
            go.transform.position = pos;
            go.transform.rotation = rot * UnityEngine.Quaternion.Euler(0f, data.facing, 0f);
            go.transform.localScale = scl;

            var agent = go.AddComponent<HYC.Framework.NPC.NpcAgent>();
            agent.Bind(profile);
        }
    }
}
