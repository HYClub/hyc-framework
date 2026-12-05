// =============================================================================
//  HYCSimple · Examples · 属性窗口
//
//  一屏看懂属性袋：每个 key 的类型 / 当前值 / FNV-1a 哈希，
//  并能现场「加血 / 扣血 / 改移速 / 重置」——证明 Set 走的是同一个 buffer。
//
//  ⚠️ 运行时 Set **不钳制**：把 HP 打到负数也会如实写回去（袋即运行时真相，
//     min/max 只用于 UI 显示/校验）。这一点在底栏明确写出来，避免误以为框架在偷偷 clamp。
// =============================================================================

namespace HYC.Simple.Examples
{
    /// <summary>属性窗口的绑定。</summary>
    public sealed class HyAttrBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.UI.Text Title;
        public UnityEngine.UI.Text Subtitle;
        public UnityEngine.UI.Text Status;
        public UnityEngine.Transform Rows;
        public UnityEngine.UI.Text Footer;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Button AddHp;
        public UnityEngine.UI.Button SubHp;
        public UnityEngine.UI.Button Speed;
        public UnityEngine.UI.Button ResetButton;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Title = FindText(root, "Header/Title");
            Subtitle = FindText(root, "Header/Subtitle");
            Status = FindText(root, "Status");
            Rows = Find(root, "Table/Rows") == null ? null : Find(root, "Table/Rows").transform;
            Footer = FindText(root, "Footer");
            Hint = FindText(root, "Hint");
            AddHp = FindButton(root, "Actions/AddHp");
            SubHp = FindButton(root, "Actions/SubHp");
            Speed = FindButton(root, "Actions/Speed");
            ResetButton = FindButton(root, "Actions/Reset");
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

    /// <summary>属性浏览窗口：预设 → InitFromSet → 读写。</summary>
    public sealed partial class HyAttrWindow : HYC.Framework.UI.BaseWindowSystem<HyAttrBinder>
    {
        private const float RowHeight = 54f;
        private static readonly string[] Keys = { "HP", "MP", "MoveSpeed", "IsInvincible" };

        private readonly System.Collections.Generic.List<UnityEngine.GameObject> _rowViews =
            new System.Collections.Generic.List<UnityEngine.GameObject>();

        private Unity.Entities.Entity _entity = Unity.Entities.Entity.Null;
        private HYC.Framework.Attr.AttributeSetAsset _runtimeSet;
        private bool _fromAsset;

        public override string PrefabKey => null;

        public override void OnViewOpen(params object[] args)
        {
            base.OnViewOpen(args);
            Build();
            EnsureEntity();
            Refresh();
        }

        public override void OnViewClose()
        {
            DestroyEntity();
            base.OnViewClose();
            _rowViews.Clear();
        }

        /// <summary>显示/隐藏（宿主保管窗口）。</summary>
        public void SetVisible(bool visible)
        {
            if (View != null) View.SetActive(visible);
        }

        private Unity.Entities.EntityManager Em =>
            Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;

        private void EnsureEntity()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                world = new Unity.Entities.World("HYCSimpleAttrWorld");
                Unity.Entities.World.DefaultGameObjectInjectionWorld = world;
            }

            var em = world.EntityManager;
            if (_entity != Unity.Entities.Entity.Null && em.Exists(_entity)) return;

            _entity = em.CreateEntity();
            var set = ResolveSet();
            HYC.Framework.Attr.AttributeInitializer.InitFromSet(em, _entity, set);

            UnityEngine.Debug.Log("[HYC-Hub][Attr] InitFromSet 完成：来源=" + (_fromAsset ? "GameHeroSet.asset" : "运行时构造")
                + "，属性条数=" + em.GetBuffer<HYC.Framework.Attr.AttributeValue>(_entity).Length);
        }

        /// <summary>优先用菜单生成的真实预设资产；拿不到就运行时构造等价的一份（出包也能量）。</summary>
        private HYC.Framework.Attr.AttributeSetAsset ResolveSet()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Attr.AttributeSetAsset>(
                "Assets/HYCSimpleSampleAssets/GameHeroSet.asset");
            if (asset != null && asset.values != null && asset.values.Count > 0)
            {
                _fromAsset = true;
                return asset;
            }
#endif
            if (_runtimeSet == null)
            {
                _runtimeSet = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Attr.AttributeSetAsset>();
                _runtimeSet.name = "HyAttrRuntimeSet";
                _runtimeSet.values.Add(IntValue("HP", 100));
                _runtimeSet.values.Add(IntValue("MP", 50));
                _runtimeSet.values.Add(FloatValue("MoveSpeed", 3.5f));
                _runtimeSet.values.Add(BoolValue("IsInvincible", false));
            }
            _fromAsset = false;
            return _runtimeSet;
        }

        private static HYC.Framework.Attr.AttributeValue IntValue(string key, int v)
            => new HYC.Framework.Attr.AttributeValue
            {
                keyHash = HYC.Framework.Attr.AttributeKey.Hash(key),
                type = HYC.Framework.Attr.AttributeType.Int,
                raw = v,
            };

        private static HYC.Framework.Attr.AttributeValue FloatValue(string key, float v)
            => new HYC.Framework.Attr.AttributeValue
            {
                keyHash = HYC.Framework.Attr.AttributeKey.Hash(key),
                type = HYC.Framework.Attr.AttributeType.Float,
                raw = System.BitConverter.DoubleToInt64Bits((double)v),
            };

        private static HYC.Framework.Attr.AttributeValue BoolValue(string key, bool v)
            => new HYC.Framework.Attr.AttributeValue
            {
                keyHash = HYC.Framework.Attr.AttributeKey.Hash(key),
                type = HYC.Framework.Attr.AttributeType.Bool,
                raw = v ? 1 : 0,
            };

        private void DestroyEntity()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            if (_entity != Unity.Entities.Entity.Null && em.Exists(_entity)) em.DestroyEntity(_entity);
            _entity = Unity.Entities.Entity.Null;
        }

        private void Refresh()
        {
            if (View == null) return;
            var em = Em;
            if (_entity == Unity.Entities.Entity.Null || !em.Exists(_entity)) EnsureEntity();

            if (Binder.Title != null) Binder.Title.text = "属性 · 预设 → InitFromSet → 读写";
            if (Binder.Subtitle != null)
            {
                Binder.Subtitle.text = "AttributeSetAsset → AttributeInitializer.InitFromSet → DynamicBuffer<AttributeValue> → GameAttrBag / AttributeStore";
            }
            if (Binder.Status != null)
            {
                Binder.Status.text = "预设来源：" + (_fromAsset ? "✅ GameHeroSet.asset（菜单生成的真实资产）"
                    : "⚙ 运行时构造的等价预设（AssetDatabase 不可用 / 资产未生成）");
                Binder.Status.color = _fromAsset
                    ? new UnityEngine.Color(0.62f, 0.82f, 0.62f)
                    : new UnityEngine.Color(0.92f, 0.74f, 0.42f);
            }

            RebuildRows();
            UpdateFooter();
        }

        private void RebuildRows()
        {
            for (var i = 0; i < _rowViews.Count; i++)
            {
                if (_rowViews[i] != null) UnityEngine.Object.Destroy(_rowViews[i]);
            }
            _rowViews.Clear();
            if (Binder.Rows == null) return;

            CreateRow(-1, "KEY", "类型", "当前值", "keyHash（FNV-1a）", true);
            for (var i = 0; i < Keys.Length; i++)
            {
                var name = Keys[i];
                var type = TypeOf(name);
                var value = ReadValue(name, type);
                var hash = HYC.Framework.Attr.AttributeKey.Hash(name);
                CreateRow(i, name, type.ToString(), value, "0x" + hash.ToString("x16"), false);
            }
        }

        private static HYC.Framework.Attr.AttributeType TypeOf(string key)
        {
            switch (key)
            {
                case "MoveSpeed": return HYC.Framework.Attr.AttributeType.Float;
                case "IsInvincible": return HYC.Framework.Attr.AttributeType.Bool;
                default: return HYC.Framework.Attr.AttributeType.Int;
            }
        }

        private string ReadValue(string key, HYC.Framework.Attr.AttributeType type)
        {
            var em = Em;
            var bag = new HYC.Simple.Attr.Generated.GameAttrBag(em, _entity);
            switch (key)
            {
                case "HP": return bag.GetInt(HYC.Simple.Attr.Generated.GameAttrKey.HP).ToString();
                case "MP": return bag.GetInt(HYC.Simple.Attr.Generated.GameAttrKey.MP).ToString();
                case "MoveSpeed": return bag.GetFloat(HYC.Simple.Attr.Generated.GameAttrKey.MoveSpeed).ToString("0.##");
                case "IsInvincible": return bag.GetBool(HYC.Simple.Attr.Generated.GameAttrKey.IsInvincible).ToString();
                default: return "?";
            }
        }

        private void UpdateFooter()
        {
            var em = Em;
            var mpByUlong = HYC.Framework.Attr.AttributeStore.GetInt(
                em, _entity, HYC.Framework.Attr.AttributeKey.Hash("MP"));

            if (Binder.Footer != null)
            {
                Binder.Footer.text = "AttributeStore.GetInt(em, e, AttributeKey.Hash(\"MP\")) = " + mpByUlong
                    + "　　（同一份 buffer 的 ulong 版通道；Job/Burst 内用这套）"
                    + "　　⚠ Set 不钳制：HP 可以被打成负数。";
            }
            if (Binder.Hint != null)
            {
                Binder.Hint.text = "1 / 2 加扣血　·　3 改移速　·　R 重置　·　A / D 切例子　·　Esc 回总览";
            }
        }

        private void CreateRow(int index, string key, string type, string value, string hash, bool isHeader)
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
            var size = isHeader ? 15 : 18;

            Cell(go.transform, "Key", 10f, 260f, key, size, color);
            Cell(go.transform, "Type", 280f, 180f, type, size, color);
            Cell(go.transform, "Value", 470f, 260f, value, size,
                isHeader ? head : new UnityEngine.Color(0.95f, 0.87f, 0.60f));
            Cell(go.transform, "Hash", 750f, 420f, hash, isHeader ? 14 : 15,
                isHeader ? head : new UnityEngine.Color(0.55f, 0.60f, 0.68f));

            _rowViews.Add(go);
        }

        private static void Cell(UnityEngine.Transform parent, string name, float x, float w, string value,
            int size, UnityEngine.Color color)
        {
            var t = HYC.Simple.Hub.HyUiKit.Text(parent, name, x, 0f, w, RowHeight - 6f, value, size, color,
                UnityEngine.TextAnchor.MiddleLeft);
            _ = t;
        }

        /// <summary>代码搭窗口（零 prefab）。</summary>
        private void Build()
        {
            if (View == null) return;
            var root = View.transform;
            HYC.Simple.Hub.HyUiKit.Backdrop(root, 0.97f);

            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Title", 80f, 28f, 1200f, 46f,
                "属性 · 预设 → InitFromSet → 读写", 34, new UnityEngine.Color(0.92f, 0.94f, 0.98f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Header/Subtitle", 82f, 82f, 1500f, 26f, "", 16,
                new UnityEngine.Color(0.60f, 0.70f, 0.82f));

            HYC.Simple.Hub.HyUiKit.Text(root, "Status", 82f, 118f, 1600f, 28f, "", 17,
                new UnityEngine.Color(0.62f, 0.82f, 0.62f));

            HYC.Simple.Hub.HyUiKit.Panel(root, "Table/Bg", 80f, 160f, 1240f, 340f,
                new UnityEngine.Color(0.055f, 0.06f, 0.075f, 0.95f));
            HYC.Simple.Hub.HyUiKit.Rect(root, "Table/Rows", 92f, 168f, 1220f, 320f);

            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/AddHp", 80f, 522f, 160f, 48f, "HP +10 (1)",
                () => MutateHp(10));
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/SubHp", 250f, 522f, 160f, 48f, "HP -10 (2)",
                () => MutateHp(-10));
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Speed", 420f, 522f, 180f, 48f, "移速=4.2 (3)",
                () => SetSpeed(4.2f));
            HYC.Simple.Hub.HyUiKit.Button(root, "Actions/Reset", 610f, 522f, 150f, 48f, "重置 (R)",
                ResetEntity);

            HYC.Simple.Hub.HyUiKit.Text(root, "Footer", 82f, 594f, 1650f, 28f, "", 15,
                new UnityEngine.Color(0.62f, 0.78f, 0.62f));
            HYC.Simple.Hub.HyUiKit.Text(root, "Hint", 80f, 1030f, 1600f, 28f, "", 15,
                new UnityEngine.Color(0.45f, 0.50f, 0.58f));
        }

        private void MutateHp(int delta)
        {
            var em = Em;
            if (_entity == Unity.Entities.Entity.Null || !em.Exists(_entity)) EnsureEntity();
            var bag = new HYC.Simple.Attr.Generated.GameAttrBag(em, _entity);
            var hp = bag.GetInt(HYC.Simple.Attr.Generated.GameAttrKey.HP);
            bag.SetInt(HYC.Simple.Attr.Generated.GameAttrKey.HP, hp + delta);
            Refresh();
        }

        private void SetSpeed(float speed)
        {
            var em = Em;
            if (_entity == Unity.Entities.Entity.Null || !em.Exists(_entity)) EnsureEntity();
            var bag = new HYC.Simple.Attr.Generated.GameAttrBag(em, _entity);
            bag.SetFloat(HYC.Simple.Attr.Generated.GameAttrKey.MoveSpeed, speed);
            Refresh();
        }

        private void ResetEntity()
        {
            DestroyEntity();
            EnsureEntity();
            Refresh();
        }

        /// <summary>键盘：1/2 加扣血、3 改移速、R 重置。</summary>
        public override void OnViewUpdate()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) MutateHp(10);
            else if (keyboard.digit2Key.wasPressedThisFrame) MutateHp(-10);
            else if (keyboard.digit3Key.wasPressedThisFrame) SetSpeed(4.2f);
            else if (keyboard.rKey.wasPressedThisFrame) ResetEntity();
        }
    }
}
