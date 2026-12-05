// =============================================================================
//  HYCSimple · Examples · 运行时设置（系统线收尾）
//
//  这里演示的是**运行时**设置载体 `FrameworkSettings`（`Resources/FrameworkSettings`，
//  没有就用代码默认值）—— 注意和「HYC Settings 编辑器窗口」不是一回事：
//  那个窗口在 Editor 程序集（`HYC.Framework.Editor`），运行时不存在，不能拿来做游戏内设置界面。
//
//  链路：FrameworkSettings.Instance（Resources 资产 / 代码默认）
//      → 改 targetFramerate / vSync / audioMuted / defaultLanguage
//      → 应用到引擎（Application.targetFrameRate / QualitySettings.vSyncCount / AudioListener.volume）
//      → 用 SaveManager 持久化「玩家选择」（资产在包里是只读的，玩家的改动必须自己存）
// =============================================================================

namespace HYC.Simple.Examples.Settings
{
    /// <summary>玩家设置（持久化用；与 FrameworkSettings 的默认值分开）。</summary>
    [System.Serializable]
    public sealed class HyPlayerSettings
    {
        public int targetFramerate = 60;
        public bool vSync = true;
        public bool muted;
        public string language = "cn";
    }

    /// <summary>运行时设置例子入口。</summary>
    public sealed class HySettingsExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HySettingsWindow _window;

        private void Start()
        {
            EnsureCamera();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HySettingsWindow>();
            UnityEngine.Debug.Log("[HYC-Hub][Settings] 例子就绪");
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
