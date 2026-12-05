// =============================================================================
//  HYCSimple · Hub · 打包自检（player 里跑，不依赖 Test Runner）
//
//  为什么不用 PlayMode 测试覆盖「切场景」：
//    Test Runner 跑 PlayMode 时会先把你**编辑器当前打开的场景**跑起来，再切到测试场景；
//    样例自己会建/销毁 World，这种世界生命周期和测试夹具互相踩，症状是 Entities 组里留下
//    已销毁系统、每帧刷 `system state is not initialized` —— 跟被测量的逻辑毫无关系。
//    ⇒ 场景切换这种「进程级 + 跨场景」的行为，放到**真实 player** 里验证最干净。
//
//  自检覆盖的四层（顺序即执行顺序）：
//    1) 总览能起来（hub-ready）
//    2) 列表条目能被**合成射线**命中（click-probe）—— 验 Canvas/GraphicRaycaster/EventSystem 三件套
//    3) 列表条目能被**真实鼠标事件**点中（real-click）—— 验 InputSystemUIInputModule 的动作绑定；
//       这一层是 2026-11 用户实测"点不动"以后补的：合成射线能过、真实点击仍然可能没派发
//    4) 13 个例子逐个进得去，再回总览（entered i/N + back-hub + pass）
//
//  ⚠️ 探针必须等帧：
//    · Canvas 未渲染前 `Graphic.depth == -1`，Graphic.Raycast 直接返回 false；
//    · EventSystem 的 inputModule 要跑过一次 Update 才会成为 currentInputModule。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>打包自检：只在命令行带 <c>-hycselftest</c> 时运行（挂在常驻宿主上，随宿主跨场景存活）。</summary>
    public sealed class HySelfTestRunner : UnityEngine.MonoBehaviour
    {
        /// <summary>命令行开关。</summary>
        public const string ArgSwitch = "-hycselftest";

        /// <summary>完成标记（宿主脚本等它出现）。</summary>
        public const string DoneMarker = "[HYC-SELFTEST] done";

        /// <summary>判断当前进程是否带自检开关。</summary>
        public static bool Requested()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], ArgSwitch, System.StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private void Start()
        {
            if (!Requested())
            {
                enabled = false;
                return;
            }
            StartCoroutine(Run());
        }

        private System.Collections.IEnumerator Run()
        {
            var catalog = HyExampleRouter.Catalog;
            UnityEngine.Debug.Log("[HYC-SELFTEST] hub-ready examples=" + HyExampleRouter.Count
                + " hub=" + catalog.HubSceneName);

            if (HyExampleRouter.Count == 0)
            {
                UnityEngine.Debug.LogError("[HYC-SELFTEST] failed: 例子目录为空");
                UnityEngine.Debug.Log(DoneMarker);
                UnityEngine.Application.Quit(2);
                yield break;
            }

            // 等几帧：Canvas 首帧渲染 + EventSystem 首次 Update 之后，射线与输入模块才就绪
            yield return null;
            yield return null;
            yield return new UnityEngine.WaitForEndOfFrame();
            yield return null;

            LogInputModuleState();

            var rayOk = ProbeRaycastHit();
            UnityEngine.Debug.Log("[HYC-SELFTEST] click-probe ok=" + rayOk);

            var realClickOk = false;
            yield return RealClickProbe(result => realClickOk = result);
            UnityEngine.Debug.Log("[HYC-SELFTEST] real-click ok=" + realClickOk);

            // 逐个进入每个例子（每个给 8 秒加载窗口），全部进得去才算过。
            var allEntered = true;
            var hubHidden = false;
            for (var i = 0; i < HyExampleRouter.Count; i++)
            {
                HyExampleRouter.OpenIndex(i);
                yield return WaitUntilIndex(i, 8f);

                var entered = HyExampleRouter.CurrentIndex == i;
                var current = HyExampleRouter.Current;

                // 进例子后 Hub 必须隐藏（否则会与例子 UI 叠在一起）
                if (i == 0)
                {
                    var h = HyExampleNavHost.Ensure();
                    var hidden = h == null || h.HubWindow == null || h.HubWindow.View == null
                                 || !h.HubWindow.View.activeSelf;
                    UnityEngine.Debug.Log("[HYC-SELFTEST] hub-hidden=" + hidden);
                    hubHidden = hidden;
                }
                UnityEngine.Debug.Log("[HYC-SELFTEST] entered " + (i + 1) + "/" + HyExampleRouter.Count
                    + " ok=" + entered + " scene=" + (current != null ? current.SceneName : "?"));
                if (!entered) allEntered = false;
                yield return new UnityEngine.WaitForSeconds(0.2f);
            }

            HyExampleRouter.OpenHub();
            yield return WaitUntilHub(8f);
            UnityEngine.Debug.Log("[HYC-SELFTEST] back-hub isHub=" + HyExampleRouter.IsHub);

            var ok = HyExampleRouter.IsHub && allEntered && rayOk && realClickOk && hubHidden;
            UnityEngine.Debug.Log(ok ? "[HYC-SELFTEST] pass" : "[HYC-SELFTEST] fail");
            UnityEngine.Debug.Log(DoneMarker);
            UnityEngine.Application.Quit(ok ? 0 : 1);
        }

        /// <summary>诊断：UI 输入模块有没有绑定指针动作（绑定为空 = 真实鼠标永远不会被派发）。</summary>
        private static void LogInputModuleState()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var module = es != null
                ? es.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule
                : null;
            var mouse = UnityEngine.InputSystem.Mouse.current;

            UnityEngine.Debug.Log("[HYC-SELFTEST] input diag module=" + (module != null)
                + " enabled=" + (module != null && module.enabled)
                + " actionsAsset=" + (module != null && module.actionsAsset != null ? module.actionsAsset.name : "NULL")
                + " point=" + (module != null && module.point != null && module.point.action != null ? module.point.action.name : "NULL")
                + " leftClick=" + (module != null && module.leftClick != null && module.leftClick.action != null ? module.leftClick.action.name : "NULL")
                + " mouse=" + (mouse != null)
                + " mousePos=" + (mouse != null ? mouse.position.ReadValue().ToString("0") : "-"));
        }

        /// <summary>
        /// 合成射线探针：在 Item0 的屏幕位置做 RaycastAll，命中结果里必须存在带 Button 的对象。
        /// 覆盖：Canvas / GraphicRaycaster / EventSystem / 层级遮挡。
        /// </summary>
        private static bool ProbeRaycastHit()
        {
            var host = HyExampleNavHost.Ensure();
            if (host == null || host.HubWindow == null || host.HubWindow.View == null) return false;

            var item = host.HubWindow.View.transform.Find("ListPanel/List/Item0");
            if (item == null) return false;

            var rt = item as UnityEngine.RectTransform;
            if (rt == null) return false;

            var corners = new UnityEngine.Vector3[4];
            rt.GetWorldCorners(corners);
            var screen = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * 0.5f);

            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null)
            {
                UnityEngine.Debug.LogWarning("[HYC-SELFTEST] 没有 EventSystem（鼠标点击一定无效）");
                return false;
            }

            var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = screen };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(ped, hits);

            var names = new System.Text.StringBuilder();
            for (var i = 0; i < hits.Count && i < 4; i++)
            {
                names.Append(hits[i].gameObject != null ? hits[i].gameObject.name : "null").Append(' ');
            }
            UnityEngine.Debug.Log("[HYC-SELFTEST] raycast@(" + screen.x.ToString("0") + "," + screen.y.ToString("0")
                + ") hits=" + hits.Count + " → " + names);

            for (var i = 0; i < hits.Count; i++)
            {
                if (hits[i].gameObject != null
                    && hits[i].gameObject.GetComponentInParent<UnityEngine.UI.Button>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 真实输入探针：往 Input System 队列注入「鼠标移到 Item1 并点一下」，再看 Hub 的选中项是否变成 1。
        /// 走 EventSystem → InputSystemUIInputModule → Button 全链路；合成射线探针测不到「模块没绑动作」。
        /// </summary>
        private static System.Collections.IEnumerator RealClickProbe(System.Action<bool> onDone)
        {
            var host = HyExampleNavHost.Ensure();
            var window = host != null ? host.HubWindow : null;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (window == null || window.View == null || mouse == null)
            {
                onDone(false);
                yield break;
            }

            var item = window.View.transform.Find("ListPanel/List/Item1");
            if (item == null)
            {
                onDone(false);
                yield break;
            }

            var corners = new UnityEngine.Vector3[4];
            ((UnityEngine.RectTransform)item).GetWorldCorners(corners);
            var screen = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * 0.5f);

            var before = window.SelectedIndex;

            var move = new UnityEngine.InputSystem.LowLevel.MouseState
            {
                position = new UnityEngine.Vector2Int((int)screen.x, (int)screen.y),
            };
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, move);
            yield return null;

            var down = move.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, down);
            yield return null;
            yield return null;

            var up = down.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, false);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, up);
            yield return null;
            yield return null;

            var after = window.SelectedIndex;
            UnityEngine.Debug.Log("[HYC-SELFTEST] real-click probe: before=" + before + " after=" + after
                + " at(" + screen.x.ToString("0") + "," + screen.y.ToString("0") + ")");
            onDone(after == 1);
        }

        private System.Collections.IEnumerator WaitUntilIndex(int index, float timeout)
        {
            var deadline = UnityEngine.Time.realtimeSinceStartup + timeout;
            while (UnityEngine.Time.realtimeSinceStartup < deadline)
            {
                if (HyExampleRouter.CurrentIndex == index) yield break;
                yield return null;
            }
            UnityEngine.Debug.LogWarning("[HYC-SELFTEST] 等待进入第 " + index + " 个例子超时");
        }

        private System.Collections.IEnumerator WaitUntilHub(float timeout)
        {
            var deadline = UnityEngine.Time.realtimeSinceStartup + timeout;
            while (UnityEngine.Time.realtimeSinceStartup < deadline)
            {
                if (HyExampleRouter.IsHub) yield break;
                yield return null;
            }
        }
    }
}
