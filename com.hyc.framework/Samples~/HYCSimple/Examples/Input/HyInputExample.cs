// =============================================================================
//  HYCSimple · Examples · 输入组件化（交互线第一个例子）
//
//  演示「输入不是轮询 Query，而是 A0 每帧写进玩家实体」这条链路：
//    SampleInputAssetBuilder（运行时构造 InputActionAsset，UI / Sense 两个 map）
//      → InputPlayerRegistry.Register(玩家实体, 该玩家独占的资产实例)
//      → InputComponentDriverSystem（A0）把当前输入写进 UIInputComponent / SenseInputComponent
//      → 玩法/UI 在 B9 之后读组件（本例在 OnViewUpdate 里读，正是最晚的一层）
//
//  ⚠️ 输入资产走「代码构造」而不是 .inputactions 资产：
//    例子要能从 Hub 直接进、打包也能跑，零资产最省事；真实项目请在 Input System 编辑器里
//    可视化编辑 map，再用 InputComponentMapping 指向它生成组件（见 Input/AI-NOTES.md）。
// =============================================================================

namespace HYC.Simple.Examples
{
    /// <summary>输入例子入口：确保宿主 → 打开 HYC 窗口。</summary>
    public sealed class HyInputExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HyInputWindow _window;

        private void Start()
        {
            EnsureCamera();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HyInputWindow>();
            UnityEngine.Debug.Log("[HYC-Hub][Input] 例子就绪");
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
