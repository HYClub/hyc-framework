// =============================================================================
//  HYCSimple · Examples · SceneContent 窗口
//
//  点「加载」= 调 SceneContentLoader.LoadByKey(业务key, spawner)，把 blob 里的每条内容
//  交给 spawner：本例按类型 id 生成彩色方块（看得见），并把 payload JSON 打回表格。
//
//  ⚠️ payload 的 NativeArray<byte> **只在 Spawn 调用期内有效**（Loader 用 Allocator.Temp
//     并在 finally Dispose）；要留存必须当场复制成 string —— 这就是 spawner 里先转 UTF8 的原因。
// =============================================================================

namespace HYC.Simple.Examples.SceneContent
{
    /// <summary>记录一次 spawn 的详情（供表格展示）。</summary>
    public sealed class HySpawnRecord
    {
        public int TypeId;
        public string Position;
        public string Payload;
    }

    /// <summary>例子用的 spawner：把内容物生成成方块，并记录详情。</summary>
    public sealed class HySceneSpawner : HYC.Framework.SceneContent.ISceneContentSpawner
    {
        public readonly System.Collections.Generic.List<HySpawnRecord> Records =
            new System.Collections.Generic.List<HySpawnRecord>();
        public readonly System.Collections.Generic.List<UnityEngine.GameObject> Spawned =
            new System.Collections.Generic.List<UnityEngine.GameObject>();

        public void Spawn(int contentTypeId, Unity.Mathematics.float3 position, Unity.Mathematics.quaternion rotation,
            Unity.Mathematics.float3 scale, Unity.Collections.NativeArray<byte> payload)
        {
            var json = payload.Length > 0
                ? System.Text.Encoding.UTF8.GetString(payload.ToArray())
                : "";

            Records.Add(new HySpawnRecord
            {
                TypeId = contentTypeId,
                Position = position.x.ToString("0.##") + ", " + position.y.ToString("0.##") + ", " + position.z.ToString("0.##"),
                Payload = json,
            });

            // 生成一个看得见的方块（零美术：内置 Primitive + 改材质色）
            var go = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
            go.name = "SceneContent_" + contentTypeId + "_" + Records.Count;
            go.transform.position = new UnityEngine.Vector3(position.x, position.y, position.z);
            go.transform.rotation = new UnityEngine.Quaternion(rotation.value.x, rotation.value.y,
                rotation.value.z, rotation.value.w);
            go.transform.localScale = UnityEngine.Vector3.one * 0.8f;
            var renderer = go.GetComponent<UnityEngine.MeshRenderer>();
            if (renderer != null)
            {
                renderer.material.color = new UnityEngine.Color(0.85f, 0.70f, 0.35f);
            }
            Spawned.Add(go);
        }

        public void Clear()
        {
            for (var i = 0; i < Spawned.Count; i++)
            {
                if (Spawned[i] != null) UnityEngine.Object.Destroy(Spawned[i]);
            }
            Spawned.Clear();
            Records.Clear();
        }
    }

    /// <summary>SceneContent 窗口的绑定。</summary>
    public sealed class HySceneContentBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.UI.Text Path;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button Load;
        public UnityEngine.UI.Button Clear;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Title = FindText(root, "Header/Title");
            Subtitle = FindText(root, "Header/Subtitle");
            Status = FindText(root, "Status");
            Path = FindText(root, "Path");
            Rows = Find(root, "Table/Rows") == null ? null : Find(root, "Table/Rows").transform;
            Footer = FindText(root, "Footer");
            Hint = FindText(root, "Hint");
            Load = FindButton(root, "Actions/Load");
            Clear = FindButton(root, "Actions/Clear");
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

    /// <summary>SceneContent 加载窗口。</summary>
    public sealed partial class HySceneContentWindow : HYC.Framework.UI.BaseWindowSystem<HySceneContentBinder>
    {
        /// <summary>业务 key（导出时显式传的 alias）；运行期绝不手抄资产 GUID。</summary>
        public const string LevelKey = "hy/level-demo";

        private const float RowHeight = 52f;

        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _rowViews =
            new System.Collections.Generic.List<UnityEngine.GameObject>();
        private readonly HySceneSpawner _spawner = new HySceneSpawner();
        private bool _loaded;
        private string _lastResult = "—";

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            Refresh();
        }

        public override void OnViewClose()
        {
            _spawner.Clear();
            base.OnViewClose();
            _rowViews.Clear();
        }

        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private void Load()
        {
            _spawner.Clear();
            _loaded = HYC.Framework.SceneContent.SceneContentLoader.LoadByKey(
                LevelKey, _spawner, HYC.Framework.SceneContent.SceneContentSide.Client);
            _lastResult = _loaded
                ? "LoadByKey 成功：生成 " + _spawner.Records.Count + " 条"
                : "LoadByKey 失败（看 Console 的 HYC/SCENE-00x 诊断；多半是没导出过）";
            Refresh();
        }

        private void Clear()
        {
            _spawner.Clear();
            _lastResult = "已清空生成物";
            Refresh();
        }

        private void Refresh()
        {
            if (View == null) return;

            if (Binder.Title != null) Binder.Title.text = "场景内容物 · 导出数据 → 运行期按业务 key 加载";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "关卡 prefab（挂标记组件）→ SceneContentExporter.Export(prefab, \"hy/level-demo\") → StreamingAssets/SceneContent/<guid>.blob + index.json → SceneContentLoader.LoadByKey";
            }
            if (Binder.Status != null)
            {
                Binder.Status.text = "业务 key：" + LevelKey + "　　状态：" + _lastResult;
                Binder.Status.color = _loaded
                    ? new UnityEngine.Color(0.62f, 0.82f, 0.62f)
                    : new UnityEngine.Color(0.92f, 0.74f, 0.42f);
            }
            if (Binder.Path != null)
            {
                Binder.Path.text = "落盘：Assets/StreamingAssets/SceneContent/*.blob + index.json（服务端 JSON 走 Exports/Server，不进客户端包体）";
            }

            RebuildRows();

            if (Binder.Footer != null)
            {
                Binder.Footer.text = "身份规则：运行期只用业务 key（配置 id / Addressables 地址 / 资产名）经 index.json 换成 GUID；"
                    + "不要在代码里硬编码 GUID（重建 prefab 会换 GUID）。payload 只在 Spawn 调用期内有效，要留存请当场复制。";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "1 / 点「加载」把 blob 里的内容物生成出来　·　2 / 点「清空」删掉生成物　·　R 重新加载　·　A / D 切例子　·　Esc 回总览";
            }
        }

        private void RebuildRows()
        {
            for (var i = 0; i < _rowViews.Count; i++)
            {
                if (_rowViews[i] != null) UnityEngine.Object.Destroy(_rowViews[i]);
            }
            _rowViews.Clear();
            if (Binder.Rows == null) return;

            AddRow(-1, "#", "typeId", "坐标", "payload", true);
            for (var i = 0; i < _spawner.Records.Count; i++)
            {
                var r = _spawner.Records[i];
                AddRow(i, (i + 1).ToString(), r.TypeId.ToString(), r.Position, r.Payload, false);
            }
            if (_spawner.Records.Count == 0)
            {
                AddRow(0, "—", "—", "—", _loaded ? "（blob 里没有内容物）" : "点「加载」或先跑 tools/25-audit.ps1 导出", false);
            }
        }

        private void AddRow(int index, string id, string typeId, string pos, string payload, bool isHeader)
        {
            var y = (index + 1) * RowHeight;
            var go = new UnityEngine.GameObject(isHeader ? "Header" : "Row" + index,
                typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(Binder.Rows, false);
            rt.anchorMin = new UnityEngine.Vector2(0f, 1f);
            rt.anchorMax = new UnityEngine.Vector2(0f, 1f);
            rt.pivot = new UnityEngine.Vector2(0f, 1f);
            rt.sizeDelta = new UnityEngine.Vector2(1180f, RowHeight - 6f);
            rt.anchoredPosition = new UnityEngine.Vector2(0f, -y);

            if (!isHeader)
            {
                var stripe = go.AddComponent<UnityEngine.UI.Image>();
                stripe.color = index % 2 == 0
                    ? new UnityEngine.Color(0.10f, 0.12f, 0.15f, 0.85f)
                    : new UnityEngine.Color(0.08f, 0.09f, 0.12f, 0.85f);
                stripe.raycastTarget = false;
            }

            var head = new UnityEngine.Color(0.55f, 0.72f, 0.95f);
            var body = new UnityEngine.Color(0.82f, 0.86f, 0.92f);
            var color = isHeader ? head : body;
            var size = isHeader ? 15 : 17;

            Cell(go.transform, "Id", 10f, 50f, id, size, color);
            Cell(go.transform, "Type", 70f, 110f, typeId, size, color);
            Cell(go.transform, "Pos", 190f, 220f, pos, size, color);
            Cell(go.transform, "Payload", 420f, 740f, payload, size,
                isHeader ? head : new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            _rowViews.Add(go);
        }

        private static UnityEngine.UI.Text Cell(UnityEngine.Transform parent, string name, float x, float w,
            string value, int size, UnityEngine.Color color)
        {
            return HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, w, RowHeight - 6f, value, size, color,
                UnityEngine.TextAnchor.MiddleLeft);
        }

        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 26f, 1400f, 46f,
                "场景内容物 · 导出数据 → 运行期加载", 32, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 80f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 116f, 1700f, 26f, "", 16,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Path", 82f, 146f, 1700f, 24f, "", 14,
                new UnityEngine.Color(0.55f, 0.60f, 0.68f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 186f, 1240f, 380f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 194f, 1220f, 360f);

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Load", 80f, 590f, 190f, 50f, "加载 (1)", Load);
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Clear", 280f, 590f, 190f, 50f, "清空 (2)", Clear);

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 664f, 1700f, 90f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1700f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }

        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) Load();
            else if (keyboard.digit2Key.wasPressedThisFrame) Clear();
            else if (keyboard.rKey.wasPressedThisFrame) Load();
        }
    }
}
