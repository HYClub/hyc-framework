// =============================================================================
//  HYCSimple · Examples · 红点树（系统线）
//
//  演示「注册一棵静态树 + 只给叶子打标 + 父节点自动聚合」：
//    RedDotManager.Register(key, parent, name, mode)
//      → Mark / SetCount（只写自身）→ 父链自动重算 → IsActive / GetCount（聚合）
//      → OnChanged 事件（聚合值变化时逐级回调）
//
//  ⚠️ 键只能是 int（`new RedDotKey(id)`，没有 string 构造）；节点是进程级静态结构，主线程使用。
// =============================================================================

namespace HYC.Simple.Examples.RedDot
{
    /// <summary>红点例子入口。</summary>
    public sealed class HyRedDotExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HyRedDotWindow _window;

        private void Start()
        {
            EnsureCamera();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HyRedDotWindow>();
            UnityEngine.Debug.Log("[HYC-Hub][RedDot] 例子就绪");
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
