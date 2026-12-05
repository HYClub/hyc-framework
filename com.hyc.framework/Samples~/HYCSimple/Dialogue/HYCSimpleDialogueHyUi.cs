// =============================================================================
//  HYCSimple · Dialogue 示例 · HYC UI 视图搭建
//  用代码搭一个 ScreenSpaceOverlay Canvas + Panel/Text/Button/ChoiceRoot，
//  再交给 HYCSimpleDialogueBinder 绑定。这样示例不需要 prefab / Addressables，
//  但运行的仍是 HYC 的 BaseDialogSystem<T> + IComponentBinder 链路。
// =============================================================================

namespace HYC.Simple
{
    public static class HYCSimpleDialogueHyUi
    {
        public const string PrefabAddress = "UI/Dialogue/HYCSimpleDialogue";

        public static UnityEngine.GameObject Build(UnityEngine.Transform parent, bool ensureEventSystem = true)
        {
            var root = new UnityEngine.GameObject("HYCSimpleDialogueCanvas",
                typeof(UnityEngine.RectTransform), typeof(UnityEngine.Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster),
                typeof(UnityEngine.CanvasGroup));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<UnityEngine.Canvas>();
            canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new UnityEngine.Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.GetComponent<UnityEngine.CanvasGroup>().alpha = 1f;

            if (ensureEventSystem) EnsureEventSystem();

            var font = LoadFont();

            var panel = NewRect("Panel", root.transform, new UnityEngine.Vector2(0.5f, 0f),
                new UnityEngine.Vector2(0.5f, 0f), new UnityEngine.Vector2(1240f, 330f),
                new UnityEngine.Vector2(0f, 36f));
            var panelImage = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            panelImage.color = new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.97f);

            NewText("Speaker", panel, font, 24, UnityEngine.TextAnchor.MiddleLeft,
                new UnityEngine.Color(0.86f, 0.72f, 0.40f), new UnityEngine.Vector2(0f, 1f),
                new UnityEngine.Vector2(0f, 1f), new UnityEngine.Vector2(1100f, 30f),
                new UnityEngine.Vector2(36f, -16f));
            NewText("Body", panel, font, 21, UnityEngine.TextAnchor.UpperLeft,
                new UnityEngine.Color(0.82f, 0.85f, 0.90f), new UnityEngine.Vector2(0f, 1f),
                new UnityEngine.Vector2(0f, 1f), new UnityEngine.Vector2(1168f, 132f),
                new UnityEngine.Vector2(36f, -52f));
            NewText("Hint", panel, font, 14, UnityEngine.TextAnchor.MiddleLeft,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f), new UnityEngine.Vector2(0f, 0f),
                new UnityEngine.Vector2(0f, 0f), new UnityEngine.Vector2(760f, 24f),
                new UnityEngine.Vector2(36f, 12f));

            var choiceRoot = NewRect("ChoiceRoot", panel, new UnityEngine.Vector2(0f, 0f),
                new UnityEngine.Vector2(0f, 0f), new UnityEngine.Vector2(1168f, 150f),
                new UnityEngine.Vector2(36f, 44f));

            var continueButton = NewButton("Continue", panel, font, "继续 (E)",
                new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(1f, 0f),
                new UnityEngine.Vector2(170f, 36f), new UnityEngine.Vector2(-24f, 12f));

            NewText("Prompt", root.transform, font, 18, UnityEngine.TextAnchor.MiddleCenter,
                new UnityEngine.Color(0.88f, 0.91f, 0.96f), new UnityEngine.Vector2(0.5f, 0f),
                new UnityEngine.Vector2(0.5f, 0f), new UnityEngine.Vector2(760f, 32f),
                new UnityEngine.Vector2(0f, 16f));
            var toast = NewText("Toast", root.transform, font, 17, UnityEngine.TextAnchor.MiddleCenter,
                new UnityEngine.Color(0.85f, 0.90f, 0.70f), new UnityEngine.Vector2(0.5f, 1f),
                new UnityEngine.Vector2(0.5f, 1f), new UnityEngine.Vector2(760f, 32f),
                new UnityEngine.Vector2(0f, -24f));
            toast.gameObject.SetActive(false);

            panel.gameObject.SetActive(false);
            _ = choiceRoot;
            _ = continueButton;
            return root;
        }

        private static UnityEngine.Font LoadFont()
        {
            if (!UnityEngine.Application.isPlaying)
            {
                var builtin = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
                if (builtin != null) return builtin;
            }
            return UnityEngine.Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "Arial" }, 20);
        }
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var go = new UnityEngine.GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        private static UnityEngine.RectTransform NewRect(string name, UnityEngine.Transform parent,
            UnityEngine.Vector2 anchorMin, UnityEngine.Vector2 anchorMax, UnityEngine.Vector2 size,
            UnityEngine.Vector2 position)
        {
            var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new UnityEngine.Vector2(anchorMin.x, anchorMin.y);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        private static UnityEngine.UI.Text NewText(string name, UnityEngine.Transform parent,
            UnityEngine.Font font, int size, UnityEngine.TextAnchor anchor, UnityEngine.Color color,
            UnityEngine.Vector2 anchorMin, UnityEngine.Vector2 anchorMax, UnityEngine.Vector2 dimensions,
            UnityEngine.Vector2 position)
        {
            var rt = NewRect(name, parent, anchorMin, anchorMax, dimensions, position);
            var text = rt.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = UnityEngine.HorizontalWrapMode.Wrap;
            text.verticalOverflow = UnityEngine.VerticalWrapMode.Overflow;
            return text;
        }

        private static UnityEngine.UI.Button NewButton(string name, UnityEngine.Transform parent,
            UnityEngine.Font font, string label, UnityEngine.Vector2 anchorMin,
            UnityEngine.Vector2 anchorMax, UnityEngine.Vector2 size, UnityEngine.Vector2 position)
        {
            var rt = NewRect(name, parent, anchorMin, anchorMax, size, position);
            var image = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new UnityEngine.Color(0.20f, 0.25f, 0.34f, 0.98f);
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var text = NewText("Label", rt, font, 16, UnityEngine.TextAnchor.MiddleCenter,
                new UnityEngine.Color(0.88f, 0.91f, 0.96f), UnityEngine.Vector2.zero,
                UnityEngine.Vector2.one, new UnityEngine.Vector2(0f, 0f), UnityEngine.Vector2.zero);
            text.rectTransform.anchorMin = UnityEngine.Vector2.zero;
            text.rectTransform.anchorMax = UnityEngine.Vector2.one;
            text.rectTransform.offsetMin = UnityEngine.Vector2.zero;
            text.rectTransform.offsetMax = UnityEngine.Vector2.zero;
            text.text = label;
            return button;
        }
    }
}



