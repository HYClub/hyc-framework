// =============================================================================
//  HYCSimple · Dialogue 示例 · HYC UI Dialog System
//  继承 HYC.Framework.UI.BaseDialogSystem<T>，用 IComponentBinder 绑定视图。
//  不使用 Addressables prefab：由 HYCSimpleDialogueDemo 建 Canvas，再通过
//  AbsUISystem.Open(Type, parent, view, args) 以 Embedded 方式打开。
//
//  输入：演示场景由 MonoBehaviour 驱动 UpdateFromDemo()（不用 System 的 OnUpdate，
//  这样示例即使没有 PlayerLoop 也能跑）；按钮点击走 UnityEvent。
// =============================================================================

namespace HYC.Simple
{
    [Unity.Entities.DisableAutoCreation]
    public partial class HYCSimpleDialogueDialogSystem
        : HYC.Framework.UI.BaseDialogSystem<HYCSimpleDialogueBinder>
    {
        public override string PrefabKey => null;

        private HYC.Framework.Dialogue.DialogueSession _session;
        private bool _showing;
        private bool _ended;
        private int _openedFrame = -1;
        private float _toastUntil;
        private bool _typing;
        private string _fullText = "";
        private int _shownChars;
        private float _nextCharTime;

        public bool IsShowing => _showing;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            var b = Binder;
            if (b == null || b.Panel == null) return;
            b.Panel.SetActive(false);
            if (b.Prompt != null) b.Prompt.text = "";
            if (b.Toast != null) b.Toast.gameObject.SetActive(false);
            if (b.Continue != null)
            {
                b.Continue.onClick.RemoveAllListeners();
                b.Continue.onClick.AddListener(Advance);
            }
        }

        public void Attach(HYC.Framework.Dialogue.DialogueSession session)
        {
            Unsubscribe();
            _session = session;
            _showing = session != null;
            _ended = false;
            _openedFrame = UnityEngine.Time.frameCount;

            var b = Binder;
            if (b == null || b.Panel == null) return;
            b.Panel.SetActive(_showing);
            if (b.Prompt != null) b.Prompt.text = "";
            if (b.Toast != null) b.Toast.gameObject.SetActive(false);
            if (!_showing) return;

            _session.OnLine += OnLine;
            _session.OnChoices += OnChoices;
            _session.OnEnd += OnEnd;
            RenderCurrent();
        }

        public void SetPrompt(string text)
        {
            var b = Binder;
            if (b == null || b.Prompt == null) return;
            b.Prompt.text = text ?? "";
            b.Prompt.gameObject.SetActive(!_showing && !string.IsNullOrEmpty(b.Prompt.text));
        }

        public void ShowToast(string text)
        {
            var b = Binder;
            if (b == null || b.Toast == null) return;
            b.Toast.text = text ?? "";
            b.Toast.gameObject.SetActive(!string.IsNullOrEmpty(text));
            _toastUntil = UnityEngine.Time.realtimeSinceStartup + 2.5f;
        }

        public void UpdateFromDemo()
        {
            var b = Binder;
            if (b == null) return;

            if (_toastUntil > 0f && UnityEngine.Time.realtimeSinceStartup > _toastUntil)
            {
                _toastUntil = 0f;
                if (b.Toast != null) b.Toast.gameObject.SetActive(false);
            }

            if (!_showing) return;
            if (UnityEngine.Time.frameCount <= _openedFrame) return;

            TickTypewriter();
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            if (_ended)
            {
                if (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame)
                    ClosePanel();
                return;
            }

            if (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame)
                Advance();

            if (_session == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) ChooseAt(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) ChooseAt(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) ChooseAt(2);
            else if (keyboard.digit4Key.wasPressedThisFrame) ChooseAt(3);
        }

        public void Advance()
        {
            if (_typing)
            {
                CompleteTyping();
                return;
            }
            if (_ended)
            {
                ClosePanel();
                return;
            }
            if (_session != null && _session.IsWaiting)
                _session.Advance();
        }

        private void TickTypewriter()
        {
            if (!_typing) return;
            var b = Binder;
            if (b == null || b.Body == null) { _typing = false; return; }
            if (UnityEngine.Time.unscaledTime < _nextCharTime) return;
            _nextCharTime = UnityEngine.Time.unscaledTime + 0.018f;
            _shownChars = UnityEngine.Mathf.Min(_fullText.Length, _shownChars + 2);
            b.Body.text = _fullText.Substring(0, _shownChars);
            if (_shownChars >= _fullText.Length) _typing = false;
        }

        private void CompleteTyping()
        {
            _typing = false;
            var b = Binder;
            if (b != null && b.Body != null) b.Body.text = _fullText;
        }

        public void Choose(string choiceId)
        {
            if (_session != null) _session.Choose(choiceId);
        }

        private void ChooseAt(int index)
        {
            if (_session == null) return;
            var choices = _session.CurrentChoices;
            if (choices == null || index < 0 || index >= choices.Count) return;
            Choose(choices[index].choiceId);
        }

        private void RenderCurrent()
        {
            if (_session == null) return;
            if (_session.CurrentLine != null)
            {
                OnLine(_session.CurrentLine);
                return;
            }
            if (_session.CurrentChoices != null)
            {
                OnChoices(_session.CurrentChoices);
                return;
            }
        }

        private void OnLine(HYC.Framework.Dialogue.DialogueLine line)
        {
            var b = Binder;
            if (b == null) return;
            b.Panel.SetActive(true);
            _showing = true;
            if (b.Speaker != null) b.Speaker.text = line.speakerName;
            _fullText = line.text ?? "";
            _shownChars = 0;
            _typing = !string.IsNullOrEmpty(_fullText);
            _nextCharTime = 0f;
            if (b.Body != null) b.Body.text = "";
            if (!string.IsNullOrEmpty(line.voice))
                HYC.Framework.Audio.Audio.Play(line.voice, HYC.Framework.Audio.AudioChannelId.Voice);
            if (b.Hint != null) b.Hint.text = "E / 空格 / 回车：继续";
            if (b.Continue != null) b.Continue.gameObject.SetActive(true);
            ClearChoices();
        }

        private void OnChoices(System.Collections.Generic.IReadOnlyList<HYC.Framework.Dialogue.DialogueChoiceView> choices)
        {
            var b = Binder;
            if (b == null) return;
            b.Panel.SetActive(true);
            _showing = true;
            _typing = false;
            if (b.Body != null) b.Body.text = "选择：";
            if (b.Hint != null) b.Hint.text = "1-4 / 点击选择";
            if (b.Continue != null) b.Continue.gameObject.SetActive(false);
            ClearChoices();
            if (b.ChoiceRoot == null || choices == null) return;
            for (var i = 0; i < choices.Count && i < 4; i++)
            {
                var choice = choices[i];
                var index = i;
                var go = new UnityEngine.GameObject("Choice_" + i,
                    typeof(UnityEngine.RectTransform), typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.Button));
                var rt = go.GetComponent<UnityEngine.RectTransform>();
                rt.SetParent(b.ChoiceRoot, false);
                rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
                rt.anchorMax = new UnityEngine.Vector2(1f, 1f);
                rt.pivot = new UnityEngine.Vector2(0f, 1f);
                rt.sizeDelta = new UnityEngine.Vector2(0f, 30f);
                rt.anchoredPosition = new UnityEngine.Vector2(0f, -i * 34f);
                var image = go.GetComponent<UnityEngine.UI.Image>();
                image.color = new UnityEngine.Color(0.12f, 0.15f, 0.20f, 0.98f);
                var button = go.GetComponent<UnityEngine.UI.Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() => ChooseAt(index));

                var labelGo = new UnityEngine.GameObject("Label", typeof(UnityEngine.RectTransform),
                    typeof(UnityEngine.UI.Text));
                var labelRt = labelGo.GetComponent<UnityEngine.RectTransform>();
                labelRt.SetParent(rt, false);
                labelRt.anchorMin = UnityEngine.Vector2.zero;
                labelRt.anchorMax = UnityEngine.Vector2.one;
                labelRt.offsetMin = new UnityEngine.Vector2(12f, 0f);
                labelRt.offsetMax = new UnityEngine.Vector2(-12f, 0f);
                var label = labelGo.GetComponent<UnityEngine.UI.Text>();
                label.font = b.Body != null ? b.Body.font : null;
                label.fontSize = 17;
                label.color = new UnityEngine.Color(0.82f, 0.86f, 0.92f);
                label.alignment = UnityEngine.TextAnchor.MiddleLeft;
                label.raycastTarget = false;
                label.text = (i + 1) + ". " + choice.text;
            }
        }

        private void OnEnd(HYC.Framework.Dialogue.DialogueResult result)
        {
            var b = Binder;
            if (b == null) return;
            _ended = true;
            _showing = true;
            _typing = false;
            b.Panel.SetActive(true);
            if (b.Body != null) b.Body.text = "对话结束 · " + (result != null ? result.resultTag : "end");
            if (b.Hint != null) b.Hint.text = "E / 空格：关闭";
            if (b.Continue != null) b.Continue.gameObject.SetActive(false);
            ClearChoices();
            HYC.Framework.Dialogue.DialogueSaveService.Save(
                (_session != null ? _session.Context as HYC.Framework.Dialogue.DialogueContext : null)?.Data);
        }

        public virtual void ClosePanel()
        {
            _showing = false;
            _ended = false;
            _session = null;
            var b = Binder;
            if (b == null) return;
            if (b.Panel != null) b.Panel.SetActive(false);
            ClearChoices();
        }

        private void ClearChoices()
        {
            var b = Binder;
            if (b == null || b.ChoiceRoot == null) return;
            for (var i = b.ChoiceRoot.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(b.ChoiceRoot.GetChild(i).gameObject);
        }

        private void Unsubscribe()
        {
            if (_session == null) return;
            _session.OnLine -= OnLine;
            _session.OnChoices -= OnChoices;
            _session.OnEnd -= OnEnd;
        }

        public override void OnViewClose()
        {
            Unsubscribe();
            _session = null;
            _showing = false;
            _ended = false;
            base.OnViewClose();
        }
    }
}






