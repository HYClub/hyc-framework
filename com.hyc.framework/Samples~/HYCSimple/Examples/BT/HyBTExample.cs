// =============================================================================
//  HYCSimple · Examples · 行为树（AI 线）
//
//  为什么这个例子单独一个 asmdef 且开了 allowUnsafeCode：
//    要把树结构（节点类型 / 层级 / 每个节点的运行时状态）画出来，必须读
//    `BTManager.TryGet(treeId)` 返回的 `BTRootBlob*`（裸指针，Blob 不能托管拷贝）。
//    根样例外层 asmdef 刻意 allowUnsafeCode=false（这样宿主不需开 unsafe），
//    所以只把「需要 unsafe 的这一小块」放进独立程序集，不污染其余样例。
//
//  演示链路：BTBlobLoader.LoadAll（打包导出的 StreamingAssets/BTBlob）
//      → BTManager.Register → 实体挂 RunningBT{TreeId}
//      → BTInterpreterSystem（A3）逐帧 Tick → 本窗口读结果与每节点状态。
// =============================================================================

namespace HYC.Simple.Examples.BT
{
    /// <summary>行为树例子入口：确保宿主 → 打开 HYC 窗口。</summary>
    public sealed class HyBTExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HyBTWindow _window;

        private void Start()
        {
            EnsureCamera();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HyBTWindow>();
            UnityEngine.Debug.Log("[HYC-Hub][BT] 例子就绪");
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
