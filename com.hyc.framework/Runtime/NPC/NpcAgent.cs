// ============================================================
// HYC Framework - NPC 模块(Runtime)
// 文件: Runtime/NPC/NpcAgent.cs
// 说明: 场景内 NPC 的登记组件。挂到 NPC 根物体上, 负责把 profile 交给交互注册表。
//
// 它不处理输入、不打开 UI、不推进对话 —— 只回答「我是谁、我在哪、我的交互半径」。
// 输入与 UI 由游戏的交互驱动/样例控制, 避免框架替项目决定 E 键或对话框长什么样。
// ============================================================

namespace HYC.Framework.NPC
{
    [UnityEngine.AddComponentMenu("HYC/NPC/NPC Agent")]
    public sealed class NpcAgent : UnityEngine.MonoBehaviour
    {
        [UnityEngine.SerializeField] private NpcProfileAsset profile;

        [UnityEngine.Tooltip("覆盖档案里的交互半径；<=0 用档案值。")]
        [UnityEngine.SerializeField] private float interactRadiusOverride;

        public NpcProfileAsset Profile => profile;

        public float InteractRadius
        {
            get
            {
                if (interactRadiusOverride > 0f) return interactRadiusOverride;
                return profile != null ? profile.interactRadius : 2f;
            }
        }

        public string DisplayName => profile != null ? profile.ResolvedName : name;

        public string Prompt => profile != null ? profile.ResolvedPrompt : "交谈";

        private void OnEnable()
        {
            if (profile != null) NpcInteractionService.Register(this);
        }

        private void OnDisable()
        {
            NpcInteractionService.Unregister(this);
        }

        /// <summary>运行期/样例绑定档案；重复绑定会先反注册旧的。</summary>
        public void Bind(NpcProfileAsset value)
        {
            profile = value;
            NpcInteractionService.Unregister(this);
            if (isActiveAndEnabled && profile != null) NpcInteractionService.Register(this);
        }

        private void OnDrawGizmosSelected()
        {
            var r = InteractRadius;
            UnityEngine.Gizmos.color = new UnityEngine.Color(0.3f, 0.8f, 0.7f, 0.35f);
            UnityEngine.Gizmos.DrawWireSphere(transform.position, r);
        }
    }
}
