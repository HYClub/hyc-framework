// =============================================================================
//  HYCSimple · Examples · 运行时设置窗口
//
//  三件事：读默认值（FrameworkSettings.Instance）、改值并**立即应用**、用 SaveManager 持久化玩家选择。
//
//  ⚠️ 别指望直接改 FrameworkSettings 资产就能持久化：出包后 Resources 里的资产是只读的，
//     玩家的选择必须自己存（本例用 SaveManager 存一份 HyPlayerSettings DTO）。
// =============================================================================

namespace HYC.Simple.Examples.Settings
{
    /// <summary>设置窗口的绑定。</summary>
    public sealed class HySettingsBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.UI.Text Defaults;
        public UnityEngine.UI.Text Current;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button Fps30;
        public UnityEngine.UI.Button Fps60;
        public UnityEngine.UI.Button Fps144;
        public UnityEngine.UI.Button VSync;
        public UnityEngine.UI.Button Mute;
        public UnityEngine.UI.Button Language;
        public UnityEngine.UI.Button Save;
        public UnityEngine.UI.Button Load;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Title = FindText(root, "Header/Title");
            Subtitle = FindText(root, "Header/Subtitle");
            Status = FindText(root, "Status");
            Defaults = FindText(root, "Defaults");
            Current = FindText(root, "Current");
            Footer = FindText(root, "Footer");
            Hint = FindText(root, "Hint");
            Fps30 = FindButton(root, "Actions/Fps30");
            Fps60 = FindButton(root, "Actions/Fps60");
            Fps144 = FindButton(root, "Actions/Fps144");
            VSync = FindButton(root, "Actions/VSync");
            Mute = FindButton(root, "Actions/Mute");
            Language = FindButton(root, "Actions/Language");
            Save = FindButton(root, "Actions/Save");
            Load = FindButton(root, "Actions/Load");
        }

        private static UnityEngine.GameObject Find(UnityEngine.GameObject root, string path)
        {
            var t = root.transform.Find(path);
            return t != null ? t.gameObject : null;
        }

        private static UnityEngine.UI.Text FindText(UnityEngine.GameObject root, string path)
            => Find(root, path) == null ? null : Find(root, path).GetComponent<UnityEngine.UI.Text>();

        private static UnityEngine.UI.Button FindButton(UnityEngine.GameObject root, string path)
            => Find(root, path) == null ? null : Find(root, path).GetComponent<UnityEngine.UI.Button>();
    }

    /// <summary>运行时设置窗口。</summary>
    public sealed partial class HySettingsWindow : HYC.Framework.UI.BaseWindowSystem<HySettingsBinder>
    {
        private HyPlayerSettings _player;
        private string _lastEvent = "—";

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            _player = HYC.Framework.Save.SaveManager.GetOrCreate<HyPlayerSettings>();
            Refresh();
        }

        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private static HYC.Framework.Runtime.FrameworkSettings Defaults
            => HYC.Framework.Runtime.FrameworkSettings.Instance;

        private void Apply()
        {
            UnityEngine.Application.targetFrameRate = _player.targetFramerate;
            UnityEngine.QualitySettings.vSyncCount = _player.vSync ? 1 : 0;
            UnityEngine.AudioListener.volume = _player.muted ? 0f : 1f;
            HYC.Framework.Loc.LocalizationManager.SelectedLanguage = _player.language;
            _lastEvent = "已应用：fps=" + _player.targetFramerate + " vSync=" + _player.vSync
                + " muted=" + _player.muted + " lang=" + _player.language;
        }

        private void Refresh()
        {
            if (View == null) return;
            if (_player == null) _player = new HyPlayerSettings();

            if (Binder.Title != null) Binder.Title.text = "运行时设置 · FrameworkSettings + 玩家选择持久化";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "FrameworkSettings.Instance（Resources 资产 / 代码默认）→ 应用到 Application.targetFrameRate / QualitySettings.vSyncCount / AudioListener.volume → SaveManager 存玩家选择";
            }
            if (Binder.Defaults != null)
            {
                Binder.Defaults.text = "默认值：defaultLanguage=" + Defaults.defaultLanguage
                    + "　targetFramerate=" + Defaults.targetFramerate
                    + "　vSync=" + Defaults.vSync
                    + "　audioMuted=" + Defaults.audioMuted;
            }
            if (Binder.Current != null)
            {
                Binder.Current.text = "玩家选择：fps=" + _player.targetFramerate
                    + "　vSync=" + _player.vSync
                    + "　muted=" + _player.muted
                    + "　language=" + _player.language
                    + "　（已保存=" + HYC.Framework.Save.SaveManager.Has<HyPlayerSettings>() + "）";
            }
            if (Binder.Status != null) Binder.Status.text = "最近操作：" + _lastEvent;
            if (Binder.Footer != null)
            {
                Binder.Footer.text = "⚠ 两个「设置」不要混：HYC Settings 编辑器窗口在 Editor 程序集（运行时不存在，用于配框架自身）；"
                    + "游戏内设置请读 FrameworkSettings.Instance 的默认值，再自己存玩家选择（出包后 Resources 资产只读）。";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "1/2/3 帧率 30/60/144　·　V 垂直同步　·　M 静音　·　L 切中/英　·　S 保存　·　O 读取　·　A / D 切例子　·　Esc 回总览";
            }
        }

        private void SavePlayer()
        {
            HYC.Framework.Save.SaveManager.Save(_player);
            _lastEvent = "玩家设置已保存";
            Refresh();
        }

        private void LoadPlayer()
        {
            _player = HYC.Framework.Save.SaveManager.GetOrCreate<HyPlayerSettings>();
            _lastEvent = "玩家设置已读取" + (HYC.Framework.Save.SaveManager.Has<HyPlayerSettings>() ? "" : "（无存档，用默认）");
            Apply();
            Refresh();
        }

        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 34f, 1400f, 46f,
                "运行时设置 · 默认值 + 玩家选择", 32, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 88f, 1700f, 26f, "", 15,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Defaults", 82f, 132f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.55f, 0.72f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Current", 82f, 164f, 1700f, 26f, "", 17,
                new UnityEngine.Color(0.95f, 0.87f, 0.60f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 196f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Fps30", 80f, 252f, 160f, 48f, "帧率 30 (1)",
                () => { _player.targetFramerate = 30; Apply(); Refresh(); });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Fps60", 250f, 252f, 160f, 48f, "帧率 60 (2)",
                () => { _player.targetFramerate = 60; Apply(); Refresh(); });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Fps144", 420f, 252f, 160f, 48f, "帧率 144 (3)",
                () => { _player.targetFramerate = 144; Apply(); Refresh(); });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/VSync", 590f, 252f, 160f, 48f, "垂直同步 (V)",
                () => { _player.vSync = !_player.vSync; Apply(); Refresh(); });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Mute", 760f, 252f, 160f, 48f, "静音 (M)",
                () => { _player.muted = !_player.muted; Apply(); Refresh(); });
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Language", 930f, 252f, 160f, 48f, "中 / 英 (L)",
                () => { _player.language = _player.language == "cn" ? "en" : "cn"; Apply(); Refresh(); });

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Save", 80f, 330f, 180f, 48f, "保存玩家设置 (S)", SavePlayer);
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Load", 270f, 330f, 180f, 48f, "读取玩家设置 (O)", LoadPlayer);

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 420f, 1700f, 80f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1700f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }

        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) { _player.targetFramerate = 30; Apply(); Refresh(); }
            else if (keyboard.digit2Key.wasPressedThisFrame) { _player.targetFramerate = 60; Apply(); Refresh(); }
            else if (keyboard.digit3Key.wasPressedThisFrame) { _player.targetFramerate = 144; Apply(); Refresh(); }
            else if (keyboard.vKey.wasPressedThisFrame) { _player.vSync = !_player.vSync; Apply(); Refresh(); }
            else if (keyboard.mKey.wasPressedThisFrame) { _player.muted = !_player.muted; Apply(); Refresh(); }
            else if (keyboard.lKey.wasPressedThisFrame) { _player.language = _player.language == "cn" ? "en" : "cn"; Apply(); Refresh(); }
            else if (keyboard.sKey.wasPressedThisFrame) SavePlayer();
            else if (keyboard.oKey.wasPressedThisFrame) LoadPlayer();
        }
    }
}
