// =============================================================================
//  HYCSimple · Hub · 总览场景入口
//
//  场景里只有这一个组件（+ 相机）。它把常驻宿主叫起来，然后打开总览窗口。
//  场景本身由编辑器生成：HYC Framework/Samples/Hub/生成/重建全部例子场景。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>总览场景：确保常驻宿主 + 打开总览窗口。</summary>
    public sealed class HyHubScene : UnityEngine.MonoBehaviour
    {
        private void Start()
        {
            EnsureCamera();

            var host = HyExampleNavHost.Ensure();
            host.OpenHub();

            UnityEngine.Debug.Log("[HYC-Hub] 总览就绪：共 " + HyExampleRouter.Count + " 个例子");
        }

        /// <summary>Hub 是纯 UI 场景，没有相机时 Game 视图会一片黑（ScreenSpaceOverlay 也需要至少一台相机做清屏）。</summary>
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
