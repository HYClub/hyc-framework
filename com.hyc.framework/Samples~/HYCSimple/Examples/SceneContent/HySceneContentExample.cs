// =============================================================================
//  HYCSimple · Examples · SceneContent（场景线）
//
//  演示「关卡内容物是导出的数据，不是一个个人肉摆的引用」：
//    编辑器：关卡 prefab 上挂标记组件 → SceneContentExporter.Export(prefab, "hy/level-demo")
//            → StreamingAssets/SceneContent/<guid>.blob + index.json（业务 key → GUID）
//    运行期：SceneContentLoader.LoadByKey("hy/level-demo", spawner) → 逐条回调 spawner
//
//  ⚠️ 导出是编辑器行为（SceneContentExporter 在 Editor 程序集）；运行期只能「加载已导出的产物」。
//     本工程在 tools/25-audit.ps1 里通过 HyContentPrep 自动做一次导出，所以打开例子就有数据。
// =============================================================================

namespace HYC.Simple.Examples.SceneContent
{
    /// <summary>SceneContent 例子入口。</summary>
    public sealed class HySceneContentExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HySceneContentWindow _window;

        private void Start()
        {
            EnsureCamera();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HySceneContentWindow>();
            UnityEngine.Debug.Log("[HYC-Hub][SceneContent] 例子就绪");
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
            cam.transform.position = new UnityEngine.Vector3(0f, 3f, -8f);
            cam.transform.LookAt(UnityEngine.Vector3.zero);
        }
    }
}
