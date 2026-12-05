// =============================================================================
// HYCSimple · Dialogue 示例 · 运行期自建 UGUI 对话视图
// 为什么不用框架的 BaseDialogSystem + Addressables prefab:
//   示例要求「导入即可跑、零 .prefab/.unity 二进制」。这里用代码建 Canvas/Text/Button,
//   不依赖 Addressables 分组与 TMP 资源; 真实项目应换成 BaseDialogSystem<T> + prefab + Binder。
// =============================================================================

namespace HYC.Simple
{
    public sealed class HYCSimpleDialogueView : UnityEngine.MonoBehaviour
    {
        private UnityEngine.Canvas _canvas;
        private UnityEngine.RectTransform _panel;
        private UnityEngine.UI.Text _nameText;
        private UnityEngine.UI.Text _bodyText;
        private UnityEngine.UI.Text _promptText;
        private UnityEngine.UI.Text _hintText;
        private UnityEngine.UI.Text _toastText;
        private UnityEngine.RectTransform _choiceRoot;
        private readonly System.Collections.Generic.List<UnityEngine.UI.Button> _choiceButtons =
            new System.Collections.Generic.List<UnityEngine.UI.Button>();

        private HYC.Framework.Dialogue.DialogueSession _session;
        private HYC.Framework.Dialogue.DialogueLine _line;
        private System.Collections.Generic.IReadOnlyList<HYC.Framework.Dialogue.DialogueChoiceView> _choices;
        private UnityEngine.Coroutine _typing;
        private string _fullText = "";
        private bool _isTyping;
        private bool _built;
        private UnityEngine.Font _font;

        public void Init()
        {
            if (_built) return;
            _built = true;
            _font = ResolveFont();
            BuildCanvas();
            BuildPanel();
            Hide();
        }

        public void Bind(HYC.Framework.Dialogue.DialogueSession session)
        {
            Unbind();
            _session = session;
            if (_session == null) return;

            _session.OnLine += ShowLine;
            _session.OnChoices += ShowChoices;
            _session.OnEnd += HandleEnd;

            SetPrompt(null);
            _panel.gameObject.SetActive(true);

            if (_session.CurrentLine != null) ShowLine(_session.CurrentLine);
            else if (_session.CurrentChoices != null) ShowChoices(_session.CurrentChoices);
        }

        public void Unbind()
        {
            if (_session != null)
            {
                _session.OnLine -= ShowLine;
                _session.OnChoices -= ShowChoices;
                _session.OnEnd -= HandleEnd;
            }
            _session = null;
            _line = null;
            _choices = null;
            StopTyping();
        }

        public void SetPrompt(string text)
        {
            if (_promptText == null) return;
            _promptText.text = text ?? "";
            _promptText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void ShowToast(string text)
        {
            if (_toastText == null) return;
            StopCoroutineSafe(ref _toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(text));
        }

        private UnityEngine.Coroutine _toastRoutine;

        private System.Collections.IEnumerator ToastRoutine(string text)
        {
            _toastText.text = text ?? "";
            _toastText.gameObject.SetActive(true);
            yield return new UnityEngine.WaitForSecondsRealtime(1.8f);
            _toastText.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        private void Update()
        {
            if (_session == null || _panel == null || !_panel.gameObject.activeSelf) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            if (_line != null)
            {
                if (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame)
                {
                    if (_isTyping) FinishTyping();
                    else _session.Advance();
                }
                return;
            }

            if (_choices == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) Choose(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) Choose(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) Choose(2);
            else if (keyboard.digit4Key.wasPressedThisFrame) Choose(3);
        }

        private void Choose(int index)
        {
            if (_choices == null || index < 0 || index >= _choices.Count) return;
            _session.Choose(_choices[index].choiceId);
        }

        private void ShowLine(HYC.Framework.Dialogue.DialogueLine line)
        {
            _line = line;
            _choices = null;
            ClearChoices();
            _panel.gameObject.SetActive(true);
            _nameText.text = string.IsNullOrEmpty(line.speakerName) ? "" : line.speakerName;
            _hintText.text = "E / 空格 继续";
            _fullText = line.text ?? "";
            StopTyping();
            _typing = StartCoroutine(TypeRoutine(_fullText));
        }

        private void ShowChoices(System.Collections.Generic.IReadOnlyList<HYC.Framework.Dialogue.DialogueChoiceView> choices)
        {
            _line = null;
            _choices = choices;
            StopTyping();
            ClearChoices();
            _panel.gameObject.SetActive(true);
            _bodyText.text = _session != null && _session.Current != null
                ? HYC.Framework.Dialogue.DialogueText.Resolve(_session.Current.locKey, _session.Current.fallbackText)
                : "选择：";
            _hintText.text = "1-4 / 点击选择";
            if (choices == null) return;

            for (var i = 0; i < choices.Count; i++)
            {
                var index = i;
                var button = CreateButton("Choice" + i, (i + 1) + ". " + choices[i].text);
                button.onClick.AddListener(() => Choose(index));
                _choiceButtons.Add(button);
            }
        }

        private void HandleEnd(HYC.Framework.Dialogue.DialogueResult result)
        {
            _line = null;
            _choices = null;
            StopTyping();
            Hide();
            if (_session != null) HYC.Framework.Dialogue.DialogueSaveService.Save(
                (_session.Context as HYC.Framework.Dialogue.DialogueContext)?.Data);
            ShowToast("对话结束 · " + result.resultTag);
        }

        private System.Collections.IEnumerator TypeRoutine(string text)
        {
            _isTyping = true;
            _bodyText.text = "";
            var i = 0;
            while (i < text.Length)
            {
                i++;
                _bodyText.text = text.Substring(0, i);
                yield return new UnityEngine.WaitForSecondsRealtime(0.018f);
            }
            _bodyText.text = text;
            _isTyping = false;
            _typing = null;
        }

        private void FinishTyping()
        {
            StopTyping();
            _bodyText.text = _fullText;
        }

        private void StopTyping()
        {
            if (_typing != null)
            {
                StopCoroutine(_typing);
                _typing = null;
            }
            _isTyping = false;
        }

        private void ClearChoices()
        {
            for (var i = 0; i < _choiceButtons.Count; i++)
            {
                if (_choiceButtons[i] != null)
                    UnityEngine.Object.Destroy(_choiceButtons[i].gameObject);
            }
            _choiceButtons.Clear();
        }

        private void Hide()
        {
            if (_panel != null) _panel.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            Unbind();
            if (_canvas != null) UnityEngine.Object.Destroy(_canvas.gameObject);
        }

        // ==================== UI 构建 ====================

        private void BuildCanvas()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                var es = new UnityEngine.GameObject("DialogueEventSystem",
                    typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                UnityEngine.Object.DontDestroyOnLoad(es);
            }

            var go = new UnityEngine.GameObject("DialogueCanvas",
                typeof(UnityEngine.Canvas), typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));
            _canvas = go.GetComponent<UnityEngine.Canvas>();
            _canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 1000;

            var scaler = go.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new UnityEngine.Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 顶部交互提示
            _promptText = CreateText("Prompt", _canvas.transform, 26, UnityEngine.TextAnchor.MiddleCenter);
            var pr = _promptText.rectTransform;
            pr.anchorMin = new UnityEngine.Vector2(0.5f, 1f);
            pr.anchorMax = new UnityEngine.Vector2(0.5f, 1f);
            pr.pivot = new UnityEngine.Vector2(0.5f, 1f);
            pr.anchoredPosition = new UnityEngine.Vector2(0f, -28f);
            pr.sizeDelta = new UnityEngine.Vector2(900f, 36f);

            _toastText = CreateText("Toast", _canvas.transform, 22, UnityEngine.TextAnchor.MiddleCenter);
            var tr = _toastText.rectTransform;
            tr.anchorMin = new UnityEngine.Vector2(0.5f, 1f);
            tr.anchorMax = new UnityEngine.Vector2(0.5f, 1f);
            tr.pivot = new UnityEngine.Vector2(0.5f, 1f);
            tr.anchoredPosition = new UnityEngine.Vector2(0f, -72f);
            tr.sizeDelta = new UnityEngine.Vector2(900f, 32f);
            _toastText.color = new UnityEngine.Color(0.95f, 0.85f, 0.6f);
            _toastText.gameObject.SetActive(false);
        }

        private void BuildPanel()
        {
            _panel = NewRect("DialoguePanel", _canvas.transform);
            var image = _panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new UnityEngine.Color(0.045f, 0.05f, 0.07f, 0.94f);
            _panel.anchorMin = new UnityEngine.Vector2(0.5f, 0f);
            _panel.anchorMax = new UnityEngine.Vector2(0.5f, 0f);
            _panel.pivot = new UnityEngine.Vector2(0.5f, 0f);
            _panel.anchoredPosition = new UnityEngine.Vector2(0f, 46f);
            _panel.sizeDelta = new UnityEngine.Vector2(1240f, 360f);

            _nameText = CreateText("Speaker", _panel, 26, UnityEngine.TextAnchor.MiddleLeft);
            _nameText.color = new UnityEngine.Color(0.91f, 0.82f, 0.64f);
            Place(_nameText.rectTransform, new UnityEngine.Vector2(36f, -18f), new UnityEngine.Vector2(760f, 34f));

            _bodyText = CreateText("Body", _panel, 24, UnityEngine.TextAnchor.UpperLeft);
            _bodyText.color = new UnityEngine.Color(0.92f, 0.91f, 0.86f);
            Place(_bodyText.rectTransform, new UnityEngine.Vector2(36f, -58f), new UnityEngine.Vector2(1168f, 110f));

            _choiceRoot = NewRect("Choices", _panel);
            Place(_choiceRoot, new UnityEngine.Vector2(36f, -176f), new UnityEngine.Vector2(1168f, 160f));

            _hintText = CreateText("Hint", _panel, 18, UnityEngine.TextAnchor.MiddleRight);
            _hintText.color = new UnityEngine.Color(0.55f, 0.55f, 0.5f);
            var hr = _hintText.rectTransform;
            hr.anchorMin = new UnityEngine.Vector2(1f, 0f);
            hr.anchorMax = new UnityEngine.Vector2(1f, 0f);
            hr.pivot = new UnityEngine.Vector2(1f, 0f);
            hr.anchoredPosition = new UnityEngine.Vector2(-24f, 10f);
            hr.sizeDelta = new UnityEngine.Vector2(420f, 24f);
        }

        private UnityEngine.UI.Button CreateButton(string name, string text)
        {
            var rect = NewRect(name, _choiceRoot);
            rect.anchorMin = new UnityEngine.Vector2(0f, 1f);
            rect.anchorMax = new UnityEngine.Vector2(0f, 1f);
            rect.pivot = new UnityEngine.Vector2(0f, 1f);
            rect.anchoredPosition = new UnityEngine.Vector2(0f, -_choiceButtons.Count * 36f);
            rect.sizeDelta = new UnityEngine.Vector2(1080f, 32f);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new UnityEngine.Color(0.12f, 0.14f, 0.18f, 0.92f);

            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;

            var label = CreateText("Label", rect, 22, UnityEngine.TextAnchor.MiddleLeft);
            label.text = text;
            label.color = new UnityEngine.Color(0.86f, 0.88f, 0.9f);
            label.rectTransform.anchorMin = UnityEngine.Vector2.zero;
            label.rectTransform.anchorMax = UnityEngine.Vector2.one;
            label.rectTransform.offsetMin = new UnityEngine.Vector2(14f, 0f);
            label.rectTransform.offsetMax = new UnityEngine.Vector2(-14f, 0f);
            return button;
        }

        private UnityEngine.UI.Text CreateText(string name, UnityEngine.Transform parent, int size,
            UnityEngine.TextAnchor anchor)
        {
            var rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font = _font;
            text.fontSize = size;
            text.alignment = anchor;
            text.horizontalOverflow = UnityEngine.HorizontalWrapMode.Wrap;
            text.verticalOverflow = UnityEngine.VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(UnityEngine.RectTransform rect, UnityEngine.Vector2 position,
            UnityEngine.Vector2 size)
        {
            rect.anchorMin = new UnityEngine.Vector2(0f, 1f);
            rect.anchorMax = new UnityEngine.Vector2(0f, 1f);
            rect.pivot = new UnityEngine.Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static UnityEngine.RectTransform NewRect(string name, UnityEngine.Transform parent)
        {
            var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform));
            go.transform.SetParent(parent, false);
            return (UnityEngine.RectTransform)go.transform;
        }

        private static UnityEngine.Font ResolveFont()
        {
            var font = UnityEngine.Font.CreateDynamicFontFromOSFont(
                new string[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
            if (font != null) return font;
            return UnityEngine.Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
        }

        private void StopCoroutineSafe(ref UnityEngine.Coroutine routine)
        {
            if (routine == null) return;
            StopCoroutine(routine);
            routine = null;
        }
    }
}
