// =============================================================================
// HYCSimple · Dialogue 示例 · 编辑器菜单
// 1) Create Sample Assets：把运行期示例图落到真实 DialogueTreeAsset + NpcProfileAsset + Catalog；
// 2) Add Demo Object：在当前场景建一个挂着 HYCSimpleDialogueDemo 的 GameObject。
// =============================================================================

namespace HYC.Simple.Editor
{
    public static class HYCSimpleDialogueSampleBuilder
    {
        private const string Folder = "Assets/HYCSimpleSampleAssets/Dialogue";

        [UnityEditor.MenuItem("HYC Framework/Samples/Dialogue/Create Sample Assets", false, 211)]
        public static void CreateSampleAssets()
        {
            HYC.Framework.Dialogue.Editor.DialogueAssetFactory.EnsureFolder(Folder);

            var tree = HYC.Framework.Dialogue.Editor.DialogueAssetFactory.Create("MaraDialogue", Folder);
            HYC.Simple.HYCSimpleDialogueContent.Build(tree);
            tree.displayName = "旅店老板 · 玛拉";
            tree.group = "主线";
            UnityEditor.EditorUtility.SetDirty(tree);

            var profile = HYC.Framework.NPC.Editor.NpcProfileFactory.Create("Mara", Folder);
            profile.displayName = "玛拉";
            profile.fallbackName = "玛拉";
            profile.fallbackTitle = "旅店老板";
            profile.dialogueId = tree.dialogueId;
            profile.defaultEntry = "default";
            profile.interactRadius = 2.6f;
            profile.facingAngle = 70f;
            profile.fallbackPrompt = "交谈";
            UnityEditor.EditorUtility.SetDirty(profile);

            var catalog = HYC.Framework.Dialogue.Editor.DialogueAssetFactory.CreateCatalog(
                "DialogueCatalog", Folder);
            catalog.trees.Add(tree);
            UnityEditor.EditorUtility.SetDirty(catalog);

            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
            UnityEditor.Selection.activeObject = tree;
            UnityEditor.EditorUtility.DisplayDialog("Dialogue Sample",
                "已生成：\n" + Folder + "\n  MaraDialogue.asset\n  Mara.asset\n  DialogueCatalog.asset\n\n" +
                "打开 HYC Framework/Dialogue/Dialogue Editor 可继续编辑这张图。", "OK");
        }

        [UnityEditor.MenuItem("HYC Framework/Samples/Dialogue/Create UI Prefab", false, 214)]
        public static void CreateUiPrefab()
        {
            HYC.Framework.Dialogue.Editor.DialogueAssetFactory.EnsureFolder(Folder);
            var temp = new UnityEngine.GameObject("DialogueUiPrefabTemp");
            var canvas = HYCSimpleDialogueHyUi.Build(temp.transform, false);
            var path = Folder + "/DialogueCanvas.prefab";
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(canvas, path);
            RegisterAddressable(path);
            UnityEngine.Object.DestroyImmediate(temp);
            UnityEditor.AssetDatabase.Refresh();
            UnityEditor.Selection.activeObject = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
            UnityEditor.EditorUtility.DisplayDialog("Dialogue UI Prefab",
                "已生成：" + path + "\n\n把它拖到 HYCSimpleDialogueDemo.uiPrefab；不拖时仍用代码 Canvas。", "OK");
        }
        private static void RegisterAddressable(string path)
        {
            var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.GetSettings(true);
            var group = settings != null ? settings.DefaultGroup : null;
            var guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (group == null || string.IsNullOrEmpty(guid)) return;
            var entry = settings.CreateOrMoveEntry(guid, group, false, false);
            if (entry == null) return;
            entry.address = HYCSimpleDialogueHyUi.PrefabAddress;
            UnityEditor.AssetDatabase.SaveAssets();
        }
        [UnityEditor.MenuItem("HYC Framework/Samples/Dialogue/Create Demo Scene", false, 213)]
        public static void CreateDemoScene()
        {
            HYC.Framework.Dialogue.Editor.DialogueAssetFactory.EnsureFolder(Folder);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            var go = new UnityEngine.GameObject("HYCSimpleDialogueDemo");
            var demo = go.AddComponent<HYC.Simple.HYCSimpleDialogueDemo>();
            var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.NPC.NpcProfileAsset>(
                Folder + "/Mara.asset");
            var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Dialogue.DialogueTreeAsset>(
                Folder + "/MaraDialogue.asset");
            var uiPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(
                Folder + "/DialogueCanvas.prefab");
            if (profile != null) demo.profile = profile;
            if (tree != null) demo.dialogueAsset = tree;
            if (uiPrefab != null) demo.uiPrefab = uiPrefab;

            // 有真实档案时把 Player/Mara/Camera/Light/Ground 摆进场景，编辑态就能看见；
            // 没有资产时仍由 Demo 在 Play 时自建胶囊场景。
            if (profile != null && tree != null)
            {
                demo.buildPrimitiveScene = false;

                var camGo = new UnityEngine.GameObject("Main Camera",
                    typeof(UnityEngine.Camera), typeof(UnityEngine.AudioListener));
                camGo.tag = "MainCamera";
                var cam = camGo.GetComponent<UnityEngine.Camera>();
                cam.transform.position = new UnityEngine.Vector3(0f, 3.2f, -7f);
                cam.transform.LookAt(new UnityEngine.Vector3(0.9f, 1f, 0f));
                cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
                cam.backgroundColor = new UnityEngine.Color(0.055f, 0.06f, 0.08f);

                var lightGo = new UnityEngine.GameObject("Directional Light",
                    typeof(UnityEngine.Light));
                var light = lightGo.GetComponent<UnityEngine.Light>();
                light.type = UnityEngine.LightType.Directional;
                light.intensity = 1.1f;
                light.transform.rotation = UnityEngine.Quaternion.Euler(48f, -32f, 0f);

                var ground = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.localScale = new UnityEngine.Vector3(2.4f, 1f, 2.4f);

                var player = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Capsule);
                player.name = "Player";
                player.transform.position = new UnityEngine.Vector3(0f, 1f, 0f);
                player.transform.forward = UnityEngine.Vector3.right;

                var mara = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Capsule);
                mara.name = "Mara";
                mara.transform.position = new UnityEngine.Vector3(1.8f, 1f, 0f);
                mara.transform.LookAt(player.transform.position);
                var agent = mara.AddComponent<HYC.Framework.NPC.NpcAgent>();
                var agentSo = new UnityEditor.SerializedObject(agent);
                agentSo.FindProperty("profile").objectReferenceValue = profile;
                agentSo.ApplyModifiedPropertiesWithoutUndo();

                var label = new UnityEngine.GameObject("MaraLabel", typeof(UnityEngine.TextMesh));
                label.transform.SetParent(mara.transform, false);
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

            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,
                Folder + "/DialogueDemo.unity");
            UnityEditor.AssetDatabase.Refresh();
            UnityEditor.Selection.activeObject = go;
            UnityEditor.EditorUtility.DisplayDialog("Dialogue Demo Scene",
                "已生成场景：\n" + Folder + "/DialogueDemo.unity\n\n直接 Play；运行时会创建 Player / Mara / HYC UI。", "OK");
        }
        [UnityEditor.MenuItem("HYC Framework/Samples/Dialogue/Add Demo Object to Scene", false, 212)]
        public static void AddDemoObject()
        {
            var go = new UnityEngine.GameObject("HYCSimpleDialogueDemo");
            var demo = go.AddComponent<HYC.Simple.HYCSimpleDialogueDemo>();

            var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.NPC.NpcProfileAsset>(
                Folder + "/Mara.asset");
            var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Dialogue.DialogueTreeAsset>(
                Folder + "/MaraDialogue.asset");
            if (profile != null) demo.profile = profile;
            if (tree != null) demo.dialogueAsset = tree;

            UnityEditor.Selection.activeObject = go;
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Add Dialogue Demo");
        }
    }
}





