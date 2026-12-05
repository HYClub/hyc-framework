// ============================================================
// HYC Framework - Dialogue 模块(Editor)
// 文件: Editor/Dialogue/DialogueGraphWindow.cs
// 说明: 对话图编辑器。薄窗口 + 自绘 IMGUI 画布 + 右侧 Inspector + 底栏校验/试运行。
//
// 交互:
//   · 中键 / 空白左键拖动平移；滚轮以鼠标为中心缩放；
//   · 拖节点移动；从右侧输出端口拖到目标节点建立连线；
//   · 右键画布加节点；右键节点从该节点试运行；
//   · Delete 删除选中节点（含边/入口）；
//   · 双击节点从该节点试运行。
//
// 视觉: 画布色板直接复用 BTEditorStyles（#14151a / #181a20 / #6ea8fe），
//       与行为树编辑器保持同一套语言；不引入 GraphView / 第三方图库。
// ============================================================

namespace HYC.Framework.Dialogue.Editor
{
    public sealed class DialogueGraphWindow : UnityEditor.EditorWindow
    {
        private const float ToolbarH = 35f;
        private const float TabH = 28f;
        private const float LeftW = 246f;
        private const float RightW = 314f;
        private const float BottomH = 96f;

        private sealed class PortDef
        {
            public string id;
            public string label;
            public UnityEngine.Vector2 world;
        }

        private DialogueTreeAsset _asset;
        private readonly System.Collections.Generic.List<DialogueTreeAsset> _assets =
            new System.Collections.Generic.List<DialogueTreeAsset>();

        private long _selectedNodeId;
        private UnityEngine.Vector2 _pan = new UnityEngine.Vector2(40f, 40f);
        private float _zoom = 1f;
        private UnityEngine.Rect _canvasRect;
        private UnityEngine.Rect _minimapRect;
        private UnityEngine.Vector2 _minimapWorldMin;
        private UnityEngine.Vector2 _minimapOrigin;
        private float _minimapScale = 1f;

        private UnityEngine.Vector2 _assetScroll;
        private UnityEngine.Vector2 _inspectorScroll;
        private UnityEngine.Vector2 _issueScroll;
        private readonly System.Collections.Generic.HashSet<string> _collapsedFolders =
            new System.Collections.Generic.HashSet<string>();
        private UnityEngine.Vector2 _copyScroll;
        private UnityEngine.Vector2 _npcScroll;
        private UnityEngine.Vector2 _npcEditorScroll;
        private HYC.Framework.NPC.NpcProfileAsset _npcProfile;
        private int _tab; // 0=对话图 1=文案表 2=NPC 档案
        private bool _showGrid = true;
        private bool _showMinimap = true;
        private bool _showDialogueInfo;
        private string _search = "";
        private string _tabSearch = "";

        private bool _panning;
        private UnityEngine.Vector2 _panStart;
        private UnityEngine.Vector2 _panOrigin;
        private bool _dragging;
        private long _dragNodeId;
        private UnityEngine.Vector2 _dragOffset;

        private long _connectFromNode;
        private string _connectPort;
        private UnityEngine.Vector2 _connectMouse;

        private System.Collections.Generic.List<DialogueIssue> _issues =
            new System.Collections.Generic.List<DialogueIssue>();

        private bool _testMode;
        private bool _testEnded;
        private DialogueSession _testSession;
        private DialogueContext _testContext;
        private DialogueLine _testLine;
        private System.Collections.Generic.IReadOnlyList<DialogueChoiceView> _testChoices;
        private string _testStatus = "";
        private long _testNodeId;
        private int _testReputation = 12;
        private bool _testMetMara = true;

        [UnityEditor.MenuItem("HYC Framework/Dialogue/Dialogue Editor", false, 13)]
        public static void Open()
        {
            var window = GetWindow<DialogueGraphWindow>();
            window.titleContent = new UnityEngine.GUIContent("Dialogue Graph");
            window.minSize = new UnityEngine.Vector2(1000f, 620f);
            window.Show();
        }

        public static void OpenAsset(DialogueTreeAsset asset)
        {
            var window = GetWindow<DialogueGraphWindow>();
            window.titleContent = new UnityEngine.GUIContent("Dialogue Graph");
            window.minSize = new UnityEngine.Vector2(1000f, 620f);
            window.SelectAsset(asset);
            window.Show();
        }

        private void OnEnable()
        {
            UnityEditor.Undo.undoRedoPerformed += Repaint;
            ReloadAssets();
            if (_assets.Count > 0) SelectAsset(_assets[0]);
        }

        private void OnDisable()
        {
            UnityEditor.Undo.undoRedoPerformed -= Repaint;
            StopTest();
        }

        private void Update()
        {
            if (_asset == null && _assets.Count > 0) SelectAsset(_assets[0]);
        }

        private void ReloadAssets()
        {
            _assets.Clear();
            var guids = UnityEditor.AssetDatabase.FindAssets("t:DialogueTreeAsset");
            for (var i = 0; i < guids.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueTreeAsset>(path);
                if (tree != null) _assets.Add(tree);
            }
            _assets.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        private void SelectAsset(DialogueTreeAsset asset)
        {
            StopTest();
            _asset = asset;
            if (_asset != null) _asset.EnsureLists();
            _selectedNodeId = 0;
            _issues.Clear();
            if (_asset != null) FitView();
            Repaint();
        }

        private void OnGUI()
        {
            if (_asset == null)
            {
                DrawToolbar(new UnityEngine.Rect(0f, 0f, position.width, ToolbarH));
                UnityEngine.GUI.Label(new UnityEngine.Rect(20f, 60f, position.width - 40f, 40f),
                    "没有可编辑的对话。点左上角 New，或从 Project 里选中一个 DialogueTreeAsset。",
                    UnityEditor.EditorStyles.wordWrappedLabel);
                return;
            }

            var bodyY = ToolbarH + TabH;
            var bodyH = position.height - ToolbarH - TabH - BottomH;

            // 画布先画，工具栏 / 左右面板 / 底栏 / 页签后画：越界内容被 chrome 覆盖，
            // 与 BT 编辑器同一套分层约定（BTGraphIMGUI.BeginCanvasTransform 的注释）。
            if (_tab == 0)
            {
                DrawCanvas(new UnityEngine.Rect(LeftW, bodyY, position.width - LeftW - RightW, bodyH));
                DrawAssetList(new UnityEngine.Rect(0f, bodyY, LeftW, bodyH));
                DrawInspector(new UnityEngine.Rect(position.width - RightW, bodyY, RightW, bodyH));
            }
            else
            {
                DrawAssetList(new UnityEngine.Rect(0f, bodyY, LeftW, bodyH));
                if (_tab == 1)
                    DrawCopyTable(new UnityEngine.Rect(LeftW, bodyY, position.width - LeftW, bodyH));
                else
                    DrawNpcProfiles(new UnityEngine.Rect(LeftW, bodyY, position.width - LeftW, bodyH));
            }

            DrawBottom(new UnityEngine.Rect(0f, position.height - BottomH, position.width, BottomH));
            DrawTabBar(new UnityEngine.Rect(0f, ToolbarH, position.width, TabH));
            DrawToolbar(new UnityEngine.Rect(0f, 0f, position.width, ToolbarH));
        }

        private void DrawTabBar(UnityEngine.Rect rect)
        {
            UnityEditor.EditorGUI.DrawRect(rect, new UnityEngine.Color(0.13f, 0.13f, 0.14f));
            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(rect.x, rect.yMax - 1f, rect.width, 1f),
                new UnityEngine.Color(0.08f, 0.08f, 0.09f));
            UnityEngine.GUILayout.BeginArea(new UnityEngine.Rect(rect.x + LeftW + 8f, rect.y + 2f,
                rect.width - LeftW - 16f, rect.height - 4f));
            UnityEngine.GUILayout.BeginHorizontal();
            TabButton(0, "对话图", _asset != null ? _asset.nodes.Count.ToString() : "0");
            TabButton(1, "文案表", CountLocKeys().ToString());
            TabButton(2, "NPC 档案", CountNpcProfiles().ToString());
            UnityEngine.GUILayout.FlexibleSpace();
            UnityEngine.GUILayout.Label(_asset != null ? _asset.displayName : "", UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.EndHorizontal();
            UnityEngine.GUILayout.EndArea();
        }

        private void TabButton(int index, string label, string count)
        {
            var active = _tab == index;
            var style = active ? UnityEditor.EditorStyles.toolbarButton : UnityEditor.EditorStyles.toolbarButton;
            var old = UnityEngine.GUI.backgroundColor;
            if (active) UnityEngine.GUI.backgroundColor = new UnityEngine.Color(0.25f, 0.38f, 0.58f);
            if (UnityEngine.GUILayout.Button(label + "  " + count, style, UnityEngine.GUILayout.Width(112f)))
            {
                _tab = index;
                if (index == 0 && _asset != null) FitView();
            }
            if (active)
            {
                var r = UnityEngine.GUILayoutUtility.GetLastRect();
                UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(r.x + 6f, r.yMax - 2f, r.width - 12f, 2f),
                    HYC.Framework.BT.Editor.BTEditorStyles.Accent);
            }
            UnityEngine.GUI.backgroundColor = old;
        }

        // ==================== 工具栏 ====================

        private void DrawToolbar(UnityEngine.Rect rect)
        {
            UnityEditor.EditorGUI.DrawRect(rect, new UnityEngine.Color(0.16f, 0.16f, 0.17f));
            UnityEngine.GUILayout.BeginArea(new UnityEngine.Rect(6f, 3f, rect.width - 12f, 27f));
            UnityEngine.GUILayout.BeginHorizontal(UnityEditor.EditorStyles.toolbar);

            MenuButton("File", menu =>
            {
                menu.AddItem(new UnityEngine.GUIContent("New Dialogue"), false, () =>
                {
                    var tree = DialogueAssetFactory.Create("NewDialogue");
                    ReloadAssets();
                    SelectAsset(tree);
                });
                menu.AddItem(new UnityEngine.GUIContent("New Catalog"), false, () =>
                    DialogueAssetFactory.CreateCatalog("DialogueCatalog", DialogueAssetFactory.DialogueRoot));
                menu.AddSeparator("");
                menu.AddItem(new UnityEngine.GUIContent("Save"), false, SaveAsset);
                menu.AddItem(new UnityEngine.GUIContent("Validate"), false, ValidateAsset);
            });
            MenuButton("Edit", menu =>
            {
                menu.AddItem(new UnityEngine.GUIContent("Duplicate Node"), false, () =>
                {
                    var node = _asset != null ? _asset.FindNode(_selectedNodeId) : null;
                    if (node != null) DuplicateNode(node);
                });
                menu.AddItem(new UnityEngine.GUIContent("Delete Node"), false, DeleteSelected);
                menu.AddSeparator("");
                menu.AddItem(new UnityEngine.GUIContent("Select Default Entry"), false, () =>
                {
                    var entry = _asset != null ? _asset.FirstEntry() : null;
                    if (entry != null) _selectedNodeId = entry.nodeId;
                    Repaint();
                });
            });
            MenuButton("View", menu =>
            {
                menu.AddItem(new UnityEngine.GUIContent("Fit Graph"), false, FitView);
                menu.AddItem(new UnityEngine.GUIContent("Show Grid"), _showGrid, () => { _showGrid = !_showGrid; Repaint(); });
                menu.AddItem(new UnityEngine.GUIContent("Show Minimap"), _showMinimap, () => { _showMinimap = !_showMinimap; Repaint(); });
                menu.AddItem(new UnityEngine.GUIContent("Reset Zoom"), false, () => { _zoom = 1f; FitView(); });
            });
            MenuButton("Test", menu =>
            {
                menu.AddItem(new UnityEngine.GUIContent("Run Entry"), false, () => StartTest(false));
                menu.AddItem(new UnityEngine.GUIContent("Run Selected"), false, () => StartTest(true));
                menu.AddItem(new UnityEngine.GUIContent("Stop"), false, StopTest);
            });

            UnityEngine.GUILayout.Space(10f);
            var hasAsset = _asset != null;
            var prevEnabled = UnityEngine.GUI.enabled;
            UnityEngine.GUI.enabled = hasAsset;

            var oldBg = UnityEngine.GUI.backgroundColor;
            UnityEngine.GUI.backgroundColor = new UnityEngine.Color(0.18f, 0.42f, 0.30f);
            if (UnityEngine.GUILayout.Button(_testMode ? "■ Stop" : "▶ Run Entry",
                    UnityEditor.EditorStyles.toolbarButton, UnityEngine.GUILayout.Width(78f)))
            {
                if (_testMode) StopTest();
                else StartTest(false);
            }
            UnityEngine.GUI.backgroundColor = oldBg;

            if (UnityEngine.GUILayout.Button("Validate", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(64f)))
                ValidateAsset();
            if (UnityEngine.GUILayout.Button("Save", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(48f)))
                SaveAsset();
            if (UnityEngine.GUILayout.Button("＋ New", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(58f)))
            {
                var tree = DialogueAssetFactory.Create("NewDialogue");
                ReloadAssets();
                SelectAsset(tree);
            }

            UnityEngine.GUI.enabled = prevEnabled;
            UnityEngine.GUILayout.Space(10f);
            UnityEngine.GUILayout.Label(hasAsset ? "Assets / HYC / Dialogue / " + _asset.name : "(无对话)",
                UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.FlexibleSpace();

            if (UnityEngine.GUILayout.Button("−", UnityEditor.EditorStyles.toolbarButton, UnityEngine.GUILayout.Width(22f)))
            {
                _zoom = UnityEngine.Mathf.Clamp(_zoom * 0.9f, 0.3f, 2.2f);
                Repaint();
            }
            UnityEngine.GUILayout.Label(UnityEngine.Mathf.RoundToInt(_zoom * 100f) + "%",
                UnityEditor.EditorStyles.miniLabel, UnityEngine.GUILayout.Width(42f));
            if (UnityEngine.GUILayout.Button("+", UnityEditor.EditorStyles.toolbarButton, UnityEngine.GUILayout.Width(22f)))
            {
                _zoom = UnityEngine.Mathf.Clamp(_zoom * 1.1f, 0.3f, 2.2f);
                Repaint();
            }
            if (UnityEngine.GUILayout.Button("Fit", UnityEditor.EditorStyles.toolbarButton, UnityEngine.GUILayout.Width(36f)))
                FitView();

            UnityEngine.GUILayout.EndHorizontal();
            UnityEngine.GUILayout.EndArea();
        }

        private void MenuButton(string label, System.Action<UnityEditor.GenericMenu> build)
        {
            if (!UnityEngine.GUILayout.Button(label, UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(44f))) return;
            var menu = new UnityEditor.GenericMenu();
            build(menu);
            menu.ShowAsContext();
        }

        private void SaveAsset()
        {
            if (_asset == null) return;
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log("[Dialogue] 已保存: " + _asset.name);
        }

        private void ValidateAsset()
        {
            if (_asset == null) return;
            _issues = DialogueValidator.Validate(_asset);
            Repaint();
        }

        // ==================== 左栏 ====================

        private void DrawAssetList(UnityEngine.Rect rect)
        {
            UnityEditor.EditorGUI.DrawRect(rect, new UnityEngine.Color(0.15f, 0.15f, 0.16f));
            UnityEngine.GUILayout.BeginArea(new UnityEngine.Rect(rect.x + 6f, rect.y + 6f, rect.width - 12f, rect.height - 12f));

            UnityEngine.GUILayout.Label("对话资源", UnityEditor.EditorStyles.boldLabel);
            _search = UnityEditor.EditorGUILayout.TextField(_search, UnityEditor.EditorStyles.toolbarSearchField);

            if (UnityEngine.GUILayout.Button("＋ 新建对话", UnityEditor.EditorStyles.toolbarButton))
            {
                var tree = DialogueAssetFactory.Create("NewDialogue");
                ReloadAssets();
                SelectAsset(tree);
            }

            _assetScroll = UnityEditor.EditorGUILayout.BeginScrollView(_assetScroll,
                UnityEngine.GUILayout.ExpandHeight(true));

            // 按文件夹分组，像 BT 编辑器的资源树，而不是平铺资产名。
            var groups = new System.Collections.Generic.Dictionary<string,
                System.Collections.Generic.List<DialogueTreeAsset>>();
            for (var i = 0; i < _assets.Count; i++)
            {
                var item = _assets[i];
                if (item == null) continue;
                if (!string.IsNullOrEmpty(_search)
                    && item.name.IndexOf(_search, System.StringComparison.OrdinalIgnoreCase) < 0
                    && (item.displayName == null || item.displayName.IndexOf(_search, System.StringComparison.OrdinalIgnoreCase) < 0))
                    continue;

                var folder = string.IsNullOrEmpty(item.group) ? "未归档" : item.group;

                if (!groups.TryGetValue(folder, out var list))
                {
                    list = new System.Collections.Generic.List<DialogueTreeAsset>();
                    groups[folder] = list;
                }
                list.Add(item);
            }

            var folders = new System.Collections.Generic.List<string>(groups.Keys);
            folders.Sort((a, b) =>
            {
                if (a == "未归档") return 1;
                if (b == "未归档") return -1;
                return System.String.CompareOrdinal(a, b);
            });
            for (var f = 0; f < folders.Count; f++)
            {
                var folder = folders[f];
                var list = groups[folder];
                var open = !_collapsedFolders.Contains(folder);
                var nextOpen = UnityEditor.EditorGUILayout.Foldout(open, folder + "  (" + list.Count + ")", true);
                if (nextOpen != open)
                {
                    if (nextOpen) _collapsedFolders.Remove(folder);
                    else _collapsedFolders.Add(folder);
                }
                if (!nextOpen) continue;

                for (var i = 0; i < list.Count; i++)
                {
                    var item = list[i];
                    var selected = item == _asset;
                    var name = string.IsNullOrEmpty(item.displayName) ? item.name : item.displayName;
                    var count = item.nodes != null ? item.nodes.Count : 0;
                    UnityEngine.GUILayout.BeginHorizontal();
                    UnityEngine.GUILayout.Space(10f);
                    var label = (selected ? "▶ " : "   ") + name + "   [" + count + "]";
                    if (UnityEngine.GUILayout.Button(label,
                            selected ? UnityEditor.EditorStyles.boldLabel : UnityEditor.EditorStyles.label))
                        SelectAsset(item);
                    UnityEngine.GUILayout.EndHorizontal();
                }
            }

            UnityEditor.EditorGUILayout.EndScrollView();
            UnityEngine.GUILayout.EndArea();
        }

        // ==================== 画布 ====================

        private void DrawCanvas(UnityEngine.Rect rect)
        {
            _canvasRect = rect;
            UnityEditor.EditorGUI.DrawRect(rect, HYC.Framework.BT.Editor.BTEditorStyles.CanvasBg);
            if (_showGrid) DrawGrid();

            DrawEdges();
            DrawNodes();
            DrawConnectionPreview();
            if (_showMinimap) DrawMinimap();
            else _minimapRect = UnityEngine.Rect.zero;
            HandleCanvasInput();

            // 标题/提示画在最后，覆盖越界节点
            UnityEngine.GUI.Label(new UnityEngine.Rect(rect.x + 10f, rect.y + 6f,
                    rect.width - 20f, 16f),
                "拖节点 · 中键/空白拖平移 · 滚轮缩放 · 从端口拖到目标节点连线",
                UnityEditor.EditorStyles.miniLabel);
        }

        private void DrawMinimap()
        {
            const float W = 180f;
            const float H = 112f;
            _minimapRect = new UnityEngine.Rect(_canvasRect.xMax - W - 14f,
                _canvasRect.yMax - H - 14f, W, H);
            if (_minimapRect.width < 80f || _minimapRect.height < 60f) return;

            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(_minimapRect.x - 1f, _minimapRect.y - 1f,
                _minimapRect.width + 2f, _minimapRect.height + 2f), new UnityEngine.Color(0.22f, 0.23f, 0.26f));
            UnityEditor.EditorGUI.DrawRect(_minimapRect, new UnityEngine.Color(0.055f, 0.06f, 0.075f));
            UnityEngine.GUI.Label(new UnityEngine.Rect(_minimapRect.x + 7f, _minimapRect.y + 3f,
                _minimapRect.width - 14f, 12f), "MINIMAP", UnityEditor.EditorStyles.miniLabel);

            if (_asset == null || _asset.nodes == null || _asset.nodes.Count == 0) return;
            var viewMin = ScreenToWorld(_canvasRect.min);
            var viewMax = ScreenToWorld(_canvasRect.max);
            var min = viewMin;
            var max = viewMax;
            for (var i = 0; i < _asset.nodes.Count; i++)
            {
                var n = _asset.nodes[i];
                if (n == null) continue;
                min = UnityEngine.Vector2.Min(min, n.position);
                max = UnityEngine.Vector2.Max(max, n.position + new UnityEngine.Vector2(GetNodeWidth(n), GetNodeHeight(n)));
            }
            // 与 BT minimap 一样：节点 + 当前视口一起参与映射边界，视口框才会随缩放变化。
            min -= new UnityEngine.Vector2(25f, 25f);
            max += new UnityEngine.Vector2(25f, 25f);
            var size = max - min;
            var content = new UnityEngine.Rect(_minimapRect.x + 8f, _minimapRect.y + 17f,
                _minimapRect.width - 16f, _minimapRect.height - 24f);
            var scale = UnityEngine.Mathf.Min(content.width / UnityEngine.Mathf.Max(1f, size.x),
                content.height / UnityEngine.Mathf.Max(1f, size.y));
            var offset = new UnityEngine.Vector2(
                content.x + (content.width - size.x * scale) * 0.5f,
                content.y + (content.height - size.y * scale) * 0.5f);
            _minimapWorldMin = min;
            _minimapOrigin = offset;
            _minimapScale = scale;
            System.Func<UnityEngine.Vector2, UnityEngine.Vector2> map =
                p => offset + (p - min) * scale;

            for (var i = 0; i < _asset.nodes.Count; i++)
            {
                var n = _asset.nodes[i];
                if (n == null) continue;
                var a = map(n.position);
                var b = map(n.position + new UnityEngine.Vector2(GetNodeWidth(n), GetNodeHeight(n)));
                UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(a.x, a.y,
                    UnityEngine.Mathf.Max(2f, b.x - a.x), UnityEngine.Mathf.Max(2f, b.y - a.y)),
                    KindColor(n.kind));
            }

            // 当前视口：画布可视区反算到图坐标，映射到 minimap。
            var va = map(viewMin);
            var vb = map(viewMax);
            // 视口框必须裁在 minimap 内容区里：画布视野比图大时不能画到画布中央。
            var x0 = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Min(va.x, vb.x), content.x, content.xMax);
            var y0 = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Min(va.y, vb.y), content.y, content.yMax);
            var x1 = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Max(va.x, vb.x), content.x, content.xMax);
            var y1 = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.Max(va.y, vb.y), content.y, content.yMax);
            var view = new UnityEngine.Rect(x0, y0, UnityEngine.Mathf.Max(2f, x1 - x0),
                UnityEngine.Mathf.Max(2f, y1 - y0));
            var col = new UnityEngine.Color(0.43f, 0.66f, 1f, 0.85f);
            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(view.x, view.y, view.width, 1f), col);
            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(view.x, view.yMax - 1f, view.width, 1f), col);
            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(view.x, view.y, 1f, view.height), col);
            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(view.xMax - 1f, view.y, 1f, view.height), col);
        }

        private void DrawGrid()
        {
            var spacing = 22f * _zoom;
            if (spacing < 8f) return;

            // HTML 原型：22px 点阵 + 88px 细线。点阵在低缩放下省略，避免糊成一片。
            if (spacing >= 12f)
            {
                var dot = new UnityEngine.Color(1f, 1f, 1f, 0.055f);
                var startX = _canvasRect.x + UnityEngine.Mathf.Repeat(_pan.x, spacing);
                var startY = _canvasRect.y + UnityEngine.Mathf.Repeat(_pan.y, spacing);
                for (var x = startX; x < _canvasRect.xMax; x += spacing)
                {
                    for (var y = startY; y < _canvasRect.yMax; y += spacing)
                        UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(x, y, 1f, 1f), dot);
                }
            }

            var lineSpacing = 88f * _zoom;
            if (lineSpacing < 24f) return;
            var line = new UnityEngine.Color(1f, 1f, 1f, 0.022f);
            var lineX = _canvasRect.x + UnityEngine.Mathf.Repeat(_pan.x, lineSpacing);
            var lineY = _canvasRect.y + UnityEngine.Mathf.Repeat(_pan.y, lineSpacing);
            for (var x = lineX; x < _canvasRect.xMax; x += lineSpacing)
                UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(x, _canvasRect.y, 1f, _canvasRect.height), line);
            for (var y = lineY; y < _canvasRect.yMax; y += lineSpacing)
                UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(_canvasRect.x, y, _canvasRect.width, 1f), line);
        }

        private void DrawEdges()
        {
            if (_asset.edges == null) return;
            for (var i = 0; i < _asset.edges.Count; i++)
            {
                var edge = _asset.edges[i];
                if (edge == null) continue;
                var from = _asset.FindNode(edge.fromNodeId);
                var to = _asset.FindNode(edge.toNodeId);
                if (from == null || to == null) continue;

                var startWorld = GetOutputPortWorld(from, edge.fromPort);
                var endWorld = new UnityEngine.Vector2(to.position.x, to.position.y + GetNodeHeight(to) * 0.5f);
                var start = WorldToScreen(startWorld);
                var end = WorldToScreen(endWorld);

                // 越界连线不画：节点/边都在画布内，避免画到工具栏或左右面板上。
                if (!_canvasRect.Contains(start) || !_canvasRect.Contains(end)) continue;

                var hot = _selectedNodeId == from.nodeId || _selectedNodeId == to.nodeId;
                var color = hot
                    ? HYC.Framework.BT.Editor.BTEditorStyles.Accent
                    : new UnityEngine.Color(0.46f, 0.52f, 0.62f);

                // HTML 原型：M a C a+dx, b-dx, b；dx = max(46, |b.x-a.x| * 0.42)。
                var dx = UnityEngine.Mathf.Max(46f, UnityEngine.Mathf.Abs(end.x - start.x) * 0.42f);
                var width = hot ? 2.8f : 2.4f;
                var shadow = new UnityEngine.Vector2(2f, 3f);
                UnityEditor.Handles.DrawBezier(
                    new UnityEngine.Vector3(start.x + shadow.x, start.y + shadow.y, 0f),
                    new UnityEngine.Vector3(end.x + shadow.x, end.y + shadow.y, 0f),
                    new UnityEngine.Vector3(start.x + shadow.x + dx, start.y + shadow.y, 0f),
                    new UnityEngine.Vector3(end.x + shadow.x - dx, end.y + shadow.y, 0f),
                    new UnityEngine.Color(0f, 0f, 0f, 0.28f),
                    HYC.Framework.BT.Editor.BTEditorStyles.BezierTexture, width + 2f);
                UnityEditor.Handles.color = color;
                UnityEditor.Handles.DrawBezier(
                    new UnityEngine.Vector3(start.x, start.y, 0f),
                    new UnityEngine.Vector3(end.x, end.y, 0f),
                    new UnityEngine.Vector3(start.x + dx, start.y, 0f),
                    new UnityEngine.Vector3(end.x - dx, end.y, 0f),
                    color, HYC.Framework.BT.Editor.BTEditorStyles.BezierTexture,
                    width);
                UnityEditor.Handles.DrawSolidDisc(new UnityEngine.Vector3(end.x, end.y, 0f),
                    UnityEngine.Vector3.forward, 2.6f * _zoom);
            }
            UnityEditor.Handles.color = UnityEngine.Color.white;
        }

        private void DrawNodes()
        {
            for (var i = 0; i < _asset.nodes.Count; i++)
            {
                var node = _asset.nodes[i];
                if (node == null) continue;
                DrawNode(node);
            }
        }

        private void DrawNode(DialogueNodeData node)
        {
            var rect = GetNodeRect(node);
            // 只画完整落在画布内的节点：避免节点/文字越界盖到工具栏和左右面板上。
            if (!_canvasRect.Contains(rect.min) || !_canvasRect.Contains(rect.max)) return;

            var selected = node.nodeId == _selectedNodeId;
            var testing = _testMode && node.nodeId == _testNodeId;
            var kindColor = KindColor(node.kind);
            var border = testing
                ? new UnityEngine.Color(0.85f, 0.70f, 0.36f)
                : selected ? HYC.Framework.BT.Editor.BTEditorStyles.Accent
                : HYC.Framework.BT.Editor.BTEditorStyles.NodeBorder;

            // 圆角卡 + 左侧色条 + 30px 头部，对应 HTML 原型的 .node/.stripe/.head。
            HYC.Framework.BT.Editor.BTEditorStyles.DrawRoundedCard(
                rect, border, HYC.Framework.BT.Editor.BTEditorStyles.NodeBg, selected || testing ? 2f : 1f);
            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(rect.x, rect.y, 4f * _zoom, rect.height), kindColor);

            var headerH = 30f * _zoom;
            UnityEditor.EditorGUI.DrawRect(
                new UnityEngine.Rect(rect.x + 4f * _zoom, rect.y + headerH, rect.width - 4f * _zoom, 1f),
                new UnityEngine.Color(0.13f, 0.15f, 0.18f));

            var glyph = new UnityEngine.Rect(rect.x + 13f * _zoom, rect.y + 7f * _zoom, 17f * _zoom, 17f * _zoom);
            HYC.Framework.BT.Editor.BTEditorStyles.DrawCircle(glyph.center, 17f * _zoom,
                new UnityEngine.Color(kindColor.r, kindColor.g, kindColor.b, 0.18f));
            var oldColor = UnityEngine.GUI.color;
            UnityEngine.GUI.color = kindColor;
            UnityEngine.GUI.Label(glyph, KindGlyph(node.kind), ScaledStyle(UnityEditor.EditorStyles.boldLabel, _zoom));
            UnityEngine.GUI.color = oldColor;

            var titleX = rect.x + 37f * _zoom;
            UnityEngine.GUI.Label(new UnityEngine.Rect(titleX, rect.y + 3f * _zoom,
                    rect.width - 44f * _zoom, 16f * _zoom),
                string.IsNullOrEmpty(node.title) ? KindName(node.kind) : node.title,
                ScaledStyle(UnityEditor.EditorStyles.boldLabel, _zoom));
            UnityEngine.GUI.Label(new UnityEngine.Rect(titleX, rect.y + 17f * _zoom,
                    rect.width - 44f * _zoom, 12f * _zoom),
                KindCode(node.kind) + " · #" + ShortId(node.nodeId),
                ScaledStyle(UnityEditor.EditorStyles.miniLabel, _zoom));
            var body = new UnityEngine.Rect(rect.x + 13f * _zoom, rect.y + 34f * _zoom,
                rect.width - 24f * _zoom, rect.height - 38f * _zoom);
            DrawNodeBody(node, body);

            // 输入端口（入口节点没有输入）；输出端口按 choice/random/condition 的语义端口横向展开。
            if (node.kind != DialogueNodeKind.Entry)
            {
                var input = WorldToScreen(new UnityEngine.Vector2(node.position.x,
                    node.position.y + GetNodeHeight(node) * 0.5f));
                HYC.Framework.BT.Editor.BTEditorStyles.DrawPortDot(input, 11f * _zoom,
                    new UnityEngine.Color(0.35f, 0.39f, 0.46f),
                    HYC.Framework.BT.Editor.BTEditorStyles.NodeBg);
            }

            var ports = GetOutputPorts(node);
            for (var i = 0; i < ports.Count; i++)
            {
                var p = WorldToScreen(ports[i].world);
                HYC.Framework.BT.Editor.BTEditorStyles.DrawPortDot(p, 11f * _zoom, kindColor,
                    HYC.Framework.BT.Editor.BTEditorStyles.NodeBg);
                if (!string.IsNullOrEmpty(ports[i].label))
                    UnityEngine.GUI.Label(new UnityEngine.Rect(p.x + 8f * _zoom, p.y - 7f * _zoom,
                            52f * _zoom, 14f * _zoom), ports[i].label,
                        ScaledStyle(UnityEditor.EditorStyles.miniLabel, _zoom));
            }
        }

        private void DrawNodeBody(DialogueNodeData node, UnityEngine.Rect body)
        {
            var mini = ScaledStyle(UnityEditor.EditorStyles.miniLabel, _zoom);
            var wrap = ScaledStyle(UnityEditor.EditorStyles.wordWrappedMiniLabel, _zoom);
            switch (node.kind)
            {
                case DialogueNodeKind.Entry:
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y, body.width, 14f),
                        "[entry] " + EntryTagOf(node), mini);
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y + 16f, body.width, 30f),
                        "从这里开始；多个入口由 tag 选择", wrap);
                    break;

                case DialogueNodeKind.Line:
                {
                    var speaker = string.IsNullOrEmpty(node.speakerName) ? "旁白" : node.speakerName;
                    var oldSpeakerColor = UnityEngine.GUI.color;
                    UnityEngine.GUI.color = new UnityEngine.Color(0.86f, 0.72f, 0.40f);
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y, body.width, 14f),
                        speaker, ScaledStyle(UnityEditor.EditorStyles.boldLabel, _zoom));
                    UnityEngine.GUI.color = oldSpeakerColor;
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y + 16f, body.width, 34f),
                        NodeSummary(node), wrap);
                    if (!string.IsNullOrEmpty(node.locKey))
                        UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y + 50f, body.width, 12f),
                            node.locKey, mini);
                    break;
                }

                case DialogueNodeKind.Choice:
                {
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y, body.width, 14f),
                        string.IsNullOrEmpty(node.fallbackText) ? "等待选择" : node.fallbackText, mini);
                    if (node.choices == null) break;
                    for (var i = 0; i < node.choices.Count; i++)
                    {
                        var c = node.choices[i];
                        if (c == null) continue;
                        var y = body.y + 18f + i * 24f;
                        var dot = new UnityEngine.Rect(body.x, y + 2f, 14f, 14f);
                        HYC.Framework.BT.Editor.BTEditorStyles.DrawCircle(dot.center, 14f,
                            new UnityEngine.Color(0.16f, 0.18f, 0.22f));
                        UnityEngine.GUI.Label(dot, (i + 1).ToString(), mini);
                        UnityEngine.GUI.Label(new UnityEngine.Rect(body.x + 20f, y, body.width - 24f, 18f),
                            ChoiceText(c), mini);
                    }
                    break;
                }

                case DialogueNodeKind.Condition:
                {
                    UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(body.x, body.y, body.width, 24f),
                        new UnityEngine.Color(0.06f, 0.11f, 0.10f));
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x + 6f, body.y + 3f, body.width - 12f, 18f),
                        NodeSummary(node), mini);
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y + 30f, body.width, 14f),
                        "是 / 否：按条件结果立即走", mini);
                    break;
                }

                case DialogueNodeKind.Action:
                {
                    if (node.effects == null || node.effects.Count == 0)
                    {
                        UnityEngine.GUI.Label(body, "（无效果）", mini);
                        break;
                    }
                    for (var i = 0; i < node.effects.Count; i++)
                    {
                        var e = node.effects[i];
                        if (e == null) continue;
                        UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y + i * 20f, body.width, 16f),
                            e.command + "  " + e.key, mini);
                    }
                    break;
                }

                case DialogueNodeKind.Jump:
                    UnityEngine.GUI.Label(body, "子对话 #" + node.targetDialogueId + " / " + node.targetEntry, mini);
                    break;

                case DialogueNodeKind.Random:
                {
                    UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y, body.width, 14f),
                        "按权重随机出口", mini);
                    if (node.randomOptions == null) break;
                    for (var i = 0; i < node.randomOptions.Count; i++)
                    {
                        var o = node.randomOptions[i];
                        if (o == null) continue;
                        UnityEngine.GUI.Label(new UnityEngine.Rect(body.x, body.y + 18f + i * 24f, body.width, 18f),
                            o.optionId + "   weight " + o.weight, mini);
                    }
                    break;
                }

                default:
                    UnityEngine.GUI.Label(body, "result: " + node.resultTag, mini);
                    break;
            }
        }

        private string EntryTagOf(DialogueNodeData node)
        {
            if (_asset == null || _asset.entries == null) return "default";
            for (var i = 0; i < _asset.entries.Count; i++)
            {
                var e = _asset.entries[i];
                if (e != null && e.nodeId == node.nodeId) return string.IsNullOrEmpty(e.tag) ? "default" : e.tag;
            }
            return "default";
        }

        private static string ShortId(long id)
        {
            var s = System.Math.Abs(id).ToString();
            return s.Length <= 4 ? s : s.Substring(s.Length - 4);
        }

        private static UnityEngine.GUIStyle ScaledStyle(UnityEngine.GUIStyle baseStyle, float scale)
        {
            var style = new UnityEngine.GUIStyle(baseStyle);
            var baseSize = baseStyle.fontSize > 0 ? baseStyle.fontSize : 11;
            style.fontSize = UnityEngine.Mathf.Max(8, UnityEngine.Mathf.RoundToInt(baseSize * scale));
            style.clipping = UnityEngine.TextClipping.Clip;
            return style;
        }

        private static string KindCode(DialogueNodeKind kind)
        {
            switch (kind)
            {
                case DialogueNodeKind.Entry: return "ENTRY";
                case DialogueNodeKind.Line: return "LINE";
                case DialogueNodeKind.Choice: return "CHOICE";
                case DialogueNodeKind.Condition: return "CONDITION";
                case DialogueNodeKind.Action: return "ACTION";
                case DialogueNodeKind.Jump: return "JUMP";
                case DialogueNodeKind.Random: return "RANDOM";
                default: return "END";
            }
        }

        private static string KindGlyph(DialogueNodeKind kind)
        {
            switch (kind)
            {
                case DialogueNodeKind.Entry: return "E";
                case DialogueNodeKind.Line: return "L";
                case DialogueNodeKind.Choice: return "C";
                case DialogueNodeKind.Condition: return "?";
                case DialogueNodeKind.Action: return "A";
                case DialogueNodeKind.Jump: return "J";
                case DialogueNodeKind.Random: return "R";
                default: return "■";
            }
        }

        private void DrawConnectionPreview()
        {
            if (_connectFromNode == 0 || string.IsNullOrEmpty(_connectPort)) return;
            var from = _asset.FindNode(_connectFromNode);
            if (from == null) return;
            var start = WorldToScreen(GetOutputPortWorld(from, _connectPort));
            var end = _connectMouse;
            var dx = UnityEngine.Mathf.Max(46f, UnityEngine.Mathf.Abs(end.x - start.x) * 0.42f);
            UnityEditor.Handles.color = HYC.Framework.BT.Editor.BTEditorStyles.Accent;
            UnityEditor.Handles.DrawBezier(
                new UnityEngine.Vector3(start.x, start.y, 0f),
                new UnityEngine.Vector3(end.x, end.y, 0f),
                new UnityEngine.Vector3(start.x + dx, start.y, 0f),
                new UnityEngine.Vector3(end.x - dx, end.y, 0f),
                HYC.Framework.BT.Editor.BTEditorStyles.Accent,
                HYC.Framework.BT.Editor.BTEditorStyles.BezierTexture, 2f);
            UnityEditor.Handles.color = UnityEngine.Color.white;
        }

        private void HandleCanvasInput()
        {
            var e = UnityEngine.Event.current;
            if (e == null) return;
            if (_minimapRect.Contains(e.mousePosition))
            {
                if (e.type == UnityEngine.EventType.MouseDown && e.button == 0 && _minimapScale > 0.0001f)
                {
                    var world = _minimapWorldMin + (e.mousePosition - _minimapOrigin) / _minimapScale;
                    _pan = new UnityEngine.Vector2(_canvasRect.width * 0.5f, _canvasRect.height * 0.5f) - world * _zoom;
                    e.Use();
                    Repaint();
                }
                return;
            }
            var inside = _canvasRect.Contains(e.mousePosition);

            if (e.type == UnityEngine.EventType.ScrollWheel && inside)
            {
                var old = _zoom;
                _zoom = UnityEngine.Mathf.Clamp(_zoom * (e.delta.y > 0f ? 0.9f : 1.1f), 0.3f, 2.2f);
                var local = e.mousePosition - _canvasRect.position;
                _pan = local - (local - _pan) * (_zoom / old);
                e.Use();
                Repaint();
                return;
            }

            if (e.type == UnityEngine.EventType.ContextClick && inside)
            {
                ShowContextMenuAt(e.mousePosition);
                e.Use();
                return;
            }

            if (e.type == UnityEngine.EventType.MouseDown && inside)
            {
                if (e.button == 1)
                {
                    ShowContextMenuAt(e.mousePosition);
                    e.Use();
                    return;
                }

                if (e.button == 2)
                {
                    _panning = true;
                    _panStart = e.mousePosition;
                    _panOrigin = _pan;
                    e.Use();
                    return;
                }

                if (e.button == 0)
                {
                    var port = HitOutputPort(e.mousePosition);
                    if (port != null)
                    {
                        _connectFromNode = port.Item1;
                        _connectPort = port.Item2;
                        _connectMouse = e.mousePosition;
                        e.Use();
                        return;
                    }

                    var node = GetNodeAt(e.mousePosition);
                    if (node != null)
                    {
                        _selectedNodeId = node.nodeId;
                        _inspectorScroll = UnityEngine.Vector2.zero;
                        if (e.clickCount == 2)
                        {
                            StartTest(true);
                            e.Use();
                            return;
                        }

                        _dragging = true;
                        _dragNodeId = node.nodeId;
                        var world = ScreenToWorld(e.mousePosition);
                        _dragOffset = world - node.position;
                        UnityEditor.Undo.RecordObject(_asset, "Move Dialogue Node");
                        e.Use();
                        Repaint();
                        return;
                    }

                    _selectedNodeId = 0;
                    _panning = true;
                    _panStart = e.mousePosition;
                    _panOrigin = _pan;
                    e.Use();
                    Repaint();
                    return;
                }
            }

            if (e.type == UnityEngine.EventType.MouseDrag)
            {
                if (_dragging)
                {
                    var node = _asset.FindNode(_dragNodeId);
                    if (node != null)
                    {
                        node.position = ScreenToWorld(e.mousePosition) - _dragOffset;
                        UnityEditor.EditorUtility.SetDirty(_asset);
                        e.Use();
                        Repaint();
                    }
                    return;
                }

                if (_panning)
                {
                    _pan = _panOrigin + (e.mousePosition - _panStart);
                    e.Use();
                    Repaint();
                    return;
                }

                if (_connectFromNode != 0 && !string.IsNullOrEmpty(_connectPort))
                {
                    _connectMouse = e.mousePosition;
                    e.Use();
                    Repaint();
                    return;
                }
            }

            if (e.type == UnityEngine.EventType.MouseUp)
            {
                if (_connectFromNode != 0 && !string.IsNullOrEmpty(_connectPort))
                {
                    var target = GetNodeAt(e.mousePosition);
                    if (target != null && target.nodeId != _connectFromNode)
                        AddEdge(_connectFromNode, _connectPort, target.nodeId);

                    _connectFromNode = 0;
                    _connectPort = null;
                    e.Use();
                    Repaint();
                    return;
                }

                if (_dragging)
                {
                    _dragging = false;
                    _dragNodeId = 0;
                    UnityEditor.AssetDatabase.SaveAssets();
                    e.Use();
                    return;
                }

                if (_panning)
                {
                    _panning = false;
                    e.Use();
                    return;
                }
            }

            if (e.type == UnityEngine.EventType.KeyDown && inside)
            {
                if (e.keyCode == UnityEngine.KeyCode.Delete && UnityEngine.GUIUtility.keyboardControl == 0)
                {
                    DeleteSelected();
                    e.Use();
                }
                else if (e.keyCode == UnityEngine.KeyCode.Escape)
                {
                    _connectFromNode = 0;
                    _connectPort = null;
                    Repaint();
                }
            }
        }

        private void ShowContextMenuAt(UnityEngine.Vector2 mouse)
        {
            var node = GetNodeAt(mouse);
            if (node == null)
            {
                ShowAddMenu(ScreenToWorld(mouse));
                return;
            }

            _selectedNodeId = node.nodeId;
            _inspectorScroll = UnityEngine.Vector2.zero;
            var menu = new UnityEditor.GenericMenu();
            menu.AddItem(new UnityEngine.GUIContent("从该节点试运行"), false, () => StartTest(true));
            menu.AddItem(new UnityEngine.GUIContent("复制节点"), false, () => DuplicateNode(node));
            menu.AddSeparator("");
            menu.AddItem(new UnityEngine.GUIContent("删除节点"), false, DeleteSelected);
            menu.ShowAsContext();
        }

        private void DuplicateNode(DialogueNodeData source)
        {
            if (source == null) return;
            UnityEditor.Undo.RecordObject(_asset, "Duplicate Dialogue Node");
            var copy = new DialogueNodeData
            {
                nodeId = DialogueAssetFactory.NextNodeId(_asset),
                kind = source.kind,
                title = source.title + " 副本",
                note = source.note,
                position = source.position + new UnityEngine.Vector2(36f, 36f),
                speakerId = source.speakerId,
                speakerName = source.speakerName,
                locKey = source.locKey,
                fallbackText = source.fallbackText,
                voice = source.voice,
                portrait = source.portrait,
                targetDialogueId = source.targetDialogueId,
                targetEntry = source.targetEntry,
                resultTag = source.resultTag,
            };
            if (source.choices != null)
            {
                for (var i = 0; i < source.choices.Count; i++)
                {
                    var c = source.choices[i];
                    if (c == null) continue;
                    copy.choices.Add(new DialogueChoiceData
                    {
                        choiceId = c.choiceId + "_copy" + i,
                        locKey = c.locKey,
                        fallbackText = c.fallbackText,
                    });
                }
            }
            if (source.conditions != null) copy.conditions.AddRange(source.conditions);
            if (source.effects != null) copy.effects.AddRange(source.effects);
            if (source.randomOptions != null)
            {
                for (var i = 0; i < source.randomOptions.Count; i++)
                {
                    var o = source.randomOptions[i];
                    if (o == null) continue;
                    copy.randomOptions.Add(new DialogueRandomOptionData
                    {
                        optionId = o.optionId + "_copy" + i,
                        weight = o.weight,
                    });
                }
            }

            _asset.nodes.Add(copy);
            _selectedNodeId = copy.nodeId;
            UnityEditor.EditorUtility.SetDirty(_asset);
        }

        private void ShowAddMenu(UnityEngine.Vector2 world)
        {
            var menu = new UnityEditor.GenericMenu();
            AddMenuItem(menu, "台词 Line", world, DialogueNodeKind.Line);
            AddMenuItem(menu, "选项 Choice", world, DialogueNodeKind.Choice);
            AddMenuItem(menu, "条件 Condition", world, DialogueNodeKind.Condition);
            AddMenuItem(menu, "效果 Action", world, DialogueNodeKind.Action);
            AddMenuItem(menu, "跳转 Jump", world, DialogueNodeKind.Jump);
            AddMenuItem(menu, "随机 Random", world, DialogueNodeKind.Random);
            AddMenuItem(menu, "结束 End", world, DialogueNodeKind.End);
            menu.AddSeparator("");
            menu.AddItem(new UnityEngine.GUIContent("入口 Entry"), false, () => AddNode(DialogueNodeKind.Entry, world));
            menu.ShowAsContext();
        }

        private void AddMenuItem(UnityEditor.GenericMenu menu, string label, UnityEngine.Vector2 world,
            DialogueNodeKind kind)
        {
            menu.AddItem(new UnityEngine.GUIContent(label), false, () => AddNode(kind, world));
        }

        private void AddNode(DialogueNodeKind kind, UnityEngine.Vector2 world)
        {
            _asset.EnsureLists();
            UnityEditor.Undo.RecordObject(_asset, "Add Dialogue Node");
            var node = new DialogueNodeData
            {
                nodeId = DialogueAssetFactory.NextNodeId(_asset),
                kind = kind,
                position = world,
                title = KindName(kind),
            };

            switch (kind)
            {
                case DialogueNodeKind.Entry:
                    node.title = "入口";
                    var tag = _asset.FindEntry("default") == null ? "default" : "entry_" + node.nodeId;
                    _asset.entries.Add(new DialogueEntryData { tag = tag, nodeId = node.nodeId });
                    break;
                case DialogueNodeKind.Line:
                    node.title = "台词";
                    node.speakerName = "NPC";
                    node.fallbackText = "新台词。";
                    break;
                case DialogueNodeKind.Choice:
                    node.title = "选项";
                    node.fallbackText = "你怎么回答？";
                    node.choices.Add(new DialogueChoiceData
                    {
                        choiceId = "opt_1",
                        fallbackText = "选项 1",
                    });
                    node.choices.Add(new DialogueChoiceData
                    {
                        choiceId = "opt_2",
                        fallbackText = "选项 2",
                    });
                    break;
                case DialogueNodeKind.Condition:
                    node.title = "条件";
                    node.conditions.Add(new DialogueClauseData
                    {
                        source = "flag",
                        key = "mara_rep",
                        op = DialogueCompareOp.GreaterOrEqual,
                        value = 10,
                    });
                    break;
                case DialogueNodeKind.Action:
                    node.title = "效果";
                    node.effects.Add(new DialogueEffectData
                    {
                        command = "setFlag",
                        key = "north_known",
                        value = 1,
                    });
                    break;
                case DialogueNodeKind.Jump:
                    node.title = "跳转";
                    node.targetEntry = "default";
                    break;
                case DialogueNodeKind.Random:
                    node.title = "随机";
                    node.randomOptions.Add(new DialogueRandomOptionData { optionId = "a", weight = 1 });
                    node.randomOptions.Add(new DialogueRandomOptionData { optionId = "b", weight = 1 });
                    break;
                case DialogueNodeKind.End:
                    node.title = "结束";
                    node.resultTag = "end";
                    break;
            }

            _asset.nodes.Add(node);
            _selectedNodeId = node.nodeId;
            UnityEditor.EditorUtility.SetDirty(_asset);
            Repaint();
        }

        private void AddEdge(long fromNodeId, string port, long toNodeId)
        {
            if (fromNodeId == 0 || toNodeId == 0 || string.IsNullOrEmpty(port)) return;
            _asset.EnsureLists();
            UnityEditor.Undo.RecordObject(_asset, "Connect Dialogue Nodes");
            for (var i = _asset.edges.Count - 1; i >= 0; i--)
            {
                var e = _asset.edges[i];
                if (e != null && e.fromNodeId == fromNodeId
                    && string.Equals(e.fromPort, port, System.StringComparison.Ordinal))
                    _asset.edges.RemoveAt(i);
            }
            _asset.edges.Add(new DialogueEdgeData
            {
                fromNodeId = fromNodeId,
                fromPort = port,
                toNodeId = toNodeId,
            });
            UnityEditor.EditorUtility.SetDirty(_asset);
        }

        private void DeleteSelected()
        {
            if (_selectedNodeId == 0) return;
            _asset.EnsureLists();
            UnityEditor.Undo.RecordObject(_asset, "Delete Dialogue Node");
            for (var i = _asset.edges.Count - 1; i >= 0; i--)
            {
                var e = _asset.edges[i];
                if (e == null) continue;
                if (e.fromNodeId == _selectedNodeId || e.toNodeId == _selectedNodeId)
                    _asset.edges.RemoveAt(i);
            }
            for (var i = _asset.entries.Count - 1; i >= 0; i--)
            {
                var entry = _asset.entries[i];
                if (entry != null && entry.nodeId == _selectedNodeId) _asset.entries.RemoveAt(i);
            }
            for (var i = _asset.nodes.Count - 1; i >= 0; i--)
            {
                var n = _asset.nodes[i];
                if (n != null && n.nodeId == _selectedNodeId) _asset.nodes.RemoveAt(i);
            }
            _selectedNodeId = 0;
            UnityEditor.EditorUtility.SetDirty(_asset);
            Repaint();
        }

        // ==================== Inspector ====================

        private void DrawInspector(UnityEngine.Rect rect)
        {
            UnityEditor.EditorGUI.DrawRect(rect, new UnityEngine.Color(0.15f, 0.15f, 0.16f));
            UnityEngine.GUILayout.BeginArea(new UnityEngine.Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f));
            _inspectorScroll = UnityEditor.EditorGUILayout.BeginScrollView(_inspectorScroll);

            var so = new UnityEditor.SerializedObject(_asset);
            so.Update();
            var node = _asset.FindNode(_selectedNodeId);
            var nodeProp = FindNodeProperty(so, _selectedNodeId);

            if (node == null)
            {
                DrawDialogueHeader();
                Section("对话");
                Prop(so, "displayName", "显示名");
                Prop(so, "group", "叙事分组");
                UnityEditor.EditorGUILayout.LabelField("dialogueId", _asset.dialogueId.ToString());
                Prop(so, "entries", "入口");
                UnityEditor.EditorGUILayout.HelpBox("在画布中选中节点后，这里显示节点/选项/条件/效果/连线。",
                    UnityEditor.MessageType.Info);
            }
            else
            {
                DrawNodeHeader(node);
                Section("节点");
                Prop(nodeProp, "title");
                Prop(nodeProp, "note");
                Prop(nodeProp, "position");
                UnityEditor.EditorGUILayout.LabelField("类型", KindName(node.kind) + "  ·  " + KindCode(node.kind));

                if (node.kind == DialogueNodeKind.Line || node.kind == DialogueNodeKind.Choice)
                {
                    Section("台词");
                    Prop(nodeProp, "speakerId");
                    Prop(nodeProp, "speakerName");
                    DrawLocKey(nodeProp, so);
                    Prop(nodeProp, "fallbackText");
                    Prop(nodeProp, "voice");
                    Prop(nodeProp, "portrait");
                }

                switch (node.kind)
                {
                    case DialogueNodeKind.Choice:
                        Section("选项");
                        DrawChoiceList(node);
                        break;
                    case DialogueNodeKind.Condition:
                        Section("条件");
                        DrawClauseList(node.conditions, "条件");
                        break;
                    case DialogueNodeKind.Action:
                        Section("效果");
                        DrawEffectList(node.effects);
                        break;
                    case DialogueNodeKind.Random:
                        Section("随机出口");
                        DrawRandomList(node.randomOptions);
                        break;
                    case DialogueNodeKind.Jump:
                        Section("子对话");
                        Prop(nodeProp, "targetDialogueId");
                        Prop(nodeProp, "targetEntry");
                        break;
                    case DialogueNodeKind.End:
                        Section("结束");
                        Prop(nodeProp, "resultTag");
                        break;
                }

                DrawConnectionSection(node);
                DrawNodeStats(node);
            }

            _showDialogueInfo = UnityEditor.EditorGUILayout.Foldout(_showDialogueInfo, "对话级信息", true);
            if (_showDialogueInfo)
            {
                Prop(so, "displayName", "显示名");
                Prop(so, "group", "叙事分组");
                UnityEditor.EditorGUILayout.LabelField("dialogueId", _asset.dialogueId.ToString());
                Prop(so, "entries", "入口");
            }

            if (so.hasModifiedProperties)
            {
                UnityEditor.Undo.RecordObject(_asset, "Edit Dialogue");
                so.ApplyModifiedProperties();
                UnityEditor.EditorUtility.SetDirty(_asset);
            }

            UnityEditor.EditorGUILayout.EndScrollView();
            UnityEngine.GUILayout.EndArea();
        }

        private void DrawDialogueHeader()
        {
            var old = UnityEngine.GUI.backgroundColor;
            UnityEngine.GUI.backgroundColor = new UnityEngine.Color(0.22f, 0.26f, 0.34f);
            UnityEngine.GUILayout.BeginVertical(UnityEditor.EditorStyles.helpBox);
            UnityEngine.GUILayout.Label(_asset.displayName, UnityEditor.EditorStyles.boldLabel);
            UnityEngine.GUILayout.Label("DIALOGUE  ·  #" + ShortId(_asset.dialogueId), UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.EndVertical();
            UnityEngine.GUI.backgroundColor = old;
        }

        private void DrawNodeHeader(DialogueNodeData node)
        {
            var color = KindColor(node.kind);
            UnityEngine.GUILayout.BeginVertical(UnityEditor.EditorStyles.helpBox);
            UnityEngine.GUILayout.BeginHorizontal();
            var old = UnityEngine.GUI.backgroundColor;
            UnityEngine.GUI.backgroundColor = color;
            UnityEngine.GUILayout.Label(KindCode(node.kind), UnityEditor.EditorStyles.miniLabel,
                UnityEngine.GUILayout.Width(78f));
            UnityEngine.GUI.backgroundColor = old;
            UnityEngine.GUILayout.Label(string.IsNullOrEmpty(node.title) ? KindName(node.kind) : node.title,
                UnityEditor.EditorStyles.boldLabel);
            UnityEngine.GUILayout.FlexibleSpace();
            UnityEngine.GUILayout.Label("#" + ShortId(node.nodeId), UnityEditor.EditorStyles.miniLabel,
                UnityEngine.GUILayout.Width(40f));
            UnityEngine.GUILayout.EndHorizontal();
            UnityEngine.GUILayout.Label("kind " + KindName(node.kind), UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.EndVertical();
        }

        private static void Section(string title)
        {
            UnityEngine.GUILayout.Space(5f);
            UnityEngine.GUILayout.Label(title, UnityEditor.EditorStyles.boldLabel);
            var r = UnityEngine.GUILayoutUtility.GetLastRect();
            UnityEditor.EditorGUI.DrawRect(new UnityEngine.Rect(r.x, r.yMax + 1f, r.width, 1f),
                new UnityEngine.Color(0.24f, 0.25f, 0.28f));
        }

        private void DrawConnectionSection(DialogueNodeData node)
        {
            Section("连线");
            var ports = GetOutputPorts(node);
            if (ports.Count == 0)
            {
                UnityEditor.EditorGUILayout.LabelField("无输出端口。", UnityEditor.EditorStyles.miniLabel);
                return;
            }

            for (var i = 0; i < ports.Count; i++)
            {
                var port = ports[i];
                var edge = _asset.FindEdge(node.nodeId, port.id);
                var label = string.IsNullOrEmpty(port.label) ? port.id : port.label + "  " + port.id;
                var target = edge != null ? edge.toNodeId : 0;
                var names = new System.Collections.Generic.List<string> { "(无)" };
                var ids = new System.Collections.Generic.List<long> { 0 };
                if (_asset.nodes != null)
                {
                    for (var n = 0; n < _asset.nodes.Count; n++)
                    {
                        var other = _asset.nodes[n];
                        if (other == null || other.nodeId == node.nodeId) continue;
                        names.Add("#" + ShortId(other.nodeId) + "  " + other.title);
                        ids.Add(other.nodeId);
                    }
                }
                var index = ids.IndexOf(target);
                if (index < 0) index = 0;
                UnityEngine.GUILayout.BeginHorizontal();
                UnityEngine.GUILayout.Label(label, UnityEditor.EditorStyles.miniLabel, UnityEngine.GUILayout.Width(96f));
                var picked = UnityEditor.EditorGUILayout.Popup(index, names.ToArray());
                if (target != 0 && UnityEngine.GUILayout.Button("定位", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(34f)))
                {
                    _selectedNodeId = target;
                    FitView();
                }
                if (target != 0 && UnityEngine.GUILayout.Button("×", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(22f)))
                    picked = 0;
                if (UnityEngine.GUILayout.Button("＋", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(22f)))
                {
                    AddNode(DialogueNodeKind.Line, new UnityEngine.Vector2(node.position.x + 320f, node.position.y));
                    var created = _asset.nodes[_asset.nodes.Count - 1];
                    UnityEditor.Undo.RecordObject(_asset, "Add Linked Dialogue Node");
                    for (var e = _asset.edges.Count - 1; e >= 0; e--)
                    {
                        var oldEdge = _asset.edges[e];
                        if (oldEdge != null && oldEdge.fromNodeId == node.nodeId
                            && string.Equals(oldEdge.fromPort, port.id, System.StringComparison.Ordinal))
                            _asset.edges.RemoveAt(e);
                    }
                    _asset.edges.Add(new DialogueEdgeData
                    {
                        fromNodeId = node.nodeId,
                        fromPort = port.id,
                        toNodeId = created.nodeId,
                    });
                    UnityEditor.EditorUtility.SetDirty(_asset);
                    Repaint();
                }
                UnityEngine.GUILayout.EndHorizontal();
                if (picked != index)
                {
                    UnityEditor.Undo.RecordObject(_asset, "Change Dialogue Edge");
                    for (var e = _asset.edges.Count - 1; e >= 0; e--)
                    {
                        var edgeData = _asset.edges[e];
                        if (edgeData != null && edgeData.fromNodeId == node.nodeId
                            && string.Equals(edgeData.fromPort, port.id, System.StringComparison.Ordinal))
                            _asset.edges.RemoveAt(e);
                    }
                    if (picked > 0)
                        _asset.edges.Add(new DialogueEdgeData
                        {
                            fromNodeId = node.nodeId,
                            fromPort = port.id,
                            toNodeId = ids[picked],
                        });
                    UnityEditor.EditorUtility.SetDirty(_asset);
                    Repaint();
                }
            }
        }

        private void DrawNodeStats(DialogueNodeData node)
        {
            var incoming = 0;
            var outgoing = 0;
            if (_asset.edges != null)
            {
                for (var i = 0; i < _asset.edges.Count; i++)
                {
                    var e = _asset.edges[i];
                    if (e == null) continue;
                    if (e.toNodeId == node.nodeId) incoming++;
                    if (e.fromNodeId == node.nodeId) outgoing++;
                }
            }
            Section("运行与统计");
            UnityEngine.GUILayout.Label("入边 " + incoming + "   ·   出边 " + outgoing,
                UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.Label("position  " + node.position.x.ToString("0") + ", " + node.position.y.ToString("0"),
                UnityEditor.EditorStyles.miniLabel);
        }

        private static void Prop(UnityEditor.SerializedObject so, string name)
        {
            var p = so.FindProperty(name);
            if (p != null) UnityEditor.EditorGUILayout.PropertyField(p, true);
        }

        private static void Prop(UnityEditor.SerializedObject so, string name, string label)
        {
            var p = so.FindProperty(name);
            if (p != null) UnityEditor.EditorGUILayout.PropertyField(p, new UnityEngine.GUIContent(label), true);
        }
        private void DrawChoiceList(DialogueNodeData node)
        {
            if (node.choices == null) node.choices = new System.Collections.Generic.List<DialogueChoiceData>();
            var remove = -1;
            for (var i = 0; i < node.choices.Count; i++)
            {
                var c = node.choices[i];
                if (c == null) continue;
                UnityEngine.GUILayout.BeginVertical(UnityEditor.EditorStyles.helpBox);
                UnityEngine.GUILayout.BeginHorizontal();
                UnityEngine.GUILayout.Label("#" + (i + 1), UnityEditor.EditorStyles.miniLabel,
                    UnityEngine.GUILayout.Width(24f));
                c.choiceId = UnityEditor.EditorGUILayout.TextField(c.choiceId);
                if (UnityEngine.GUILayout.Button("×", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(22f))) remove = i;
                UnityEngine.GUILayout.EndHorizontal();
                c.locKey = UnityEditor.EditorGUILayout.TextField("locKey", c.locKey);
                c.fallbackText = UnityEditor.EditorGUILayout.TextArea(c.fallbackText,
                    UnityEngine.GUILayout.Height(36f));
                DrawClauseList(c.conditions, "条件");
                DrawEffectList(c.effects, "效果");
                UnityEngine.GUILayout.EndVertical();
                if (UnityEngine.GUI.changed) TouchAsset("Edit Dialogue Choice");
            }
            if (remove >= 0)
            {
                node.choices.RemoveAt(remove);
                TouchAsset("Remove Dialogue Choice");
            }
            if (UnityEngine.GUILayout.Button("＋ 添加选项", UnityEditor.EditorStyles.toolbarButton))
            {
                node.choices.Add(new DialogueChoiceData
                {
                    choiceId = "choice_" + (node.choices.Count + 1),
                    fallbackText = "新选项",
                });
                TouchAsset("Add Dialogue Choice");
            }
        }

        private void DrawClauseList(System.Collections.Generic.List<DialogueClauseData> list, string title)
        {
            if (list == null) return;
            UnityEngine.GUILayout.Label(title, UnityEditor.EditorStyles.miniLabel);
            var remove = -1;
            for (var i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c == null) continue;
                UnityEngine.GUILayout.BeginHorizontal();
                c.source = UnityEditor.EditorGUILayout.TextField(c.source, UnityEngine.GUILayout.Width(70f));
                c.key = UnityEditor.EditorGUILayout.TextField(c.key);
                c.op = (DialogueCompareOp)UnityEditor.EditorGUILayout.EnumPopup(c.op,
                    UnityEngine.GUILayout.Width(76f));
                c.value = UnityEditor.EditorGUILayout.IntField(c.value, UnityEngine.GUILayout.Width(48f));
                if (UnityEngine.GUILayout.Button("×", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(22f))) remove = i;
                UnityEngine.GUILayout.EndHorizontal();
                if (UnityEngine.GUI.changed) TouchAsset("Edit Dialogue Clause");
            }
            if (remove >= 0)
            {
                list.RemoveAt(remove);
                TouchAsset("Remove Dialogue Clause");
            }
            if (UnityEngine.GUILayout.Button("＋ 条件", UnityEditor.EditorStyles.toolbarButton))
            {
                list.Add(new DialogueClauseData());
                TouchAsset("Add Dialogue Clause");
            }
        }

        private void DrawEffectList(System.Collections.Generic.List<DialogueEffectData> list)
            => DrawEffectList(list, "效果");

        private void DrawEffectList(System.Collections.Generic.List<DialogueEffectData> list, string title)
        {
            if (list == null) return;
            UnityEngine.GUILayout.Label(title, UnityEditor.EditorStyles.miniLabel);
            var remove = -1;
            for (var i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null) continue;
                UnityEngine.GUILayout.BeginHorizontal();
                e.command = UnityEditor.EditorGUILayout.TextField(e.command, UnityEngine.GUILayout.Width(86f));
                e.key = UnityEditor.EditorGUILayout.TextField(e.key);
                e.value = UnityEditor.EditorGUILayout.IntField(e.value, UnityEngine.GUILayout.Width(48f));
                e.text = UnityEditor.EditorGUILayout.TextField(e.text, UnityEngine.GUILayout.Width(70f));
                if (UnityEngine.GUILayout.Button("×", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(22f))) remove = i;
                UnityEngine.GUILayout.EndHorizontal();
                if (UnityEngine.GUI.changed) TouchAsset("Edit Dialogue Effect");
            }
            if (remove >= 0)
            {
                list.RemoveAt(remove);
                TouchAsset("Remove Dialogue Effect");
            }
            if (UnityEngine.GUILayout.Button("＋ 效果", UnityEditor.EditorStyles.toolbarButton))
            {
                list.Add(new DialogueEffectData());
                TouchAsset("Add Dialogue Effect");
            }
        }

        private void DrawRandomList(System.Collections.Generic.List<DialogueRandomOptionData> list)
        {
            if (list == null) return;
            var remove = -1;
            for (var i = 0; i < list.Count; i++)
            {
                var o = list[i];
                if (o == null) continue;
                UnityEngine.GUILayout.BeginHorizontal();
                o.optionId = UnityEditor.EditorGUILayout.TextField(o.optionId);
                o.weight = UnityEditor.EditorGUILayout.IntField(o.weight, UnityEngine.GUILayout.Width(56f));
                if (UnityEngine.GUILayout.Button("×", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(22f))) remove = i;
                UnityEngine.GUILayout.EndHorizontal();
                if (UnityEngine.GUI.changed) TouchAsset("Edit Random Option");
            }
            if (remove >= 0)
            {
                list.RemoveAt(remove);
                TouchAsset("Remove Random Option");
            }
            if (UnityEngine.GUILayout.Button("＋ 随机出口", UnityEditor.EditorStyles.toolbarButton))
            {
                list.Add(new DialogueRandomOptionData
                {
                    optionId = "random_" + (list.Count + 1),
                    weight = 1,
                });
                TouchAsset("Add Random Option");
            }
        }

        private void TouchAsset(string undo)
        {
            if (_asset == null) return;
            UnityEditor.Undo.RecordObject(_asset, undo);
            UnityEditor.EditorUtility.SetDirty(_asset);
        }

        private static void Prop(UnityEditor.SerializedProperty parent, string name)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) UnityEditor.EditorGUILayout.PropertyField(p, true);
        }

        private void DrawLocKey(UnityEditor.SerializedProperty nodeProp, UnityEditor.SerializedObject so)
        {
            var loc = nodeProp.FindPropertyRelative("locKey");
            if (loc == null) return;
            UnityEditor.EditorGUILayout.BeginHorizontal();
            UnityEditor.EditorGUILayout.PropertyField(loc, new UnityEngine.GUIContent("本地化 Key"));
            var hasKeys = HYC.Framework.Config.Editor.LocAccess.GetKeys().Length > 0;
            UnityEditor.EditorGUI.BeginDisabledGroup(!hasKeys);
            if (UnityEngine.GUILayout.Button("选择", UnityEngine.GUILayout.Width(44f)))
            {
                var anchor = UnityEngine.GUILayoutUtility.GetLastRect();
                HYC.Framework.Config.Editor.LocKeyPickerWindow.OpenDropdown(anchor, key =>
                {
                    loc.stringValue = key;
                    so.ApplyModifiedProperties();
                    UnityEditor.EditorUtility.SetDirty(_asset);
                });
            }
            UnityEditor.EditorGUI.EndDisabledGroup();
            UnityEditor.EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(loc.stringValue))
            {
                var text = HYC.Framework.Config.Editor.LocAccess.GetText(loc.stringValue);
                UnityEditor.EditorGUILayout.LabelField("预览", string.IsNullOrEmpty(text) ? "（未导入）" : text,
                    UnityEditor.EditorStyles.miniLabel);
            }
        }

        private static UnityEditor.SerializedProperty FindNodeProperty(UnityEditor.SerializedObject so, long nodeId)
        {
            var nodes = so.FindProperty("nodes");
            if (nodes == null || nodeId == 0) return null;
            for (var i = 0; i < nodes.arraySize; i++)
            {
                var element = nodes.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("nodeId").longValue == nodeId) return element;
            }
            return null;
        }

        private int CountLocKeys()
        {
            if (_asset == null || _asset.nodes == null) return 0;
            var n = 0;
            for (var i = 0; i < _asset.nodes.Count; i++)
            {
                var node = _asset.nodes[i];
                if (node == null) continue;
                if (!string.IsNullOrEmpty(node.locKey)) n++;
                if (node.choices == null) continue;
                for (var c = 0; c < node.choices.Count; c++)
                    if (node.choices[c] != null && !string.IsNullOrEmpty(node.choices[c].locKey)) n++;
            }
            return n;
        }

        private static int CountNpcProfiles()
            => UnityEditor.AssetDatabase.FindAssets("t:HYC.Framework.NPC.NpcProfileAsset").Length;

        private void DrawCopyTable(UnityEngine.Rect rect)
        {
            UnityEditor.EditorGUI.DrawRect(rect, new UnityEngine.Color(0.10f, 0.11f, 0.13f));
            UnityEngine.GUILayout.BeginArea(new UnityEngine.Rect(rect.x + 12f, rect.y + 8f,
                rect.width - 24f, rect.height - 16f));
            UnityEngine.GUILayout.BeginHorizontal();
            UnityEngine.GUILayout.Label("文案表", UnityEditor.EditorStyles.boldLabel, UnityEngine.GUILayout.Width(80f));
            UnityEngine.GUILayout.Label("共 " + CountLocKeys() + " 条 locKey · 点一行回到对应节点",
                UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.FlexibleSpace();
            _tabSearch = UnityEditor.EditorGUILayout.TextField(_tabSearch,
                UnityEditor.EditorStyles.toolbarSearchField, UnityEngine.GUILayout.Width(220f));
            UnityEngine.GUILayout.EndHorizontal();
            UnityEngine.GUILayout.BeginHorizontal();
            UnityEngine.GUILayout.Label("节点", UnityEditor.EditorStyles.miniBoldLabel, UnityEngine.GUILayout.Width(140f));
            UnityEngine.GUILayout.Label("locKey", UnityEditor.EditorStyles.miniBoldLabel, UnityEngine.GUILayout.Width(230f));
            UnityEngine.GUILayout.Label("fallback / 文案", UnityEditor.EditorStyles.miniBoldLabel);
            UnityEngine.GUILayout.EndHorizontal();
            _copyScroll = UnityEditor.EditorGUILayout.BeginScrollView(_copyScroll);
            if (_asset != null && _asset.nodes != null)
            {
                for (var i = 0; i < _asset.nodes.Count; i++)
                {
                    var node = _asset.nodes[i];
                    if (node == null) continue;
                    if (!string.IsNullOrEmpty(node.locKey))
                        CopyRow(node, null, node.locKey, node.fallbackText);
                    if (node.choices == null) continue;
                    for (var c = 0; c < node.choices.Count; c++)
                    {
                        var choice = node.choices[c];
                        if (choice != null && !string.IsNullOrEmpty(choice.locKey))
                            CopyRow(node, choice, choice.locKey, choice.fallbackText);
                    }
                }
            }
            UnityEditor.EditorGUILayout.EndScrollView();
            UnityEngine.GUILayout.EndArea();
        }

        private void CopyRow(DialogueNodeData node, DialogueChoiceData choice, string locKey, string fallback)
        {
            if (!string.IsNullOrEmpty(_tabSearch)
                && (locKey == null || locKey.IndexOf(_tabSearch, System.StringComparison.OrdinalIgnoreCase) < 0)
                && (fallback == null || fallback.IndexOf(_tabSearch, System.StringComparison.OrdinalIgnoreCase) < 0))
                return;
            UnityEngine.GUILayout.BeginHorizontal();
            var label = choice == null ? KindName(node.kind) + " #" + ShortId(node.nodeId)
                : "选项 #" + ShortId(node.nodeId);
            if (UnityEngine.GUILayout.Button(label, UnityEditor.EditorStyles.miniLabel,
                    UnityEngine.GUILayout.Width(140f)))
            {
                _tab = 0;
                _selectedNodeId = node.nodeId;
                FitView();
            }
            var newKey = UnityEditor.EditorGUILayout.TextField(locKey, UnityEngine.GUILayout.Width(230f));
            var newFallback = UnityEditor.EditorGUILayout.TextField(fallback);
            if (newKey != locKey || newFallback != fallback)
            {
                if (choice != null)
                {
                    choice.locKey = newKey;
                    choice.fallbackText = newFallback;
                }
                else
                {
                    node.locKey = newKey;
                    node.fallbackText = newFallback;
                }
                TouchAsset("Edit Dialogue Copy");
            }
            UnityEngine.GUILayout.EndHorizontal();
        }

        private void DrawNpcProfiles(UnityEngine.Rect rect)
        {
            UnityEditor.EditorGUI.DrawRect(rect, new UnityEngine.Color(0.10f, 0.11f, 0.13f));
            UnityEngine.GUILayout.BeginArea(new UnityEngine.Rect(rect.x + 12f, rect.y + 8f,
                rect.width - 24f, rect.height - 16f));
            UnityEngine.GUILayout.BeginHorizontal();

            UnityEngine.GUILayout.BeginVertical(UnityEngine.GUILayout.Width(380f));
            UnityEngine.GUILayout.Label("NPC 档案", UnityEditor.EditorStyles.boldLabel);
            UnityEngine.GUILayout.Label("选中后右侧直接编辑；对话图通过 dialogueId 关联。",
                UnityEditor.EditorStyles.miniLabel);
            _tabSearch = UnityEditor.EditorGUILayout.TextField(_tabSearch,
                UnityEditor.EditorStyles.toolbarSearchField, UnityEngine.GUILayout.Width(220f));
            _npcScroll = UnityEditor.EditorGUILayout.BeginScrollView(_npcScroll);
            var guids = UnityEditor.AssetDatabase.FindAssets("t:HYC.Framework.NPC.NpcProfileAsset");
            for (var i = 0; i < guids.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.NPC.NpcProfileAsset>(path);
                if (profile == null) continue;
                if (!string.IsNullOrEmpty(_tabSearch)
                    && profile.ResolvedName.IndexOf(_tabSearch, System.StringComparison.OrdinalIgnoreCase) < 0
                    && profile.npcId.ToString().IndexOf(_tabSearch, System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                var selected = profile == _npcProfile;
                UnityEngine.GUILayout.BeginHorizontal();
                UnityEngine.GUILayout.Space(4f);
                if (UnityEngine.GUILayout.Button((selected ? "▶ " : "   ") + profile.ResolvedName,
                        selected ? UnityEditor.EditorStyles.boldLabel : UnityEditor.EditorStyles.label))
                    _npcProfile = profile;
                UnityEngine.GUILayout.Label("#" + ShortId(profile.npcId), UnityEditor.EditorStyles.miniLabel,
                    UnityEngine.GUILayout.Width(56f));
                UnityEngine.GUILayout.EndHorizontal();
            }
            UnityEditor.EditorGUILayout.EndScrollView();
            UnityEngine.GUILayout.EndVertical();

            UnityEngine.GUILayout.BeginVertical();
            if (_npcProfile == null)
            {
                UnityEditor.EditorGUILayout.HelpBox("左侧选择一个 NpcProfileAsset。", UnityEditor.MessageType.Info);
            }
            else
            {
                _npcEditorScroll = UnityEditor.EditorGUILayout.BeginScrollView(_npcEditorScroll);
                var so = new UnityEditor.SerializedObject(_npcProfile);
                so.Update();
                UnityEditor.EditorGUILayout.LabelField(_npcProfile.name, UnityEditor.EditorStyles.boldLabel);
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("displayName"), new UnityEngine.GUIContent("显示名"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("nameLocKey"), new UnityEngine.GUIContent("名字 locKey"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("fallbackName"), new UnityEngine.GUIContent("名字 fallback"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("titleLocKey"), new UnityEngine.GUIContent("头衔 locKey"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("fallbackTitle"), new UnityEngine.GUIContent("头衔 fallback"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("promptLocKey"), new UnityEngine.GUIContent("提示 locKey"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("fallbackPrompt"), new UnityEngine.GUIContent("提示 fallback"));
                UnityEditor.EditorGUILayout.Space(4f);
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("dialogueId"), new UnityEngine.GUIContent("dialogueId"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("defaultEntry"), new UnityEngine.GUIContent("默认入口"));
                UnityEditor.EditorGUILayout.Space(4f);
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("interactRadius"), new UnityEngine.GUIContent("交互半径"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("facingAngle"), new UnityEngine.GUIContent("朝向角"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("portrait"), new UnityEngine.GUIContent("头像"));
                UnityEditor.EditorGUILayout.PropertyField(so.FindProperty("voiceSet"), new UnityEngine.GUIContent("语音集"));
                if (so.hasModifiedProperties)
                {
                    UnityEditor.Undo.RecordObject(_npcProfile, "Edit Npc Profile");
                    so.ApplyModifiedProperties();
                    UnityEditor.EditorUtility.SetDirty(_npcProfile);
                }
                UnityEditor.EditorGUILayout.EndScrollView();
            }
            UnityEngine.GUILayout.EndVertical();
            UnityEngine.GUILayout.EndHorizontal();
            UnityEngine.GUILayout.EndArea();
        }
        // ==================== 底栏 ====================

        private void DrawBottom(UnityEngine.Rect rect)
        {
            UnityEditor.EditorGUI.DrawRect(rect, new UnityEngine.Color(0.13f, 0.13f, 0.14f));
            UnityEngine.GUILayout.BeginArea(new UnityEngine.Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, rect.height - 8f));
            UnityEngine.GUILayout.BeginHorizontal();

            // 左：校验
            UnityEngine.GUILayout.BeginVertical(UnityEngine.GUILayout.Width(rect.width * 0.55f));
            var errors = CountIssues(DialogueIssueSeverity.Error);
            var warnings = CountIssues(DialogueIssueSeverity.Warning);
            UnityEngine.GUILayout.Label("校验  " + errors + " Error · " + warnings + " Warning",
                UnityEditor.EditorStyles.boldLabel);
            _issueScroll = UnityEditor.EditorGUILayout.BeginScrollView(_issueScroll,
                UnityEngine.GUILayout.Height(48f));
            if (_issues.Count == 0)
            {
                UnityEditor.EditorGUILayout.LabelField("点工具栏 Validate 检查当前对话。",
                    UnityEditor.EditorStyles.miniLabel);
            }
            else
            {
                for (var i = 0; i < _issues.Count; i++)
                {
                    var issue = _issues[i];
                    var prefix = issue.severity == DialogueIssueSeverity.Error ? "✕ "
                        : issue.severity == DialogueIssueSeverity.Warning ? "⚠ " : "ℹ ";
                    if (UnityEngine.GUILayout.Button(prefix + issue.message, UnityEditor.EditorStyles.miniLabel))
                    {
                        if (issue.nodeId != 0) _selectedNodeId = issue.nodeId;
                    }
                }
            }
            UnityEditor.EditorGUILayout.EndScrollView();
            UnityEngine.GUILayout.EndVertical();

            // 右：试运行
            UnityEngine.GUILayout.BeginVertical();
            UnityEngine.GUILayout.BeginHorizontal();
            UnityEngine.GUILayout.Label("试运行", UnityEditor.EditorStyles.boldLabel,
                UnityEngine.GUILayout.Width(48f));
            _testReputation = UnityEditor.EditorGUILayout.IntField(_testReputation,
                UnityEngine.GUILayout.Width(46f));
            _testMetMara = UnityEditor.EditorGUILayout.Toggle(_testMetMara, UnityEngine.GUILayout.Width(16f));
            UnityEngine.GUILayout.Label("rep / met", UnityEditor.EditorStyles.miniLabel,
                UnityEngine.GUILayout.Width(58f));
            UnityEngine.GUILayout.FlexibleSpace();
            if (UnityEngine.GUILayout.Button(_testMode ? "Stop" : "Run Entry",
                    UnityEditor.EditorStyles.toolbarButton, UnityEngine.GUILayout.Width(64f)))
            {
                if (_testMode) StopTest();
                else StartTest(false);
            }
            if (UnityEngine.GUILayout.Button("Run Sel", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(58f)))
                StartTest(true);
            UnityEngine.GUILayout.EndHorizontal();

            if (_testLine != null)
            {
                UnityEditor.EditorGUILayout.LabelField(_testLine.speakerName + "： " + _testLine.text,
                    UnityEditor.EditorStyles.wordWrappedMiniLabel);
                if (UnityEngine.GUILayout.Button("继续 Advance", UnityEditor.EditorStyles.toolbarButton))
                {
                    _testSession?.Advance();
                    Repaint();
                }
            }
            else if (_testChoices != null)
            {
                UnityEditor.EditorGUILayout.LabelField("选择：", UnityEditor.EditorStyles.miniLabel);
                for (var i = 0; i < _testChoices.Count; i++)
                {
                    var c = _testChoices[i];
                    if (UnityEngine.GUILayout.Button((i + 1) + ". " + c.text, UnityEditor.EditorStyles.toolbarButton))
                    {
                        _testSession?.Choose(c.choiceId);
                        Repaint();
                    }
                }
            }
            else
            {
                UnityEditor.EditorGUILayout.LabelField(string.IsNullOrEmpty(_testStatus)
                        ? "Run 从入口或选中节点开始；rep/met 只影响下一次 Run。"
                        : _testStatus,
                    UnityEditor.EditorStyles.miniLabel);
            }
            UnityEngine.GUILayout.Label(
                (_asset != null ? _asset.nodes.Count : 0) + " 节点 · " +
                (_asset != null && _asset.edges != null ? _asset.edges.Count : 0) + " 连线 · " +
                UnityEngine.Mathf.RoundToInt(_zoom * 100f) + "%",
                UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.EndVertical();

            UnityEngine.GUILayout.EndHorizontal();
            UnityEngine.GUILayout.EndArea();
        }

        private int CountIssues(DialogueIssueSeverity severity)
        {
            var n = 0;
            for (var i = 0; i < _issues.Count; i++)
                if (_issues[i].severity == severity) n++;
            return n;
        }

        // ==================== 试运行 ====================

        private void StartTest(bool fromSelected)
        {
            StopTest();
            if (_asset == null) return;

            _testContext = new DialogueContext(new DialogueSaveData());
            _testContext.SetFlag("mara_rep", _testReputation);
            _testContext.SetFlag("met_mara", _testMetMara ? 1 : 0);
            _testSession = new DialogueSession(_asset, _testContext, 12345);
            _testSession.TreeResolver = FindAssetById;

            _testSession.OnNode += n =>
            {
                _testNodeId = n.nodeId;
                Repaint();
            };
            _testSession.OnLine += line =>
            {
                _testLine = line;
                _testChoices = null;
                _testStatus = "Line · " + line.speakerName;
                Repaint();
            };
            _testSession.OnChoices += choices =>
            {
                _testLine = null;
                _testChoices = choices;
                _testStatus = "Choice · " + choices.Count;
                Repaint();
            };
            _testSession.OnEnd += result =>
            {
                _testEnded = true;
                _testLine = null;
                _testChoices = null;
                _testStatus = "End · " + result.resultTag + " · " + result.steps + " steps";
                Repaint();
            };

            _testMode = true;
            _testEnded = false;
            _testLine = null;
            _testChoices = null;
            _testNodeId = 0;

            if (fromSelected && _selectedNodeId != 0)
                _testSession.StartAtNode(_selectedNodeId);
            else
                _testSession.Begin("default");

            Repaint();
        }

        private DialogueTreeAsset FindAssetById(long dialogueId)
        {
            for (var i = 0; i < _assets.Count; i++)
                if (_assets[i] != null && _assets[i].dialogueId == dialogueId) return _assets[i];
            return null;
        }

        private void StopTest()
        {
            if (_testSession != null && !_testSession.IsFinished) _testSession.Stop();
            _testSession = null;
            _testContext = null;
            _testMode = false;
            _testEnded = false;
            _testLine = null;
            _testChoices = null;
            _testStatus = "";
        }

        // ==================== 几何 / 绘制辅助 ====================

        private UnityEngine.Vector2 WorldToScreen(UnityEngine.Vector2 world)
            => _canvasRect.position + _pan + world * _zoom;

        private UnityEngine.Vector2 ScreenToWorld(UnityEngine.Vector2 screen)
            => (screen - _canvasRect.position - _pan) / _zoom;

        private UnityEngine.Rect GetNodeRect(DialogueNodeData node)
        {
            var p = WorldToScreen(node.position);
            return new UnityEngine.Rect(p.x, p.y, GetNodeWidth(node) * _zoom, GetNodeHeight(node) * _zoom);
        }

        /// <summary>节点宽度按类型取 HTML 原型的 w 值，避免入口/结束节点被撑成一整块黑板。</summary>
        private float GetNodeWidth(DialogueNodeData node)
        {
            switch (node.kind)
            {
                case DialogueNodeKind.Entry:
                    return 168f;
                case DialogueNodeKind.End:
                    return 166f;
                case DialogueNodeKind.Line:
                    return 276f;
                case DialogueNodeKind.Action:
                    return 236f;
                case DialogueNodeKind.Jump:
                    return 224f;
                case DialogueNodeKind.Choice:
                    return 304f;
                case DialogueNodeKind.Condition:
                    return 252f;
                case DialogueNodeKind.Random:
                    return 276f;
                default:
                    return 276f;
            }
        }

        private float GetNodeHeight(DialogueNodeData node)
        {
            switch (node.kind)
            {
                case DialogueNodeKind.Choice:
                    return 52f + (node.choices != null ? node.choices.Count : 0) * 24f;
                case DialogueNodeKind.Random:
                    return 52f + (node.randomOptions != null ? node.randomOptions.Count : 0) * 24f;
                case DialogueNodeKind.Condition:
                    return 84f;
                case DialogueNodeKind.Action:
                    return 54f + (node.effects != null ? node.effects.Count : 0) * 20f;
                case DialogueNodeKind.Line:
                    return 100f;
                case DialogueNodeKind.Entry:
                    return 84f;
                case DialogueNodeKind.End:
                    return 62f;
                default:
                    return 66f;
            }
        }

        private System.Collections.Generic.List<PortDef> GetOutputPorts(DialogueNodeData node)
        {
            var list = new System.Collections.Generic.List<PortDef>();
            var h = GetNodeHeight(node);
            var w = GetNodeWidth(node);
            switch (node.kind)
            {
                case DialogueNodeKind.Choice:
                    if (node.choices != null)
                    {
                        for (var i = 0; i < node.choices.Count; i++)
                        {
                            var c = node.choices[i];
                            if (c == null) continue;
                            list.Add(new PortDef
                            {
                                id = DialoguePorts.Choice(c.choiceId),
                                label = (i + 1).ToString(),
                                world = new UnityEngine.Vector2(node.position.x + w, node.position.y + 52f + i * 24f),
                            });
                        }
                    }
                    break;
                case DialogueNodeKind.Random:
                    if (node.randomOptions != null)
                    {
                        for (var i = 0; i < node.randomOptions.Count; i++)
                        {
                            var o = node.randomOptions[i];
                            if (o == null) continue;
                            list.Add(new PortDef
                            {
                                id = DialoguePorts.Random(o.optionId),
                                label = "w" + o.weight,
                                world = new UnityEngine.Vector2(node.position.x + w, node.position.y + 52f + i * 24f),
                            });
                        }
                    }
                    break;
                case DialogueNodeKind.Condition:
                    list.Add(new PortDef
                    {
                        id = DialoguePorts.True,
                        label = "是",
                        world = new UnityEngine.Vector2(node.position.x + w, node.position.y + 46f),
                    });
                    list.Add(new PortDef
                    {
                        id = DialoguePorts.False,
                        label = "否",
                        world = new UnityEngine.Vector2(node.position.x + w, node.position.y + 68f),
                    });
                    break;
                case DialogueNodeKind.End:
                    break;
                default:
                    list.Add(new PortDef
                    {
                        id = DialoguePorts.Next,
                        label = "",
                        world = new UnityEngine.Vector2(node.position.x + w, node.position.y + h * 0.5f),
                    });
                    break;
            }
            return list;
        }

        private UnityEngine.Vector2 GetOutputPortWorld(DialogueNodeData node, string portId)
        {
            var ports = GetOutputPorts(node);
            for (var i = 0; i < ports.Count; i++)
                if (string.Equals(ports[i].id, portId, System.StringComparison.Ordinal)) return ports[i].world;
            return new UnityEngine.Vector2(node.position.x + GetNodeWidth(node), node.position.y + GetNodeHeight(node) * 0.5f);
        }

        private System.Tuple<long, string> HitOutputPort(UnityEngine.Vector2 mouse)
        {
            if (_asset.nodes == null) return null;
            for (var i = 0; i < _asset.nodes.Count; i++)
            {
                var node = _asset.nodes[i];
                if (node == null) continue;
                var ports = GetOutputPorts(node);
                for (var p = 0; p < ports.Count; p++)
                {
                    var screen = WorldToScreen(ports[p].world);
                    if ((screen - mouse).sqrMagnitude <= 100f) return System.Tuple.Create(node.nodeId, ports[p].id);
                }
            }
            return null;
        }

        private DialogueNodeData GetNodeAt(UnityEngine.Vector2 mouse)
        {
            if (_asset.nodes == null) return null;
            for (var i = _asset.nodes.Count - 1; i >= 0; i--)
            {
                var node = _asset.nodes[i];
                if (node == null) continue;
                if (GetNodeRect(node).Contains(mouse)) return node;
            }
            return null;
        }

        private void FitView()
        {
            if (_asset == null || _asset.nodes == null || _asset.nodes.Count == 0)
            {
                _pan = new UnityEngine.Vector2(40f, 40f);
                _zoom = 1f;
                return;
            }

            var min = new UnityEngine.Vector2(float.MaxValue, float.MaxValue);
            var max = new UnityEngine.Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < _asset.nodes.Count; i++)
            {
                var n = _asset.nodes[i];
                if (n == null) continue;
                min = UnityEngine.Vector2.Min(min, n.position);
                max = UnityEngine.Vector2.Max(max, n.position + new UnityEngine.Vector2(GetNodeWidth(n), GetNodeHeight(n)));
            }

            var size = max - min;
            var canvasW = UnityEngine.Mathf.Max(200f, position.width - LeftW - RightW);
            var canvasH = UnityEngine.Mathf.Max(200f, position.height - ToolbarH - TabH - BottomH);
            // 留 80px 呼吸区，单节点/小图不要把缩放顶到 1.1 倍。
            _zoom = UnityEngine.Mathf.Clamp(
                UnityEngine.Mathf.Min(canvasW / UnityEngine.Mathf.Max(1f, size.x + 80f),
                    canvasH / UnityEngine.Mathf.Max(1f, size.y + 80f)), 0.3f, 1f);
            _pan = new UnityEngine.Vector2(
                (canvasW - size.x * _zoom) * 0.5f,
                (canvasH - size.y * _zoom) * 0.5f) - min * _zoom;
            Repaint();
        }

        private static UnityEngine.Color KindColor(DialogueNodeKind kind)
        {
            switch (kind)
            {
                case DialogueNodeKind.Entry: return new UnityEngine.Color(0.75f, 0.52f, 0.99f);
                case DialogueNodeKind.Line: return new UnityEngine.Color(0.43f, 0.66f, 1f);
                case DialogueNodeKind.Choice: return new UnityEngine.Color(0.98f, 0.75f, 0.14f);
                case DialogueNodeKind.Condition: return new UnityEngine.Color(0.29f, 0.85f, 0.50f);
                case DialogueNodeKind.Action: return new UnityEngine.Color(0.98f, 0.44f, 0.52f);
                case DialogueNodeKind.Jump: return new UnityEngine.Color(0.22f, 0.74f, 0.97f);
                case DialogueNodeKind.Random: return new UnityEngine.Color(0.65f, 0.55f, 0.98f);
                default: return new UnityEngine.Color(0.58f, 0.64f, 0.72f);
            }
        }

        private static string KindName(DialogueNodeKind kind)
        {
            switch (kind)
            {
                case DialogueNodeKind.Entry: return "入口";
                case DialogueNodeKind.Line: return "台词";
                case DialogueNodeKind.Choice: return "选项";
                case DialogueNodeKind.Condition: return "条件";
                case DialogueNodeKind.Action: return "效果";
                case DialogueNodeKind.Jump: return "跳转";
                case DialogueNodeKind.Random: return "随机";
                default: return "结束";
            }
        }

        private static string ChoiceText(DialogueChoiceData choice)
        {
            if (!string.IsNullOrEmpty(choice.fallbackText)) return choice.fallbackText;
            return string.IsNullOrEmpty(choice.locKey) ? "（空选项）" : choice.locKey;
        }

        private static string NodeSummary(DialogueNodeData node)
        {
            switch (node.kind)
            {
                case DialogueNodeKind.Entry:
                    return "默认入口";
                case DialogueNodeKind.Line:
                    return string.IsNullOrEmpty(node.fallbackText) ? node.locKey : node.fallbackText;
                case DialogueNodeKind.Choice:
                    return string.IsNullOrEmpty(node.fallbackText) ? "等待选择" : node.fallbackText;
                case DialogueNodeKind.Condition:
                    if (node.conditions == null || node.conditions.Count == 0) return "（恒真）";
                    var c = node.conditions[0];
                    return c.source + " " + c.key + " " + c.op + " " + c.value;
                case DialogueNodeKind.Action:
                    if (node.effects == null || node.effects.Count == 0) return "（无效果）";
                    var e = node.effects[0];
                    return e.command + " " + e.key;
                case DialogueNodeKind.Jump:
                    return "→ dialogue " + node.targetDialogueId + " #" + node.targetEntry;
                case DialogueNodeKind.Random:
                    return (node.randomOptions != null ? node.randomOptions.Count : 0) + " 个加权出口";
                case DialogueNodeKind.End:
                    return "result: " + node.resultTag;
                default:
                    return "";
            }
        }
    }
}




































