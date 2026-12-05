// =============================================================================
//  HYCSimple · Examples · 存档窗口
//
//  点几下就能看清「类型即键」：保存 = 把一个 HySaveDemoData 写进 .dat；
//  读取 = 按类型读回；删除 = 主档 + .bak/.tmp/.corrupt_* 一起清。
//
//  ⚠️ Get 每次都读盘（无内存缓存）；主档坏了会自动回退 .bak；两份都不能用返回 default。
// =============================================================================

namespace HYC.Simple.Examples.Save
{
    /// <summary>存档窗口的绑定。</summary>
    public sealed class HySaveBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.UI.Text Path;
        public UnityEngine.UI.Text Value;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button Save;
        public UnityEngine.UI.Button Load;
        public UnityEngine.UI.Button Delete;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Title = FindText(root, "Header/Title");
            Subtitle = FindText(root, "Header/Subtitle");
            Status = FindText(root, "Status");
            Path = FindText(root, "Path");
            Value = FindText(root, "Value");
            Footer = FindText(root, "Footer");
            Hint = FindText(root, "Hint");
            Save = FindButton(root, "Actions/Save");
            Load = FindButton(root, "Actions/Load");
            Delete = FindButton(root, "Actions/Delete");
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

    /// <summary>存档窗口。</summary>
    public sealed partial class HySaveWindow : HYC.Framework.UI.BaseWindowSystem<HySaveBinder>
    {
        private int _draftLevel = 1;
        private string _lastEvent = "—";

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            // 默认配置即可；要换目录就 SaveManager.Init(new SaveOptions { RootPath = ... })
            HYC.Framework.Save.SaveManager.Init();
            Refresh();
        }

        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private static string SavePath()
        {
            var root = HYC.Framework.Save.SaveManager.Options.RootPath;
            var name = typeof(HySaveDemoData).FullName ?? typeof(HySaveDemoData).Name;
            foreach (var c in System.IO.Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return System.IO.Path.Combine(root, name + ".dat");
        }

        private void Refresh()
        {
            if (View == null) return;

            var has = HYC.Framework.Save.SaveManager.Has<HySaveDemoData>();
            var data = HYC.Framework.Save.SaveManager.Get<HySaveDemoData>();

            if (Binder.Title != null) Binder.Title.text = "存档 · 类型即键";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "SaveManager.Save<T> / Get<T> / GetOrCreate<T> / Has<T> / Delete<T>（信封含 formatVersion + typeKey + timestamp + payload）";
            }
            if (Binder.Status != null)
            {
                Binder.Status.text = "Has<HySaveDemoData>() = " + has
                    + "　　FormatVersion = " + HYC.Framework.Save.SaveManager.FormatVersion
                    + "　　最近操作：" + _lastEvent;
                Binder.Status.color = has
                    ? new UnityEngine.Color(0.62f, 0.82f, 0.62f)
                    : new UnityEngine.Color(0.92f, 0.74f, 0.42f);
            }
            if (Binder.Path != null)
            {
                Binder.Path.text = "落盘位置：" + SavePath();
            }
            if (Binder.Value != null)
            {
                Binder.Value.text = data == null
                    ? "读回结果：default（没有存档 / 两份都坏了）"
                    : "读回结果：level=" + data.level + "　playerName=" + data.playerName
                      + "　items=[" + string.Join(",", data.items) + "]"
                      + "　　待保存草稿 level=" + _draftLevel;
            }
            if (Binder.Footer != null)
            {
                Binder.Footer.text = "原子写：先写 .tmp 再 File.Replace(tmp, path, .bak)；"
                    + "坏档不覆盖：解析失败会把原档改名 .corrupt_yyyyMMddHHmmss 后回退 .bak/返回 default；"
                    + "没有版本迁移接口——类型改名/换命名空间等于换了存档键。";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "1 保存(level+1)　·　2 读取　·　3 删除　·　R 刷新　·　A / D 切例子　·　Esc 回总览";
            }
        }

        private void Save()
        {
            var data = HYC.Framework.Save.SaveManager.GetOrCreate<HySaveDemoData>();
            data.level = _draftLevel;
            data.items.Add(_draftLevel * 10);
            HYC.Framework.Save.SaveManager.Save(data);
            _lastEvent = "已保存 level=" + _draftLevel;
            _draftLevel += 1;
            Refresh();
        }

        private void Load()
        {
            var data = HYC.Framework.Save.SaveManager.Get<HySaveDemoData>();
            _lastEvent = data == null ? "读取：没有存档" : "已读取 level=" + data.level;
            Refresh();
        }

        private void Delete()
        {
            HYC.Framework.Save.SaveManager.Delete<HySaveDemoData>();
            _lastEvent = "已删除（主档 + .bak/.tmp/.corrupt_*）";
            Refresh();
        }

        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) Save();
            else if (keyboard.digit2Key.wasPressedThisFrame) Load();
            else if (keyboard.digit3Key.wasPressedThisFrame) Delete();
            else if (keyboard.rKey.wasPressedThisFrame) Refresh();
        }

        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 40f, 1200f, 48f,
                "存档 · 类型即键", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 96f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 136f, 1700f, 28f, "", 17,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Path", 82f, 176f, 1700f, 26f, "", 15,
                new UnityEngine.Color(0.55f, 0.60f, 0.68f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Value", 82f, 216f, 1700f, 26f, "", 17,
                new UnityEngine.Color(0.95f, 0.87f, 0.60f));

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Save", 80f, 280f, 200f, 52f, "保存 (1)", Save);
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Load", 300f, 280f, 200f, 52f, "读取 (2)", Load);
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Delete", 520f, 280f, 200f, 52f, "删除 (3)", Delete);

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 380f, 1700f, 90f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1700f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }
    }
}
