// =============================================================================
// HYCSimple · Dialogue 示例 · 零资产演示入口
// 用法: 空场景 → 新建 GameObject → 挂本组件 → Play。
//       W/A/S/D 移动, 靠近玛拉按 E 交谈; R 切换「声望 12 / 4」验证条件分支。
// 数据: 未指定 profile 时运行期自建一张 15 节点对话（HYCSimpleDialogueContent），
//       指定由菜单 HYC Framework/Samples/Dialogue/Create Sample Assets 生成的真实资产则读资产。
// =============================================================================

namespace HYC.Simple
{
    public sealed class HYCSimpleDialogueDemo : UnityEngine.MonoBehaviour
    {
        [UnityEngine.Header("数据（留空则运行期自建）")]
        public HYC.Framework.NPC.NpcProfileAsset profile;
        public HYC.Framework.Dialogue.DialogueTreeAsset dialogueAsset;

        [UnityEngine.Header("UI（留空则代码搭）")]
        public UnityEngine.GameObject uiPrefab;
        [UnityEngine.Tooltip("勾选后走 Addressables 地址 UI/Dialogue/HYCSimpleDialogue 加载 prefab；失败回退代码 Canvas。")]
        public bool useAddressableUi;
        [UnityEngine.Tooltip("正式链路：UIManager.Open<PrefabSystem>(Dialog 层) + Addressables prefab。")]
        public bool useUiManager;

        [UnityEngine.Header("场景")]
        public bool buildPrimitiveScene = true;
        public float moveSpeed = 3.2f;

        private UnityEngine.Transform _player;
        private HYCSimpleDialogueUIHost _uiHost;
        private HYCSimpleDialogueDialogSystem _dialog;
        private HYCSimpleDialoguePrefabSystem _prefabDialog;
        private Unity.Entities.World _ownedWorld;
        private UnityEngine.GameObject _hostRoot;
        private HYC.Framework.Dialogue.DialogueContext _context;
        private int _reputation = 12;

        private void Start()
        {
            HYC.Framework.Dialogue.DialogueCommandRegistry.EnsureInitialized();

            if (profile == null)
            {
                var tree = dialogueAsset != null ? dialogueAsset : HYCSimpleDialogueContent.CreateRuntimeTree();
                if (dialogueAsset == null) tree.dialogueId = HYCSimpleDialogueContent.SampleDialogueId;
                HYC.Framework.Dialogue.DialogueManager.Register(tree);
                profile = HYCSimpleDialogueContent.CreateRuntimeProfile();
                profile.dialogueId = tree.dialogueId;
            }
            else
            {
                if (dialogueAsset != null)
                    HYC.Framework.Dialogue.DialogueManager.Register(dialogueAsset);
                else if (HYC.Framework.Dialogue.DialogueManager.GetTree(profile.dialogueId) == null)
                    UnityEngine.Debug.LogWarning("[HYCSimple] profile 已指定但对话未注册；" +
                                                 "请把 DialogueTreeAsset 拖到 dialogueAsset 字段。");
            }

            HYC.Framework.NPC.NpcProfileRegistry.Register(profile);

            if (buildPrimitiveScene) BuildPrimitiveScene();
            else
            {
                var existing = UnityEngine.GameObject.Find("Player");
                if (existing != null) _player = existing.transform;
            }

            if (_player == null)
            {
                var player = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Capsule);
                player.name = "Player";
                player.transform.position = new UnityEngine.Vector3(0f, 1f, 0f);
                _player = player.transform;
            }

            if (useUiManager) SetupUiManager();
            else if (useAddressableUi) StartCoroutine(SetupAddressableUi());
            else SetupHyUi();

            _context = new HYC.Framework.Dialogue.DialogueContext(
                HYC.Framework.Dialogue.DialogueSaveService.LoadOrCreate());
            _context.EnsureFlag("mara_rep", _reputation);
            _context.EnsureFlag("met_mara", 1);

            UnityEngine.Debug.Log("[HYCSimple] Dialogue demo ready：靠近玛拉按 E；R 切换声望验证分支。");
        }

        private void Update()
        {
            if (_player == null) return;
            if (_prefabDialog != null) _prefabDialog.UpdateFromDemo();
            if (useUiManager)
            {
                if (_prefabDialog != null && _prefabDialog.IsShowing) return;
            }
            else
            {
                if (_dialog == null) return;
                _dialog.UpdateFromDemo();
                if (_dialog.IsShowing) return; // HYC UI 接管输入
            }

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            var x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            var z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            var move = new UnityEngine.Vector3(x, 0f, z);
            if (move.sqrMagnitude > 0.001f)
            {
                move.Normalize();
                _player.position += move * (moveSpeed * UnityEngine.Time.deltaTime);
                _player.forward = move;
            }

            var npc = HYC.Framework.NPC.NpcInteractionService.FindNearest(
                _player.position, _player.forward, 70f);
            if (!useUiManager)
                _dialog.SetPrompt(npc != null ? "E  " + npc.Prompt + " · " + npc.DisplayName : null);

            if (keyboard.rKey.wasPressedThisFrame)
            {
                _reputation = _reputation > 10 ? 4 : 12;
                _context.SetFlag("mara_rep", _reputation);
                if (!useUiManager) _dialog.ShowToast("调试：玛拉声望 = " + _reputation);
            }

            if (npc != null && keyboard.eKey.wasPressedThisFrame) StartDialogue(npc);
        }

        private void StartDialogue(HYC.Framework.NPC.NpcAgent npc)
        {
            if (npc == null || npc.Profile == null) return;
            _context.SetFlag("mara_rep", _reputation);
            _context.SetFlag("met_mara", 1);

            var session = HYC.Framework.Dialogue.DialogueManager.Start(
                npc.Profile.dialogueId, npc.Profile.defaultEntry, _context);
            if (session == null)
            {
                if (!useUiManager) _dialog.ShowToast("对话未注册：" + npc.Profile.dialogueId);
                return;
            }
            if (useUiManager)
            {
                _prefabDialog = HYC.Framework.UI.UIManager.Open<HYCSimpleDialoguePrefabSystem>(
                    HYC.Framework.UI.UILayerTable.Index("Dialog"),
                    HYC.Framework.UI.WindowCanvasType.Normal,
                    HYC.Framework.UI.UISystemType.Normal,
                    session);
                return;
            }
            _dialog.Attach(session);
        }

        private System.Collections.IEnumerator SetupAddressableUi()
        {
            var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<UnityEngine.GameObject>(
                HYCSimpleDialogueHyUi.PrefabAddress);
            yield return handle;
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                uiPrefab = handle.Result;
                SetupHyUi();
            }
            else
            {
                UnityEngine.Debug.LogWarning("[HYCSimple] Addressables UI 加载失败，回退代码 Canvas：" +
                                             HYCSimpleDialogueHyUi.PrefabAddress);
                SetupHyUi();
            }
            UnityEngine.AddressableAssets.Addressables.Release(handle);
        }
        private Unity.Entities.World EnsureWorld()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                _ownedWorld = new Unity.Entities.World("HYCSimpleDialogueWorld");
                Unity.Entities.World.DefaultGameObjectInjectionWorld = _ownedWorld;
                world = _ownedWorld;
            }
            return world;
        }

        private void SetupUiManager()
        {
            var world = EnsureWorld();
            world.GetOrCreateSystemManaged<HYC.Framework.UI.UIGroup>();
            world.GetOrCreateSystemManaged<HYC.Framework.UI.UIManager>();
            HYC.Framework.UI.UIManager.UICamera = UnityEngine.Camera.main;
            HYCSimpleDialogueHyUi.EnsureEventSystem();
            UnityEngine.Debug.Log("[HYCSimple] UIManager 正式链路 ready：Addressables prefab + Dialog 层。");
        }

        private void SetupHyUi()
        {
            var world = EnsureWorld();
            world.GetOrCreateSystemManaged<HYC.Framework.UI.UIGroup>();

            _hostRoot = new UnityEngine.GameObject("HYCSimpleDialogueUIHost");
            if (uiPrefab != null) HYCSimpleDialogueHyUi.EnsureEventSystem();
            var canvasRoot = uiPrefab != null
                ? UnityEngine.Object.Instantiate(uiPrefab, _hostRoot.transform)
                : HYCSimpleDialogueHyUi.Build(_hostRoot.transform);

            _uiHost = world.CreateSystemManaged<HYCSimpleDialogueUIHost>();
            _uiHost.View = _hostRoot;
            _uiHost.Loaded = true;
            _uiHost.Canvas = canvasRoot.GetComponent<UnityEngine.Canvas>();

            // Embedded：已有 GameObject 作为 View，不依赖 Addressables prefab。
            _dialog = (HYCSimpleDialogueDialogSystem)_uiHost.Open(
                typeof(HYCSimpleDialogueDialogSystem), null, canvasRoot.transform);
            UnityEngine.Debug.Log("[HYCSimple] HYC UI ready：BaseDialogSystem<Binder> + 运行时 Canvas。");
        }
        private void BuildPrimitiveScene()
        {
            if (UnityEngine.Camera.main == null)
            {
                var camGo = new UnityEngine.GameObject("Main Camera",
                    typeof(UnityEngine.Camera), typeof(UnityEngine.AudioListener));
                camGo.tag = "MainCamera";
                var cam = camGo.GetComponent<UnityEngine.Camera>();
                cam.transform.position = new UnityEngine.Vector3(0f, 3.2f, -7f);
                cam.transform.LookAt(new UnityEngine.Vector3(0.9f, 1f, 0f));
                cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
                cam.backgroundColor = new UnityEngine.Color(0.055f, 0.06f, 0.08f);
            }

            if (UnityEngine.Object.FindObjectOfType<UnityEngine.Light>() == null)
            {
                var lightGo = new UnityEngine.GameObject("Directional Light",
                    typeof(UnityEngine.Light));
                var light = lightGo.GetComponent<UnityEngine.Light>();
                light.type = UnityEngine.LightType.Directional;
                light.intensity = 1.1f;
                light.transform.rotation = UnityEngine.Quaternion.Euler(48f, -32f, 0f);
            }

            var ground = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = UnityEngine.Vector3.zero;
            ground.transform.localScale = new UnityEngine.Vector3(2.4f, 1f, 2.4f);
            Paint(ground, new UnityEngine.Color(0.16f, 0.19f, 0.16f));

            var player = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = new UnityEngine.Vector3(0f, 1f, 0f);
            player.transform.forward = UnityEngine.Vector3.right;
            Paint(player, new UnityEngine.Color(0.26f, 0.48f, 0.72f));
            _player = player.transform;

            var npc = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Capsule);
            npc.name = "Mara";
            npc.transform.position = new UnityEngine.Vector3(1.8f, 1f, 0f);
            npc.transform.LookAt(_player.position);
            Paint(npc, new UnityEngine.Color(0.55f, 0.42f, 0.28f));
            var agent = npc.AddComponent<HYC.Framework.NPC.NpcAgent>();
            agent.Bind(profile);

            var label = new UnityEngine.GameObject("MaraLabel", typeof(UnityEngine.TextMesh));
            label.transform.SetParent(npc.transform, false);
            label.transform.localPosition = new UnityEngine.Vector3(0f, 1.45f, 0f);
            label.transform.localRotation = UnityEngine.Quaternion.Euler(0f, 180f, 0f);
            var textMesh = label.GetComponent<UnityEngine.TextMesh>();
            textMesh.text = "Mara\nInnkeeper";
            textMesh.fontSize = 48;
            textMesh.characterSize = 0.09f;
            textMesh.anchor = UnityEngine.TextAnchor.MiddleCenter;
            textMesh.alignment = UnityEngine.TextAlignment.Center;
            textMesh.color = new UnityEngine.Color(0.92f, 0.88f, 0.72f);
        }

        private static void Paint(UnityEngine.GameObject go, UnityEngine.Color color)
        {
            var renderer = go.GetComponent<UnityEngine.MeshRenderer>();
            if (renderer != null) renderer.material.color = color;
        }

        private void OnDestroy()
        {
            if (_dialog != null && Unity.Entities.World.DefaultGameObjectInjectionWorld != null
                && Unity.Entities.World.DefaultGameObjectInjectionWorld.IsCreated)
                _dialog.Close();
            if (_hostRoot != null) UnityEngine.Object.Destroy(_hostRoot);
            if (_ownedWorld != null && _ownedWorld.IsCreated)
            {
                _ownedWorld.Dispose();
                _ownedWorld = null;
                Unity.Entities.World.DefaultGameObjectInjectionWorld = null;
            }
            HYC.Framework.Dialogue.DialogueManager.Stop();
            HYC.Framework.NPC.NpcInteractionService.Clear();
            HYC.Framework.NPC.NpcProfileRegistry.Clear();
        }
    }
}












