// =============================================================================
//  HYCSimple · Examples · 天赋树（系统线）
//
//  演示「树是数据、状态机管四态、点数由宿主提供」：
//    TalentTreeAsset（运行时内存构造）→ TalentTree.Build（建索引）
//      → TalentRuntime（Bind + ITalentResourceProvider）→ GetSlotState / TryUnlock / TryLevelUp
//
//  ⚠️ 两个源码事实（与 53 号文档的旧描述不一致，这里以源码为准）：
//    1. `TalentRuntime` 是 **sealed**：不要再按文档去「继承 TalentRuntime 写 Controller」，
//       那会 CS0509。正确做法是 `new TalentRuntime()` + 自己实现 `ITalentResourceProvider`。
//    2. 视图 `TalentTreeView/TalentNodeView` 需要逐张卡片手工建（生成器那套是编辑器工具），
//       本例子不画卡片，只把「四态 + 前置 + 消耗」用表格讲清楚——逻辑才是这一课的重点。
// =============================================================================

namespace HYC.Simple.Examples.Talent
{
    /// <summary>天赋例子入口：确保宿主 → 打开 HYC 窗口。</summary>
    public sealed class HyTalentExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HyTalentWindow _window;

        private void Start()
        {
            EnsureCamera();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HyTalentWindow>();
            UnityEngine.Debug.Log("[HYC-Hub][Talent] 例子就绪");
        }

        private void OnDestroy()
        {
            if (_window != null) _window.SetVisible(false);
        }

        private static void EnsureCamera()
        {
            if (UnityEngine.Camera.main != null) return;
            var go = new UnityEngine.GameObject("Main Camera", typeof(UnityEngine.Camera));
            go.tag = "MainCamera";
            var cam = go.GetComponent<UnityEngine.Camera>();
            cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
            cam.backgroundColor = new UnityEngine.Color(0.035f, 0.04f, 0.05f);
            cam.transform.position = new UnityEngine.Vector3(0f, 0f, -10f);
        }
    }
}
