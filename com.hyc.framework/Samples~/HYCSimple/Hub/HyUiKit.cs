// =============================================================================
//  HYCSimple · Hub · 代码搭 UGUI 的小工具箱
//
//  为什么 Hub 不依赖 prefab：
//    样例的其余部分也都走「运行期搭 UI + HYC UI 系统托管」这条路（见 HYCSimpleDialogueHyUi）。
//    Hub 是给所有例子用的入口，最怕的就是「prefab 丢了 / Addressables 没构建 → 整个浏览器打不开」，
//    所以它同样零资产：Canvas / 列表 / 按钮全在代码里建。
//
//  坐标约定：一律用 **1920×1080 参考分辨率下的左上角坐标**（x 向右、y 向下为正），
//  内部换算成 anchor(0,1) 的 anchoredPosition。这样布局写起来像写表格，改起来不容易错位。
// =============================================================================

namespace HYC.Simple.Hub
{
    /// <summary>代码搭 UGUI 的工具集（Hub / 例子窗口共用）。</summary>
    public static class HyUiKit
    {
        /// <summary>参考分辨率（与框架 UIManager 默认一致）。</summary>
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;

        private static UnityEngine.Font s_font;

        /// <summary>取一份可显示中文的字体：编辑器用内置 LegacyRuntime.ttf，运行时用系统字体。</summary>
        public static UnityEngine.Font LoadFont()
        {
            if (s_font != null) return s_font;
            if (!UnityEngine.Application.isPlaying)
            {
                s_font = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
                if (s_font != null) return s_font;
            }
            s_font = UnityEngine.Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "Noto Sans CJK SC", "Arial" }, 20);
            return s_font;
        }

        /// <summary>
        /// 确保场景里有 EventSystem，并按**工程实际的输入后端**挑模块。
        ///
        /// ⚠️ 这段必须按编译宏分派（照抄 FrameworkBootstrapBase.EnsureEventSystem 的选择）：
        ///    · 新输入工程（或 Both）必须用 InputSystemUIInputModule——挂 StandaloneInputModule 会每帧读
        ///      旧的 UnityEngine.Input，在「仅 Input System」下直接抛异常、TickModules 中断 ⇒ 点击全失效；
        ///    · 纯旧输入工程则相反，InputSystemUIInputModule 拿不到设备 ⇒ 同样点不动。
        ///   实测踩坑：宿主工程 ProjectSettings 的 activeInputHandler 若是 0（Only Old），
        ///   而这里硬挂新模块，症状是「UI 渲染正常但鼠标点击没反应」且不报任何错。
        /// </summary>
        public static void EnsureEventSystem()
        {
            // 用 EventSystem.current 判断：它只在「有启用实例」时非空，
            // 比 FindObjectOfType 更能识别「挂了组件但被禁用」的假就绪状态。
            if (UnityEngine.EventSystems.EventSystem.current != null) return;

            var go = new UnityEngine.GameObject("EventSystem");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();

#if ENABLE_INPUT_SYSTEM
            // 指针由模块派发；键盘/手柄导航归框架（UIManager/HotkeyManager），
            // 模块若同时接 move/submit/cancel，按键会走两步。
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.move = null;
            module.submit = null;
            module.cancel = null;
#elif ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
        }

        /// <summary>建一个 ScreenSpaceOverlay Canvas（带 CanvasScaler + GraphicRaycaster）。</summary>
        public static UnityEngine.GameObject CreateCanvas(string name, UnityEngine.Transform parent, int sortingOrder)
        {
            var go = new UnityEngine.GameObject(name,
                typeof(UnityEngine.RectTransform), typeof(UnityEngine.Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<UnityEngine.Canvas>();
            canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new UnityEngine.Vector2(RefWidth, RefHeight);
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        /// <summary>
        /// 建一个**铺满父级**的透明容器（不画东西）。
        ///
        /// 用途：让界面能有 "Header/Title"、"ListPanel/List" 这种可读的层级路径（Binder 按路径找），
        /// 同时**不改变子物体的坐标基准** —— 容器铺满父级，所以子物体仍按 1920×1080 画布左上角坐标摆放。
        /// </summary>
        public static UnityEngine.RectTransform Folder(UnityEngine.Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
            {
                var existRect = existing as UnityEngine.RectTransform;
                if (existRect != null) return existRect;
            }

            var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = UnityEngine.Vector2.zero;
            rt.anchorMax = UnityEngine.Vector2.one;
            rt.offsetMin = UnityEngine.Vector2.zero;
            rt.offsetMax = UnityEngine.Vector2.zero;
            return rt;
        }

        /// <summary>把 "A/B/C" 解析成父容器 + 叶子名。</summary>
        private static UnityEngine.Transform ResolveParent(UnityEngine.Transform root, string path, out string leaf)
        {
            var parts = path.Split('/');
            leaf = parts[parts.Length - 1];
            var parent = root;
            for (var i = 0; i < parts.Length - 1; i++)
            {
                parent = Folder(parent, parts[i]);
            }
            return parent;
        }

        /// <summary>左上角坐标系下的矩形（x 向右、y 向下为正）。name 支持 "A/B" 路径。</summary>
        public static UnityEngine.RectTransform Rect(UnityEngine.Transform parent, string name,
            float x, float y, float w, float h)
        {
            string leaf;
            var realParent = ResolveParent(parent, name, out leaf);
            var go = new UnityEngine.GameObject(leaf, typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(realParent, false);
            rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
            rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
            rt.pivot = new UnityEngine.Vector2(0f, 1f);
            rt.sizeDelta = new UnityEngine.Vector2(w, h);
            rt.anchoredPosition = new UnityEngine.Vector2(x, -y);
            return rt;
        }

        /// <summary>纯色块（背景板）。</summary>
        public static UnityEngine.UI.Image Panel(UnityEngine.Transform parent, string name,
            float x, float y, float w, float h, UnityEngine.Color color)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.01f;
            return img;
        }

        /// <summary>文本。raycastTarget 默认关（文本不该挡点击）。</summary>
        public static UnityEngine.UI.Text Text(UnityEngine.Transform parent, string name,
            float x, float y, float w, float h, string content, int size,
            UnityEngine.Color color, UnityEngine.TextAnchor anchor = UnityEngine.TextAnchor.MiddleLeft)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var text = rt.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = LoadFont();
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.text = content;
            text.raycastTarget = false;
            text.horizontalOverflow = UnityEngine.HorizontalWrapMode.Wrap;
            text.verticalOverflow = UnityEngine.VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>按钮（含居中标签）。返回 Button，标签文本用 <see cref="HyUiKit.ButtonLabel"/> 取。</summary>
        public static UnityEngine.UI.Button Button(UnityEngine.Transform parent, string name,
            float x, float y, float w, float h, string label, System.Action onClick,
            UnityEngine.Color? background = null)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = background ?? new UnityEngine.Color(0.17f, 0.21f, 0.29f, 0.98f);
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = UnityEngine.Color.white;
            colors.highlightedColor = new UnityEngine.Color(1.15f, 1.15f, 1.2f, 1f);
            colors.pressedColor = new UnityEngine.Color(0.8f, 0.85f, 0.95f, 1f);
            button.colors = colors;

            var text = Text(rt, "Label", 0f, 0f, 0f, 0f, label, 17,
                new UnityEngine.Color(0.88f, 0.91f, 0.96f), UnityEngine.TextAnchor.MiddleCenter);
            var textRt = text.rectTransform;
            textRt.anchorMin = UnityEngine.Vector2.zero;
            textRt.anchorMax = UnityEngine.Vector2.one;
            textRt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
            textRt.offsetMin = UnityEngine.Vector2.zero;
            textRt.offsetMax = UnityEngine.Vector2.zero;

            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        /// <summary>取按钮里的标签文本（改文案用）。</summary>
        public static UnityEngine.UI.Text ButtonLabel(UnityEngine.UI.Button button)
            => button == null ? null : button.GetComponentInChildren<UnityEngine.UI.Text>();

        /// <summary>改按钮文案。</summary>
        public static void SetLabel(UnityEngine.UI.Button button, string label)
        {
            var text = ButtonLabel(button);
            if (text != null) text.text = label;
        }

        /// <summary>整屏底色（Hub / 例子窗口垫底，避免透出场景背景导致字看不清）。</summary>
        public static UnityEngine.UI.Image Backdrop(UnityEngine.Transform parent, float alpha = 0.98f)
            => Panel(parent, "Backdrop", 0f, 0f, RefWidth, RefHeight,
                new UnityEngine.Color(0.045f, 0.05f, 0.065f, alpha));
    }
}
