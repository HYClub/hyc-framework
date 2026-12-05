// =============================================================================
//  HYCSimple · Examples · 本地化（数据线第二个例子）
//
//  演示「一份 key，多种语言」的真实链路：
//    HYCSimpleLocSampleData 在运行时用框架同款 BlobBuilder 造出 id / cn.lang / en.lang / lang
//    → LocalizationManager.Reload(folder) → GetText / GetTextByLang / HasKey / SetLanguage。
//
//  ⚠️ 宿主安全守则（沿用样例的做法，别删）：
//    LocalizationManager 是**进程级静态单例**，Reload() 会整表替换。若宿主工程已经加载了自己的
//    本地化数据，示例必须只读、不能抢表。EnsureLoaded() 的返回值就是「有没有接管」，本例据此
//    禁用切语言按钮并明确提示，绝不悄悄改写宿主表。
// =============================================================================

namespace HYC.Simple.Examples
{
    /// <summary>本地化例子入口：加载示例数据 → 打开 HYC 窗口。</summary>
    public sealed class HyLocExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HyLocWindow _window;

        private void Start()
        {
            EnsureCamera();

            // true = 示例接管了全局表；false = 宿主已有自己的表（只读演示）
            var owns = HYC.Simple.HYCSimpleLocSampleData.EnsureLoaded();

            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HyLocWindow>(owns);

            UnityEngine.Debug.Log("[HYC-Hub][Loc] 例子就绪：接管全局表=" + owns
                + " IDs=" + (HYC.Framework.Loc.LocalizationManager.IDs != null
                    ? HYC.Framework.Loc.LocalizationManager.IDs.Length : 0)
                + " 当前语言=" + HYC.Framework.Loc.LocalizationManager.SelectedLanguage);
        }

        private void OnDestroy()
        {
            // 窗口归宿主保管（见 HyExampleNavHost.OpenKept），离场只隐藏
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
