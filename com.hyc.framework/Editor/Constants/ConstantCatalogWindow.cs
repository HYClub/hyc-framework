namespace HYC.Framework.Constants.Editor
{
    /// <summary>
    /// 常量配置窗口：左侧常量类列表 + 右侧字段表（名称 / 类型 / 值 / 说明），
    /// 底部一键生成 C# 静态类。
    /// <para>
    /// 交互骨架与数据配置窗口/场景内容窗口一致：一行工具条、可拖宽的分界线、左列表右内容。
    /// 类型下拉直接复用 <see cref="HYC.Framework.Config.Editor.ConfigFieldTypeMenu"/>，
    /// 分类路径与配置模板编辑器完全相同；常量不支持的类型保留在菜单里但置灰。
    /// </para>
    /// <para>
    /// 数据源是单个 <see cref="HYC.Framework.Constants.ConstantCatalog"/> 资产
    /// （默认 <c>Assets/HYC/Constants/ConstantCatalog.asset</c>），刻意不进配置数据树。
    /// </para>
    /// </summary>
    public sealed class ConstantCatalogWindow : UnityEditor.EditorWindow
    {
        private const string DefaultAssetPath = "Assets/HYC/Constants/ConstantCatalog.asset";
        private const float MinListWidth = 180f;
        private const float RightMinWidth = 420f;

        [UnityEditor.MenuItem("HYC Framework/Config/Constants Editor", false, 9)]
        public static void Open()
        {
            var window = UnityEditor.EditorWindow.GetWindow<ConstantCatalogWindow>("常量配置");
            window.minSize = new UnityEngine.Vector2(760f, 420f);
            window.Show();
        }

        private HYC.Framework.Constants.ConstantCatalog _catalog;
        private int _selectedClass = -1;
        private int _pendingSelectClass = -1;
        private string _search = "";
        private float _listWidth = 240f;
        private UnityEngine.Vector2 _leftScroll;
        private UnityEngine.Vector2 _detailScroll;
        private UnityEngine.Vector2 _previewScroll;
        private bool _showPreview;
        private string _message = "";
        private bool _messageIsError;

        // 结构变更延迟到本帧末尾执行：IMGUI 不能在遍历列表途中增删元素。
        private int _pendingRemoveClass = -1;
        private int _pendingRemoveField = -1;
        private int _pendingMoveFieldFrom = -1;
        private int _pendingMoveFieldTo = -1;

        private static string[] s_layerNames;

        private void OnEnable()
        {
            LoadCatalog();
        }

        private void OnDisable()
        {
            SaveIfDirty();
        }

        private void OnLostFocus()
        {
            SaveIfDirty();
        }

        // ---------------------------------------------------------------- 资产

        private void LoadCatalog()
        {
            _catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Constants.ConstantCatalog>(DefaultAssetPath);
            if (_catalog == null)
            {
                var guids = UnityEditor.AssetDatabase.FindAssets("t:ConstantCatalog");
                for (var i = 0; i < guids.Length; i++)
                {
                    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Constants.ConstantCatalog>(path);
                    if (asset == null)
                        continue;
                    _catalog = asset;
                    break;
                }
            }

            _selectedClass = _catalog != null && _catalog.classes != null && _catalog.classes.Count > 0 ? 0 : -1;
            _pendingSelectClass = -1;
            _message = "";
            _messageIsError = false;
            EnsureClassesList();
        }

        private void EnsureClassesList()
        {
            if (_catalog != null && _catalog.classes == null)
                _catalog.classes = new System.Collections.Generic.List<HYC.Framework.Constants.ConstantClass>();
        }

        private void CreateCatalog()
        {
            EnsureFolder(DefaultAssetPath.Substring(0, DefaultAssetPath.LastIndexOf('/')));
            var asset = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Constants.ConstantCatalog>();
            UnityEditor.AssetDatabase.CreateAsset(asset, DefaultAssetPath);
            UnityEditor.AssetDatabase.SaveAssets();
            _catalog = asset;
            _selectedClass = -1;
            _pendingSelectClass = -1;
            _message = "已创建常量配置：" + DefaultAssetPath;
            _messageIsError = false;
            UnityEditor.Selection.activeObject = asset;
            UnityEditor.EditorGUIUtility.PingObject(asset);
        }

        private void SaveCatalog()
        {
            if (_catalog == null)
                return;
            UnityEditor.EditorUtility.SetDirty(_catalog);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(_catalog);
        }

        private void SaveIfDirty()
        {
            if (_catalog != null && UnityEditor.EditorUtility.IsDirty(_catalog))
                SaveCatalog();
        }

        private void MarkDirty()
        {
            if (_catalog != null)
                UnityEditor.EditorUtility.SetDirty(_catalog);
        }

        // ---------------------------------------------------------------- 主布局

        private void OnGUI()
        {
            EnsureClassesList();

            // 本帧开头是否有 catalog：创建资产会改变控件集合，必须等下一帧再切到双栏，
            // 否则 Layout / Repaint 两趟看到的控件数不同（IMGUI 会报 invalid GUILayout state）。
            var hadCatalog = _catalog != null;
            DrawToolbar();

            if (!hadCatalog || _catalog == null)
            {
                UnityEditor.EditorGUILayout.HelpBox(
                    "还没有常量配置资产。点上方「创建常量配置」生成一个（默认 "
                    + DefaultAssetPath + "），随工程提交。", UnityEditor.MessageType.Info);
                return;
            }

            ClampSelection();

            const float top = 22f;
            _listWidth = UnityEngine.Mathf.Clamp(_listWidth, MinListWidth,
                UnityEngine.Mathf.Max(MinListWidth, position.width - RightMinWidth));

            DrawLeftPane(new UnityEngine.Rect(0f, top, _listWidth, position.height - top));

            var splitRect = new UnityEngine.Rect(_listWidth - 3f, top, 6f, position.height - top);
            _listWidth = UnityEngine.Mathf.Clamp(
                _listWidth + HYC.Framework.Config.Editor.GUIDrawer.SlideRect(
                    splitRect, UnityEditor.MouseCursor.ResizeHorizontal).x,
                MinListWidth,
                UnityEngine.Mathf.Max(MinListWidth, position.width - RightMinWidth));

            var oldColor = UnityEngine.GUI.color;
            UnityEngine.GUI.color = new UnityEngine.Color(0f, 0f, 0f, 0.3f);
            UnityEngine.GUI.DrawTexture(
                new UnityEngine.Rect(_listWidth, top, 1f, position.height - top),
                UnityEngine.Texture2D.whiteTexture);
            UnityEngine.GUI.color = oldColor;

            var detailRect = new UnityEngine.Rect(_listWidth + 1f, top,
                position.width - _listWidth - 1f, position.height - top);
            if (detailRect.width > 0f)
            {
                UnityEngine.GUILayout.BeginArea(detailRect);
                DrawDetailPane();
                UnityEngine.GUILayout.EndArea();
            }

            ApplyPendingEdits();
        }

        private void DrawToolbar()
        {
            UnityEngine.GUILayout.BeginHorizontal(UnityEditor.EditorStyles.toolbar);

            if (_catalog == null)
            {
                if (UnityEngine.GUILayout.Button("创建常量配置", UnityEditor.EditorStyles.toolbarButton,
                        UnityEngine.GUILayout.Width(100f)))
                    CreateCatalog();
                UnityEngine.GUILayout.FlexibleSpace();
                UnityEngine.GUILayout.EndHorizontal();
                return;
            }

            if (UnityEngine.GUILayout.Button("保存", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(60f)))
            {
                SaveCatalog();
                _message = "已保存。";
                _messageIsError = false;
            }

            if (UnityEngine.GUILayout.Button("生成全部", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(80f)))
                GenerateAll();

            if (UnityEngine.GUILayout.Button("定位配置", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(80f)))
                UnityEditor.EditorGUIUtility.PingObject(_catalog);

            if (UnityEngine.GUILayout.Button("定位输出", UnityEditor.EditorStyles.toolbarButton,
                    UnityEngine.GUILayout.Width(80f)))
                RevealOutput();

            UnityEngine.GUILayout.FlexibleSpace();

            var status = UnityEditor.EditorUtility.IsDirty(_catalog) ? "未保存" : "已保存";
            UnityEditor.EditorGUILayout.LabelField(
                _catalog.classes.Count + " 类 · " + status, UnityEditor.EditorStyles.miniLabel,
                UnityEngine.GUILayout.Width(120f));

            UnityEngine.GUILayout.EndHorizontal();
        }

        private void ClampSelection()
        {
            if (_catalog.classes == null)
                _catalog.classes = new System.Collections.Generic.List<HYC.Framework.Constants.ConstantClass>();
            if (_catalog.classes.Count == 0)
            {
                _selectedClass = -1;
                return;
            }
            if (_selectedClass < 0 || _selectedClass >= _catalog.classes.Count)
                _selectedClass = 0;
        }

        // ---------------------------------------------------------------- 左栏

        private void DrawLeftPane(UnityEngine.Rect rect)
        {
            UnityEngine.GUILayout.BeginArea(rect);

            UnityEngine.GUILayout.BeginHorizontal(UnityEditor.EditorStyles.toolbar);
            _search = UnityEditor.EditorGUILayout.TextField(_search ?? "",
                UnityEditor.EditorStyles.toolbarSearchField);
            UnityEngine.GUILayout.EndHorizontal();

            _leftScroll = UnityEditor.EditorGUILayout.BeginScrollView(_leftScroll,
                UnityEngine.GUILayout.ExpandHeight(true));

            var shown = 0;
            for (var i = 0; i < _catalog.classes.Count; i++)
            {
                var cls = _catalog.classes[i];
                if (cls == null || !MatchesSearch(cls))
                    continue;
                shown++;

                var oldColor = UnityEngine.GUI.backgroundColor;
                if (i == _selectedClass)
                    UnityEngine.GUI.backgroundColor = new UnityEngine.Color(0.35f, 0.6f, 1f);
                if (UnityEngine.GUILayout.Button(
                        string.IsNullOrEmpty(cls.className) ? "(未命名)" : cls.className,
                        UnityEditor.EditorStyles.toolbarButton))
                    _pendingSelectClass = i;
                UnityEngine.GUI.backgroundColor = oldColor;
            }

            if (_catalog.classes.Count == 0)
            {
                UnityEditor.EditorGUILayout.HelpBox("还没有常量类。点下方「+ 新建常量类」。",
                    UnityEditor.MessageType.Info);
            }
            else
            {
                // 搜索状态只换文案、不增删控件；过滤后的按钮列表在下一帧才按新搜索词重排。
                UnityEditor.EditorGUILayout.LabelField(
                    shown == 0 ? "没有匹配的常量类。" : " ", UnityEditor.EditorStyles.miniLabel);
            }

            UnityEditor.EditorGUILayout.EndScrollView();

            UnityEngine.GUILayout.BeginHorizontal();
            if (UnityEngine.GUILayout.Button("+ 新建常量类", UnityEngine.GUILayout.Height(22f)))
                AddClass();
            using (new UnityEditor.EditorGUI.DisabledScope(_selectedClass < 0))
            {
                if (UnityEngine.GUILayout.Button("− 删除", UnityEngine.GUILayout.Height(22f)))
                    _pendingRemoveClass = _selectedClass;
            }
            UnityEngine.GUILayout.EndHorizontal();

            UnityEngine.GUILayout.EndArea();
        }

        private bool MatchesSearch(HYC.Framework.Constants.ConstantClass cls)
        {
            if (string.IsNullOrWhiteSpace(_search))
                return true;
            return !string.IsNullOrEmpty(cls.className)
                   && cls.className.IndexOf(_search.Trim(),
                       System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ---------------------------------------------------------------- 右栏

        private void DrawDetailPane()
        {
            _detailScroll = UnityEditor.EditorGUILayout.BeginScrollView(_detailScroll,
                UnityEngine.GUILayout.ExpandHeight(true));

            if (_selectedClass < 0 || _selectedClass >= _catalog.classes.Count)
            {
                var hint = "左侧选择一个常量类，或新建一个。";
                if (!string.IsNullOrEmpty(_message))
                    hint += "\n" + _message;
                UnityEditor.EditorGUILayout.HelpBox(hint,
                    _messageIsError ? UnityEditor.MessageType.Error : UnityEditor.MessageType.Info);
                UnityEditor.EditorGUILayout.EndScrollView();
                return;
            }

            var cls = _catalog.classes[_selectedClass];
            if (cls == null)
            {
                UnityEditor.EditorGUILayout.HelpBox("该常量类数据为空。",
                    UnityEditor.MessageType.Error);
                UnityEditor.EditorGUILayout.EndScrollView();
                return;
            }

            UnityEngine.GUILayout.BeginHorizontal();
            UnityEngine.GUILayout.Space(6f);
            UnityEngine.GUILayout.BeginVertical();

            UnityEditor.EditorGUILayout.LabelField("常量类 · " + cls.className,
                UnityEditor.EditorStyles.boldLabel);
            UnityEditor.EditorGUILayout.LabelField(
                "生成到 " + HYC.Framework.Constants.Editor.ConstantCodeGen.FilePathFor(cls.className),
                UnityEditor.EditorStyles.miniLabel);
            UnityEngine.GUILayout.Space(4f);

            UnityEditor.EditorGUILayout.BeginHorizontal();
            UnityEditor.EditorGUILayout.LabelField("类名", UnityEngine.GUILayout.Width(50f));
            var newClassName = UnityEditor.EditorGUILayout.TextField(cls.className ?? "");
            if (newClassName != cls.className)
            {
                cls.className = newClassName;
                MarkDirty();
            }
            UnityEditor.EditorGUILayout.EndHorizontal();

            UnityEditor.EditorGUILayout.BeginHorizontal();
            UnityEditor.EditorGUILayout.LabelField("说明", UnityEngine.GUILayout.Width(50f));
            var newClassDescription = UnityEditor.EditorGUILayout.TextField(cls.description ?? "");
            if (newClassDescription != cls.description)
            {
                cls.description = newClassDescription;
                MarkDirty();
            }
            UnityEditor.EditorGUILayout.EndHorizontal();

            UnityEngine.GUILayout.Space(6f);
            UnityEditor.EditorGUILayout.LabelField("字段（" + cls.fields.Count + "）",
                UnityEditor.EditorStyles.boldLabel);

            for (var i = 0; i < cls.fields.Count; i++)
                DrawField(cls, i);

            if (UnityEngine.GUILayout.Button("+ 添加字段", UnityEngine.GUILayout.Width(100f)))
                AddField(cls);

            UnityEngine.GUILayout.Space(8f);

            var error = "";
            var valid = HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateClass(cls, _catalog, out error);
            string status;
            UnityEditor.MessageType statusType;
            if (!valid)
            {
                status = error;
                statusType = UnityEditor.MessageType.Error;
            }
            else if (!string.IsNullOrEmpty(_message))
            {
                status = _message;
                statusType = _messageIsError ? UnityEditor.MessageType.Error : UnityEditor.MessageType.Info;
            }
            else
            {
                status = "校验通过。";
                statusType = UnityEditor.MessageType.Info;
            }
            // 恒定一个 HelpBox：只换文案 / 类型，不按状态增删控件（IMGUI 控件集合每帧一致）。
            UnityEditor.EditorGUILayout.HelpBox(status, statusType);

            UnityEngine.GUILayout.Space(4f);

            UnityEditor.EditorGUILayout.BeginHorizontal();
            if (UnityEngine.GUILayout.Button("保存", UnityEngine.GUILayout.Width(70f)))
            {
                SaveCatalog();
                _message = "已保存。";
                _messageIsError = false;
            }
            if (UnityEngine.GUILayout.Button("生成此类", UnityEngine.GUILayout.Width(90f)))
                GenerateSelected(cls);
            if (UnityEngine.GUILayout.Button("打开生成文件", UnityEngine.GUILayout.Width(100f)))
                OpenGenerated(cls);
            if (UnityEngine.GUILayout.Button("定位输出目录", UnityEngine.GUILayout.Width(100f)))
                RevealOutput();
            UnityEditor.EditorGUILayout.EndHorizontal();

            _showPreview = UnityEditor.EditorGUILayout.Foldout(_showPreview, "预览生成的代码");
            if (_showPreview)
            {
                _previewScroll = UnityEditor.EditorGUILayout.BeginScrollView(_previewScroll,
                    UnityEngine.GUILayout.Height(220f));
                using (new UnityEditor.EditorGUI.DisabledScope(true))
                {
                    UnityEditor.EditorGUILayout.TextArea(
                        HYC.Framework.Constants.Editor.ConstantCodeGen.GenerateClassCode(cls),
                        UnityEngine.GUILayout.ExpandHeight(true));
                }
                UnityEditor.EditorGUILayout.EndScrollView();
            }

            UnityEngine.GUILayout.EndVertical();
            UnityEngine.GUILayout.Space(6f);
            UnityEngine.GUILayout.EndHorizontal();

            UnityEditor.EditorGUILayout.EndScrollView();
        }

        private void DrawField(HYC.Framework.Constants.ConstantClass cls, int index)
        {
            var field = cls.fields[index];
            if (field == null)
            {
                UnityEditor.EditorGUILayout.HelpBox("第 " + (index + 1) + " 个字段数据为空。",
                    UnityEditor.MessageType.Error);
                return;
            }

            UnityEditor.EditorGUILayout.BeginVertical(UnityEditor.EditorStyles.helpBox);

            UnityEditor.EditorGUILayout.BeginHorizontal();
            var oldName = field.name;
            var newName = UnityEditor.EditorGUILayout.TextField(field.name ?? "",
                UnityEngine.GUILayout.Width(150f));
            if (newName != oldName)
            {
                field.name = newName;
                MarkDirty();
            }

            DrawTypeDropdown(field);
            UnityEngine.GUILayout.FlexibleSpace();

            using (new UnityEditor.EditorGUI.DisabledScope(index == 0))
            {
                if (UnityEngine.GUILayout.Button("↑", UnityEngine.GUILayout.Width(22f)))
                {
                    _pendingMoveFieldFrom = index;
                    _pendingMoveFieldTo = index - 1;
                }
            }
            using (new UnityEditor.EditorGUI.DisabledScope(index == cls.fields.Count - 1))
            {
                if (UnityEngine.GUILayout.Button("↓", UnityEngine.GUILayout.Width(22f)))
                {
                    _pendingMoveFieldFrom = index;
                    _pendingMoveFieldTo = index + 1;
                }
            }
            if (UnityEngine.GUILayout.Button("×", UnityEngine.GUILayout.Width(24f)))
                _pendingRemoveField = index;
            UnityEditor.EditorGUILayout.EndHorizontal();

            UnityEditor.EditorGUI.BeginChangeCheck();
            DrawValue(field);
            if (UnityEditor.EditorGUI.EndChangeCheck())
                MarkDirty();

            var oldDescription = field.description;
            var newDescription = UnityEditor.EditorGUILayout.TextField("说明", field.description ?? "");
            if (newDescription != oldDescription)
            {
                field.description = newDescription;
                MarkDirty();
            }

            UnityEditor.EditorGUILayout.EndVertical();
        }

        private void DrawTypeDropdown(HYC.Framework.Constants.ConstantField field)
        {
            var current = new HYC.Framework.Config.Editor.ConfigFieldTypeMenu.Selection
            {
                type = field.type,
            };
            var label = HYC.Framework.Config.Editor.ConfigFieldTypeMenu.GetLabel(current);
            if (!UnityEngine.GUILayout.Button(label, UnityEditor.EditorStyles.popup,
                    UnityEngine.GUILayout.Width(170f)))
                return;

            var rect = UnityEngine.GUILayoutUtility.GetLastRect();
            var menu = HYC.Framework.Config.Editor.ConfigFieldTypeMenu.BuildMenu(
                current,
                HYC.Framework.Constants.ConstantFieldTypes.UnsupportedReason,
                selection =>
                {
                    if (selection.type == field.type)
                        return;
                    field.type = selection.type;
                    ResetValue(field);
                    MarkDirty();
                });
            menu.DropDown(rect);
        }

        private void DrawValue(HYC.Framework.Constants.ConstantField field)
        {
            switch (field.type)
            {
                case HYC.Framework.Config.ConfigFieldType.String:
                    field.stringValue = UnityEditor.EditorGUILayout.TextField(
                        "值", field.stringValue ?? "");
                    break;
                case HYC.Framework.Config.ConfigFieldType.Int:
                    field.numberValue = Clamp(
                        UnityEditor.EditorGUILayout.LongField("值", field.numberValue),
                        int.MinValue, int.MaxValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Long:
                    field.numberValue = UnityEditor.EditorGUILayout.LongField("值", field.numberValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Short:
                    field.numberValue = Clamp(
                        UnityEditor.EditorGUILayout.LongField("值", field.numberValue),
                        short.MinValue, short.MaxValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Byte:
                    field.numberValue = Clamp(
                        UnityEditor.EditorGUILayout.LongField("值", field.numberValue),
                        byte.MinValue, byte.MaxValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.UInt:
                    field.numberValue = Clamp(
                        UnityEditor.EditorGUILayout.LongField("值", field.numberValue),
                        uint.MinValue, uint.MaxValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Float:
                    field.realValue = UnityEditor.EditorGUILayout.FloatField(
                        "值", (float)field.realValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Double:
                    field.realValue = UnityEditor.EditorGUILayout.DoubleField("值", field.realValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Decimal:
                    field.decimalValue = UnityEditor.EditorGUILayout.TextField(
                        "值", field.decimalValue ?? "0");
                    break;
                case HYC.Framework.Config.ConfigFieldType.Bool:
                    field.boolValue = UnityEditor.EditorGUILayout.Toggle("值", field.boolValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Char:
                    DrawCharValue(field);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Vector2:
                {
                    var value = UnityEditor.EditorGUILayout.Vector2Field("值",
                        new UnityEngine.Vector2(field.vectorValue.x, field.vectorValue.y));
                    field.vectorValue = new UnityEngine.Vector4(value.x, value.y,
                        field.vectorValue.z, field.vectorValue.w);
                    break;
                }
                case HYC.Framework.Config.ConfigFieldType.Vector3:
                {
                    var value = UnityEditor.EditorGUILayout.Vector3Field("值",
                        new UnityEngine.Vector3(field.vectorValue.x, field.vectorValue.y,
                            field.vectorValue.z));
                    field.vectorValue = new UnityEngine.Vector4(value.x, value.y, value.z,
                        field.vectorValue.w);
                    break;
                }
                case HYC.Framework.Config.ConfigFieldType.Vector4:
                {
                    var value = UnityEditor.EditorGUILayout.Vector4Field("值", field.vectorValue);
                    field.vectorValue = value;
                    break;
                }
                case HYC.Framework.Config.ConfigFieldType.Vector2Int:
                    field.vector2IntValue = UnityEditor.EditorGUILayout.Vector2IntField(
                        "值", field.vector2IntValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Vector3Int:
                    field.vector3IntValue = UnityEditor.EditorGUILayout.Vector3IntField(
                        "值", field.vector3IntValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Quaternion:
                {
                    var value = UnityEditor.EditorGUILayout.Vector4Field("值 (x,y,z,w)",
                        new UnityEngine.Vector4(field.quaternionValue.x, field.quaternionValue.y,
                            field.quaternionValue.z, field.quaternionValue.w));
                    field.quaternionValue = new UnityEngine.Quaternion(value.x, value.y, value.z, value.w);
                    break;
                }
                case HYC.Framework.Config.ConfigFieldType.Color:
                    field.colorValue = UnityEditor.EditorGUILayout.ColorField("值", field.colorValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Color32:
                {
                    var color = UnityEditor.EditorGUILayout.ColorField("值",
                        (UnityEngine.Color)field.color32Value);
                    field.color32Value = color;
                    break;
                }
                case HYC.Framework.Config.ConfigFieldType.Rect:
                    field.rectValue = UnityEditor.EditorGUILayout.RectField("值", field.rectValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.RectInt:
                    field.rectIntValue = UnityEditor.EditorGUILayout.RectIntField(
                        "值", field.rectIntValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Bounds:
                    field.boundsValue = UnityEditor.EditorGUILayout.BoundsField("值", field.boundsValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.BoundsInt:
                    field.boundsIntValue = UnityEditor.EditorGUILayout.BoundsIntField(
                        "值", field.boundsIntValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.LayerMask:
                    DrawLayerMaskValue(field);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Gradient:
                    EnsureGradient(field);
                    field.gradientValue = UnityEditor.EditorGUILayout.GradientField(
                        "值", field.gradientValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.AnimationCurve:
                    EnsureCurve(field);
                    field.curveValue = UnityEditor.EditorGUILayout.CurveField("值", field.curveValue);
                    break;
                case HYC.Framework.Config.ConfigFieldType.RectOffset:
                    DrawRectOffsetValue(field);
                    break;
                default:
                    UnityEditor.EditorGUILayout.LabelField(
                        "不支持的常量类型：" + field.type, UnityEditor.EditorStyles.miniLabel);
                    break;
            }
        }

        private static void DrawCharValue(HYC.Framework.Constants.ConstantField field)
        {
            var code = (int)field.numberValue;
            var text = code <= 0 ? "" : ((char)code).ToString();
            var newText = UnityEditor.EditorGUILayout.TextField("值", text);
            if (newText != text)
            {
                code = string.IsNullOrEmpty(newText) ? 0 : newText[0];
                field.numberValue = code;
            }

            var display = code <= 0
                ? "字符码 0（'\\0'）"
                : "字符码 " + code + "（'" + (char)code + "'）";
            UnityEditor.EditorGUILayout.LabelField(display, UnityEditor.EditorStyles.miniLabel);
        }

        private static void DrawLayerMaskValue(HYC.Framework.Constants.ConstantField field)
        {
            if (s_layerNames == null)
            {
                s_layerNames = new string[32];
                for (var i = 0; i < 32; i++)
                {
                    var name = UnityEngine.LayerMask.LayerToName(i);
                    s_layerNames[i] = string.IsNullOrEmpty(name) ? "Layer " + i : i + ": " + name;
                }
            }

            var mask = UnityEditor.EditorGUILayout.MaskField("值", (int)field.numberValue, s_layerNames);
            field.numberValue = mask;
        }

        private static void DrawRectOffsetValue(HYC.Framework.Constants.ConstantField field)
        {
            if (field.rectOffsetValue == null)
                field.rectOffsetValue = new UnityEngine.RectOffset();
            var value = field.rectOffsetValue;

            UnityEditor.EditorGUILayout.BeginHorizontal();
            UnityEditor.EditorGUILayout.LabelField("值", UnityEngine.GUILayout.Width(48f));
            value.left = UnityEditor.EditorGUILayout.IntField("L", value.left,
                UnityEngine.GUILayout.Width(60f));
            value.right = UnityEditor.EditorGUILayout.IntField("R", value.right,
                UnityEngine.GUILayout.Width(60f));
            value.top = UnityEditor.EditorGUILayout.IntField("T", value.top,
                UnityEngine.GUILayout.Width(60f));
            value.bottom = UnityEditor.EditorGUILayout.IntField("B", value.bottom,
                UnityEngine.GUILayout.Width(60f));
            UnityEditor.EditorGUILayout.EndHorizontal();
        }

        private static void EnsureGradient(HYC.Framework.Constants.ConstantField field)
        {
            if (field.gradientValue == null)
                field.gradientValue = new UnityEngine.Gradient();
        }

        private static void EnsureCurve(HYC.Framework.Constants.ConstantField field)
        {
            if (field.curveValue == null)
                field.curveValue = new UnityEngine.AnimationCurve();
        }

        private static long Clamp(long value, long min, long max)
            => value < min ? min : value > max ? max : value;

        private static void ResetValue(HYC.Framework.Constants.ConstantField field)
        {
            switch (field.type)
            {
                case HYC.Framework.Config.ConfigFieldType.String:
                    field.stringValue = "";
                    break;
                case HYC.Framework.Config.ConfigFieldType.Int:
                case HYC.Framework.Config.ConfigFieldType.Long:
                case HYC.Framework.Config.ConfigFieldType.Short:
                case HYC.Framework.Config.ConfigFieldType.Byte:
                case HYC.Framework.Config.ConfigFieldType.UInt:
                case HYC.Framework.Config.ConfigFieldType.Char:
                case HYC.Framework.Config.ConfigFieldType.LayerMask:
                    field.numberValue = 0;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Float:
                case HYC.Framework.Config.ConfigFieldType.Double:
                    field.realValue = 0d;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Decimal:
                    field.decimalValue = "0";
                    break;
                case HYC.Framework.Config.ConfigFieldType.Bool:
                    field.boolValue = false;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Vector2:
                case HYC.Framework.Config.ConfigFieldType.Vector3:
                case HYC.Framework.Config.ConfigFieldType.Vector4:
                    field.vectorValue = UnityEngine.Vector4.zero;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Vector2Int:
                    field.vector2IntValue = UnityEngine.Vector2Int.zero;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Vector3Int:
                    field.vector3IntValue = UnityEngine.Vector3Int.zero;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Quaternion:
                    field.quaternionValue = UnityEngine.Quaternion.identity;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Color:
                    field.colorValue = UnityEngine.Color.white;
                    break;
                case HYC.Framework.Config.ConfigFieldType.Color32:
                    field.color32Value = new UnityEngine.Color32(255, 255, 255, 255);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Rect:
                    field.rectValue = new UnityEngine.Rect(0f, 0f, 1f, 1f);
                    break;
                case HYC.Framework.Config.ConfigFieldType.RectInt:
                    field.rectIntValue = new UnityEngine.RectInt(0, 0, 1, 1);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Bounds:
                    field.boundsValue = new UnityEngine.Bounds(
                        UnityEngine.Vector3.zero, UnityEngine.Vector3.one);
                    break;
                case HYC.Framework.Config.ConfigFieldType.BoundsInt:
                    field.boundsIntValue = new UnityEngine.BoundsInt(
                        UnityEngine.Vector3Int.zero, UnityEngine.Vector3Int.one);
                    break;
                case HYC.Framework.Config.ConfigFieldType.Gradient:
                    field.gradientValue = new UnityEngine.Gradient();
                    break;
                case HYC.Framework.Config.ConfigFieldType.AnimationCurve:
                    field.curveValue = new UnityEngine.AnimationCurve();
                    break;
                case HYC.Framework.Config.ConfigFieldType.RectOffset:
                    field.rectOffsetValue = new UnityEngine.RectOffset();
                    break;
            }
        }

        // ---------------------------------------------------------------- 结构增删

        private void AddClass()
        {
            var name = UniqueClassName("NewConstants");
            _catalog.classes.Add(new HYC.Framework.Constants.ConstantClass { className = name });
            _pendingSelectClass = _catalog.classes.Count - 1;
            MarkDirty();
        }

        private string UniqueClassName(string baseName)
        {
            var name = baseName;
            var suffix = 1;
            while (ClassNameExists(name))
                name = baseName + suffix++;
            return name;
        }

        private bool ClassNameExists(string name)
        {
            for (var i = 0; i < _catalog.classes.Count; i++)
            {
                var cls = _catalog.classes[i];
                if (cls != null && string.Equals(cls.className, name,
                        System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void AddField(HYC.Framework.Constants.ConstantClass cls)
        {
            var field = new HYC.Framework.Constants.ConstantField
            {
                name = UniqueFieldName(cls, "NewConstant"),
                type = HYC.Framework.Config.ConfigFieldType.Int,
            };
            ResetValue(field);
            cls.fields.Add(field);
            MarkDirty();
        }

        private static string UniqueFieldName(HYC.Framework.Constants.ConstantClass cls, string baseName)
        {
            var name = baseName;
            var suffix = 1;
            while (FieldNameExists(cls, name))
                name = baseName + suffix++;
            return name;
        }

        private static bool FieldNameExists(HYC.Framework.Constants.ConstantClass cls, string name)
        {
            for (var i = 0; i < cls.fields.Count; i++)
            {
                var field = cls.fields[i];
                if (field != null && string.Equals(field.name, name, System.StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private void ApplyPendingEdits()
        {
            if (_pendingRemoveClass >= 0)
            {
                var index = _pendingRemoveClass;
                _pendingRemoveClass = -1;
                _pendingSelectClass = -1;
                _pendingRemoveField = -1;
                _pendingMoveFieldFrom = -1;
                _pendingMoveFieldTo = -1;
                if (index >= 0 && index < _catalog.classes.Count)
                {
                    _catalog.classes.RemoveAt(index);
                    _selectedClass = _catalog.classes.Count == 0
                        ? -1
                        : UnityEngine.Mathf.Clamp(index, 0, _catalog.classes.Count - 1);
                    MarkDirty();
                }
                return;
            }

            // 选中变化延迟到本帧绘制结束：右栏本帧仍按旧选中绘制，下一帧再换类，
            // 保证 Layout / Repaint 两趟控件集合一致。
            if (_pendingSelectClass >= 0)
            {
                _selectedClass = _pendingSelectClass;
                _pendingSelectClass = -1;
                _pendingRemoveField = -1;
                _pendingMoveFieldFrom = -1;
                _pendingMoveFieldTo = -1;
                Repaint();
                return;
            }

            if (_selectedClass < 0 || _selectedClass >= _catalog.classes.Count)
            {
                _pendingRemoveField = -1;
                _pendingMoveFieldFrom = -1;
                _pendingMoveFieldTo = -1;
                return;
            }

            var cls = _catalog.classes[_selectedClass];
            if (cls == null)
                return;

            if (_pendingRemoveField >= 0)
            {
                if (_pendingRemoveField < cls.fields.Count)
                {
                    cls.fields.RemoveAt(_pendingRemoveField);
                    MarkDirty();
                }
                _pendingRemoveField = -1;
            }

            if (_pendingMoveFieldFrom >= 0 && _pendingMoveFieldTo >= 0
                && _pendingMoveFieldFrom < cls.fields.Count && _pendingMoveFieldTo < cls.fields.Count)
            {
                var tmp = cls.fields[_pendingMoveFieldFrom];
                cls.fields[_pendingMoveFieldFrom] = cls.fields[_pendingMoveFieldTo];
                cls.fields[_pendingMoveFieldTo] = tmp;
                MarkDirty();
            }
            _pendingMoveFieldFrom = -1;
            _pendingMoveFieldTo = -1;
        }

        // ---------------------------------------------------------------- 生成

        private void GenerateAll()
        {
            SaveCatalog();
            var written = HYC.Framework.Constants.Editor.ConstantCodeGen.WriteAll(
                _catalog, out var errors);
            if (errors.Count > 0)
            {
                _message = string.Join("\n", errors);
                _messageIsError = true;
            }
            else if (written == 0)
            {
                _message = "没有常量类可生成。";
                _messageIsError = false;
            }
            else
            {
                _message = "已生成 " + written + " 个常量类到 "
                           + HYC.Framework.Constants.Editor.ConstantCodeGen.OutputDir;
                _messageIsError = false;
                MarkDirty();
                UnityEditor.AssetDatabase.SaveAssetIfDirty(_catalog);
            }
        }

        private void GenerateSelected(HYC.Framework.Constants.ConstantClass cls)
        {
            SaveCatalog();
            if (HYC.Framework.Constants.Editor.ConstantCodeGen.WriteClass(cls, _catalog, out var error))
            {
                MarkDirty();
                UnityEditor.AssetDatabase.SaveAssetIfDirty(_catalog);
                _message = "已生成 " + HYC.Framework.Constants.Editor.ConstantCodeGen.FilePathFor(cls.className);
                _messageIsError = false;
            }
            else
            {
                _message = "生成失败：" + error;
                _messageIsError = true;
            }
        }

        private void OpenGenerated(HYC.Framework.Constants.ConstantClass cls)
        {
            var path = HYC.Framework.Constants.Editor.ConstantCodeGen.FilePathFor(cls.className);
            var script = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.MonoScript>(path);
            if (script != null)
            {
                UnityEditor.AssetDatabase.OpenAsset(script);
                return;
            }
            _message = "还没有生成文件，请先点「生成此类」。";
            _messageIsError = true;
        }

        private void RevealOutput()
        {
            var relative = HYC.Framework.Constants.Editor.ConstantCodeGen.OutputDir;
            var absolute = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(),
                relative.Replace('/', System.IO.Path.DirectorySeparatorChar));
            if (!System.IO.Directory.Exists(absolute))
            {
                _message = "输出目录还不存在，先生成一次。";
                _messageIsError = true;
                return;
            }
            UnityEditor.EditorUtility.RevealInFinder(absolute);
        }

        // ---------------------------------------------------------------- 目录

        private static void EnsureFolder(string projectRelativeDir)
        {
            if (string.IsNullOrEmpty(projectRelativeDir))
                return;
            var dir = projectRelativeDir.Replace('\\', '/').Trim('/');
            if (UnityEditor.AssetDatabase.IsValidFolder(dir))
                return;

            var parts = dir.Split('/');
            var current = parts[0];
            if (!UnityEditor.AssetDatabase.IsValidFolder(current))
                UnityEditor.AssetDatabase.CreateFolder("Assets", parts[0]);
            for (var i = 1; i < parts.Length; i++)
            {
                var parent = current;
                current = parent + "/" + parts[i];
                if (!UnityEditor.AssetDatabase.IsValidFolder(current))
                    UnityEditor.AssetDatabase.CreateFolder(parent, parts[i]);
            }
        }
    }
}
