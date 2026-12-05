// ============================================================
// HYC Framework - NPC 模块(Runtime)
// 文件: Runtime/NPC/NpcInteractionService.cs
// 说明: 就近 + 朝向的可交互 NPC 查询。无输入、无 UI, 只做「当前最该交互谁」。
//
// 用法:
//   var npc = NpcInteractionService.FindNearest(player.position, player.forward);
//   if (npc != null) prompt.Show(npc.Prompt);
//   if (pressed) DialogueManager.Start(npc.Profile.dialogueId);
// 守卫: 调用方必须先判 UIManager.HasWindow() / 对话中, 否则对话里按 E 还会再触发交互。
// ============================================================

namespace HYC.Framework.NPC
{
    public static class NpcInteractionService
    {
        private static readonly System.Collections.Generic.List<NpcAgent> Agents =
            new System.Collections.Generic.List<NpcAgent>();

        public static int Count => Agents.Count;

        public static void Register(NpcAgent agent)
        {
            if (agent == null || Agents.Contains(agent)) return;
            Agents.Add(agent);
        }

        public static void Unregister(NpcAgent agent)
        {
            if (agent == null) return;
            Agents.Remove(agent);
        }

        public static void Clear() => Agents.Clear();

        public static System.Collections.Generic.IReadOnlyList<NpcAgent> All => Agents;

        /// <summary>
        /// 找最近且在朝向夹角内的 NPC。maxAngleDegrees 用 HalfAngle：默认 70° 表示正面 140° 扇形。
        /// 没有可交互对象返回 null。
        /// </summary>
        public static NpcAgent FindNearest(UnityEngine.Vector3 playerPosition, UnityEngine.Vector3 playerForward,
            float maxAngleDegrees = 70f)
        {
            NpcAgent best = null;
            var bestScore = float.MaxValue;

            for (var i = 0; i < Agents.Count; i++)
            {
                var agent = Agents[i];
                if (agent == null || !agent.isActiveAndEnabled) continue;

                var delta = agent.transform.position - playerPosition;
                var sqr = delta.x * delta.x + delta.y * delta.y + delta.z * delta.z;
                var radius = agent.InteractRadius;
                if (sqr > radius * radius || sqr < 0.0001f) continue;

                if (maxAngleDegrees < 180f && playerForward.sqrMagnitude > 0.0001f)
                {
                    var dot = UnityEngine.Vector3.Dot(playerForward.normalized, delta.normalized);
                    var angle = UnityEngine.Mathf.Acos(UnityEngine.Mathf.Clamp(dot, -1f, 1f)) * UnityEngine.Mathf.Rad2Deg;
                    if (angle > maxAngleDegrees) continue;
                }

                if (sqr < bestScore)
                {
                    bestScore = sqr;
                    best = agent;
                }
            }
            return best;
        }
    }
}
