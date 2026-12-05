// =============================================================================
//  HYCSimple · Examples · 属性（数据线第三个例子）
//
//  演示「属性袋」的完整链路：
//    AttributeSetAsset（预设：挑哪些属性、初值多少）
//      → AttributeInitializer.InitFromSet（实体 + DynamicBuffer<AttributeValue> 灌值）
//      → GameAttrBag（向导生成的枚举访问器：零手写 key、拼错编译期报错）
//      → AttributeStore（ulong key 版，Job/Burst 友好的底层通道）
//
//  ⚠️ 预设资产从哪来：
//    编辑器里优先读菜单生成的真实资产 Assets/HYCSimpleSampleAssets/GameHeroSet.asset；
//    出包后没有 AssetDatabase，就**运行时构造**一个等价的 AttributeSetAsset（值一模一样）——
//    这样例子在 player 里也能跑，不依赖「先点过菜单」。
//
//  ⚠️ Float 的 raw 不是 float 位模式而是 **double 的位模式**（框架约定）：
//    raw = System.BitConverter.DoubleToInt64Bits(v)，读回同理。别自己写 (long)floatBits。
// =============================================================================

namespace HYC.Simple.Examples
{
    /// <summary>属性例子入口：确保宿主 → 打开 HYC 窗口。</summary>
    public sealed class HyAttrExample : UnityEngine.MonoBehaviour
    {
        private HYC.Simple.Hub.HyExampleNavHost _host;
        private HyAttrWindow _window;

        private void Start()
        {
            EnsureCamera();
            _host = HYC.Simple.Hub.HyExampleNavHost.Ensure();
            _window = _host.OpenKept<HyAttrWindow>();
            UnityEngine.Debug.Log("[HYC-Hub][Attr] 例子就绪");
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
