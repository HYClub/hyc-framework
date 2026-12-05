namespace HYC.Framework.Constants.Editor
{
    /// <summary>
    /// 常量配置 → C# 静态类。生成物落 <see cref="HYC.Framework.Editor.GeneratedPaths.Constants"/>，
    /// 命名空间取 <c>{生成代码命名空间 root}.Constants</c>（<see cref="HYC.Framework.Editor.HYCSettings.ConstantsCodeNamespace"/>）。
    /// <para>
    /// 生成规则：<b>基础类型用 <c>public const</c></b>（可用于 attribute / 默认参数 / <c>const</c> 上下文），
    /// <b>Unity 结构体、曲线、RectOffset 用 <c>public static readonly</c></b>（C# 不允许这些类型做 const）。
    /// </para>
    /// <para>
    /// 校验与生成共用同一份类型白名单（<see cref="HYC.Framework.Constants.ConstantFieldTypes"/>），
    /// 避免「UI 能选、生成期才炸」。生成前必须整体通过校验——任何一条不合法都不写盘，不产出半套代码。
    /// </para>
    /// </summary>
    public static class ConstantCodeGen
    {
        /// <summary>生成代码目录（工程相对）。</summary>
        public static string OutputDir => HYC.Framework.Editor.GeneratedPaths.Constants;

        /// <summary>生成代码命名空间。</summary>
        public static string CodeNamespace => HYC.Framework.Editor.HYCSettings.ConstantsCodeNamespace;

        /// <summary>某个常量类的生成文件路径（工程相对）。</summary>
        public static string FilePathFor(string className) => OutputDir + "/" + className + ".cs";

        // ---------------------------------------------------------------- 校验

        /// <summary>整份配置校验；<paramref name="errors"/> 为可直接展示的中文原因。</summary>
        public static bool Validate(HYC.Framework.Constants.ConstantCatalog catalog,
            out System.Collections.Generic.List<string> errors)
        {
            errors = new System.Collections.Generic.List<string>();
            if (catalog == null)
            {
                errors.Add("常量配置为空");
                return false;
            }
            if (catalog.classes == null)
            {
                errors.Add("常量配置的 classes 列表为空");
                return false;
            }

            for (var i = 0; i < catalog.classes.Count; i++)
            {
                if (!ValidateClass(catalog.classes[i], catalog, out var error))
                    errors.Add($"第 {i + 1} 个常量类：{error}");
            }
            return errors.Count == 0;
        }

        /// <summary>单个常量类校验（含与同 catalog 其它类的重名检查）。</summary>
        public static bool ValidateClass(HYC.Framework.Constants.ConstantClass cls,
            HYC.Framework.Constants.ConstantCatalog catalog, out string error)
        {
            error = null;
            if (cls == null)
            {
                error = "常量类为空";
                return false;
            }
            if (!HYC.Framework.Config.Editor.ConfigTemplateCodeGen.IsValidIdentifier(cls.className))
            {
                error = $"类名「{cls.className}」不是合法的 C# 标识符（或为关键字）";
                return false;
            }

            if (catalog != null && catalog.classes != null)
            {
                for (var i = 0; i < catalog.classes.Count; i++)
                {
                    var other = catalog.classes[i];
                    if (other == null || ReferenceEquals(other, cls))
                        continue;
                    if (string.Equals(other.className, cls.className, System.StringComparison.OrdinalIgnoreCase))
                    {
                        error = $"类名「{cls.className}」与另一个常量类重复（文件名不区分大小写）";
                        return false;
                    }
                }
            }

            if (cls.fields == null)
            {
                error = "字段列表为空";
                return false;
            }

            var names = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            for (var i = 0; i < cls.fields.Count; i++)
            {
                var field = cls.fields[i];
                if (!ValidateField(field, out var fieldError))
                {
                    error = $"第 {i + 1} 个字段：{fieldError}";
                    return false;
                }
                if (!names.Add(field.name))
                {
                    error = $"字段名「{field.name}」重复";
                    return false;
                }
            }
            return true;
        }

        /// <summary>单个字段校验：标识符、类型白名单、值范围 / 可解析性。</summary>
        public static bool ValidateField(HYC.Framework.Constants.ConstantField field, out string error)
        {
            error = null;
            if (field == null)
            {
                error = "字段为空";
                return false;
            }
            if (!HYC.Framework.Config.Editor.ConfigTemplateCodeGen.IsValidIdentifier(field.name))
            {
                error = $"字段名「{field.name}」不是合法的 C# 标识符（或为关键字）";
                return false;
            }
            if (!HYC.Framework.Constants.ConstantFieldTypes.IsSupported(field.type))
            {
                error = $"字段「{field.name}」的类型 {field.type} 不能作为常量生成";
                return false;
            }

            switch (field.type)
            {
                case HYC.Framework.Config.ConfigFieldType.Int:
                    if (field.numberValue < int.MinValue || field.numberValue > int.MaxValue)
                    {
                        error = $"字段「{field.name}」的值 {field.numberValue} 超出 int 范围";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.Short:
                    if (field.numberValue < short.MinValue || field.numberValue > short.MaxValue)
                    {
                        error = $"字段「{field.name}」的值 {field.numberValue} 超出 short 范围";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.Byte:
                    if (field.numberValue < byte.MinValue || field.numberValue > byte.MaxValue)
                    {
                        error = $"字段「{field.name}」的值 {field.numberValue} 超出 byte 范围";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.UInt:
                    if (field.numberValue < uint.MinValue || field.numberValue > uint.MaxValue)
                    {
                        error = $"字段「{field.name}」的值 {field.numberValue} 超出 uint 范围";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.Char:
                    if (field.numberValue < char.MinValue || field.numberValue > char.MaxValue)
                    {
                        error = $"字段「{field.name}」的字符码 {field.numberValue} 超出 char 范围（0~65535）";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.LayerMask:
                    if (field.numberValue < int.MinValue || field.numberValue > int.MaxValue)
                    {
                        error = $"字段「{field.name}」的 LayerMask 位掩码 {field.numberValue} 超出 int 范围";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.Float:
                    if (!double.IsNaN(field.realValue) && !double.IsInfinity(field.realValue)
                        && (field.realValue < -float.MaxValue || field.realValue > float.MaxValue))
                    {
                        error = $"字段「{field.name}」的值 {field.realValue} 超出 float 范围";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.Decimal:
                    if (!TryParseDecimal(field.decimalValue, out _))
                    {
                        error = $"字段「{field.name}」的 Decimal 值「{field.decimalValue}」无法解析";
                        return false;
                    }
                    break;
                case HYC.Framework.Config.ConfigFieldType.Color:
                    if (!IsFinite(field.colorValue.r) || !IsFinite(field.colorValue.g)
                        || !IsFinite(field.colorValue.b) || !IsFinite(field.colorValue.a))
                    {
                        error = $"字段「{field.name}」的颜色分量必须是有限数值";
                        return false;
                    }
                    break;
            }
            return true;
        }

        // ---------------------------------------------------------------- 生成

        /// <summary>生成一个常量类的 C# 源码（不含自动生成头；写盘请走 <see cref="WriteClass"/>）。</summary>
        public static string GenerateClassCode(HYC.Framework.Constants.ConstantClass cls)
            => GenerateClassCode(cls, CodeNamespace);

        /// <summary>生成一个常量类的 C# 源码（显式命名空间；测试与多命名空间场景用）。</summary>
        public static string GenerateClassCode(HYC.Framework.Constants.ConstantClass cls, string codeNamespace)
        {
            var sb = new System.Text.StringBuilder();
            if (cls == null)
                return string.Empty;

            var ns = string.IsNullOrWhiteSpace(codeNamespace) ? "Default.Constants" : codeNamespace.Trim();
            sb.AppendLine("namespace " + ns);
            sb.AppendLine("{");
            if (!string.IsNullOrWhiteSpace(cls.description))
                sb.AppendLine("    /// <summary>" + XmlEscape(cls.description) + "</summary>");
            sb.AppendLine("    public static class " + cls.className);
            sb.AppendLine("    {");

            if (cls.fields != null)
            {
                for (var i = 0; i < cls.fields.Count; i++)
                {
                    var field = cls.fields[i];
                    if (field == null)
                        continue;
                    if (!string.IsNullOrWhiteSpace(field.description))
                        sb.AppendLine("        /// <summary>" + XmlEscape(field.description) + "</summary>");

                    var keyword = IsConstType(field.type) ? "const" : "static readonly";
                    sb.Append("        public ").Append(keyword).Append(' ')
                      .Append(CSharpTypeName(field.type)).Append(' ')
                      .Append(field.name).Append(" = ")
                      .Append(FormatValue(field)).AppendLine(";");
                }
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        /// <summary>把字段值写成一个 C# 字面量 / 构造表达式。前置条件：<see cref="ValidateField"/> 通过。</summary>
        public static string FormatValue(HYC.Framework.Constants.ConstantField field)
        {
            if (field == null)
                return "default";

            switch (field.type)
            {
                case HYC.Framework.Config.ConfigFieldType.String:
                    return Quote(field.stringValue ?? "");
                case HYC.Framework.Config.ConfigFieldType.Int:
                    return field.numberValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                case HYC.Framework.Config.ConfigFieldType.Long:
                    return field.numberValue == long.MinValue
                        ? "long.MinValue"
                        : field.numberValue.ToString(System.Globalization.CultureInfo.InvariantCulture) + "L";
                case HYC.Framework.Config.ConfigFieldType.Short:
                    return ((short)field.numberValue).ToString(System.Globalization.CultureInfo.InvariantCulture);
                case HYC.Framework.Config.ConfigFieldType.Byte:
                    return ((byte)field.numberValue).ToString(System.Globalization.CultureInfo.InvariantCulture);
                case HYC.Framework.Config.ConfigFieldType.UInt:
                    return ((uint)field.numberValue).ToString(System.Globalization.CultureInfo.InvariantCulture) + "u";
                case HYC.Framework.Config.ConfigFieldType.Float:
                    return FloatLiteral((float)field.realValue);
                case HYC.Framework.Config.ConfigFieldType.Double:
                    return DoubleLiteral(field.realValue);
                case HYC.Framework.Config.ConfigFieldType.Decimal:
                    return DecimalLiteral(field.decimalValue);
                case HYC.Framework.Config.ConfigFieldType.Bool:
                    return field.boolValue ? "true" : "false";
                case HYC.Framework.Config.ConfigFieldType.Char:
                    return CharLiteral((char)field.numberValue);
                case HYC.Framework.Config.ConfigFieldType.Vector2:
                    return "new UnityEngine.Vector2(" + FloatLiteral(field.vectorValue.x)
                           + ", " + FloatLiteral(field.vectorValue.y) + ")";
                case HYC.Framework.Config.ConfigFieldType.Vector3:
                    return "new UnityEngine.Vector3(" + FloatLiteral(field.vectorValue.x)
                           + ", " + FloatLiteral(field.vectorValue.y)
                           + ", " + FloatLiteral(field.vectorValue.z) + ")";
                case HYC.Framework.Config.ConfigFieldType.Vector4:
                    return "new UnityEngine.Vector4(" + FloatLiteral(field.vectorValue.x)
                           + ", " + FloatLiteral(field.vectorValue.y)
                           + ", " + FloatLiteral(field.vectorValue.z)
                           + ", " + FloatLiteral(field.vectorValue.w) + ")";
                case HYC.Framework.Config.ConfigFieldType.Vector2Int:
                    return "new UnityEngine.Vector2Int(" + field.vector2IntValue.x
                           + ", " + field.vector2IntValue.y + ")";
                case HYC.Framework.Config.ConfigFieldType.Vector3Int:
                    return "new UnityEngine.Vector3Int(" + field.vector3IntValue.x
                           + ", " + field.vector3IntValue.y
                           + ", " + field.vector3IntValue.z + ")";
                case HYC.Framework.Config.ConfigFieldType.Quaternion:
                    return "new UnityEngine.Quaternion(" + FloatLiteral(field.quaternionValue.x)
                           + ", " + FloatLiteral(field.quaternionValue.y)
                           + ", " + FloatLiteral(field.quaternionValue.z)
                           + ", " + FloatLiteral(field.quaternionValue.w) + ")";
                case HYC.Framework.Config.ConfigFieldType.Color:
                    return "new UnityEngine.Color(" + FloatLiteral(field.colorValue.r)
                           + ", " + FloatLiteral(field.colorValue.g)
                           + ", " + FloatLiteral(field.colorValue.b)
                           + ", " + FloatLiteral(field.colorValue.a) + ")";
                case HYC.Framework.Config.ConfigFieldType.Color32:
                    return "new UnityEngine.Color32((byte)" + field.color32Value.r
                           + ", (byte)" + field.color32Value.g
                           + ", (byte)" + field.color32Value.b
                           + ", (byte)" + field.color32Value.a + ")";
                case HYC.Framework.Config.ConfigFieldType.Rect:
                    return "new UnityEngine.Rect(" + FloatLiteral(field.rectValue.x)
                           + ", " + FloatLiteral(field.rectValue.y)
                           + ", " + FloatLiteral(field.rectValue.width)
                           + ", " + FloatLiteral(field.rectValue.height) + ")";
                case HYC.Framework.Config.ConfigFieldType.RectInt:
                    return "new UnityEngine.RectInt(" + field.rectIntValue.x
                           + ", " + field.rectIntValue.y
                           + ", " + field.rectIntValue.width
                           + ", " + field.rectIntValue.height + ")";
                case HYC.Framework.Config.ConfigFieldType.Bounds:
                    return "new UnityEngine.Bounds(new UnityEngine.Vector3("
                           + FloatLiteral(field.boundsValue.center.x) + ", "
                           + FloatLiteral(field.boundsValue.center.y) + ", "
                           + FloatLiteral(field.boundsValue.center.z)
                           + "), new UnityEngine.Vector3("
                           + FloatLiteral(field.boundsValue.size.x) + ", "
                           + FloatLiteral(field.boundsValue.size.y) + ", "
                           + FloatLiteral(field.boundsValue.size.z) + "))";
                case HYC.Framework.Config.ConfigFieldType.BoundsInt:
                    return "new UnityEngine.BoundsInt(new UnityEngine.Vector3Int("
                           + field.boundsIntValue.position.x + ", "
                           + field.boundsIntValue.position.y + ", "
                           + field.boundsIntValue.position.z
                           + "), new UnityEngine.Vector3Int("
                           + field.boundsIntValue.size.x + ", "
                           + field.boundsIntValue.size.y + ", "
                           + field.boundsIntValue.size.z + "))";
                case HYC.Framework.Config.ConfigFieldType.LayerMask:
                    return "(UnityEngine.LayerMask)" + ((int)field.numberValue).ToString(
                        System.Globalization.CultureInfo.InvariantCulture);
                case HYC.Framework.Config.ConfigFieldType.Gradient:
                    return GradientLiteral(field);
                case HYC.Framework.Config.ConfigFieldType.AnimationCurve:
                    return CurveLiteral(field);
                case HYC.Framework.Config.ConfigFieldType.RectOffset:
                    return field.rectOffsetValue == null
                        ? "new UnityEngine.RectOffset()"
                        : "new UnityEngine.RectOffset(" + field.rectOffsetValue.left
                          + ", " + field.rectOffsetValue.right
                          + ", " + field.rectOffsetValue.top
                          + ", " + field.rectOffsetValue.bottom + ")";
                default:
                    return "default";
            }
        }

        /// <summary>字段类型对应的 C# 声明类型名（Unity 类型写全名，生成物不依赖 using）。</summary>
        public static string CSharpTypeName(HYC.Framework.Config.ConfigFieldType type)
        {
            switch (type)
            {
                case HYC.Framework.Config.ConfigFieldType.String: return "string";
                case HYC.Framework.Config.ConfigFieldType.Int: return "int";
                case HYC.Framework.Config.ConfigFieldType.Long: return "long";
                case HYC.Framework.Config.ConfigFieldType.Short: return "short";
                case HYC.Framework.Config.ConfigFieldType.Byte: return "byte";
                case HYC.Framework.Config.ConfigFieldType.UInt: return "uint";
                case HYC.Framework.Config.ConfigFieldType.Float: return "float";
                case HYC.Framework.Config.ConfigFieldType.Double: return "double";
                case HYC.Framework.Config.ConfigFieldType.Decimal: return "decimal";
                case HYC.Framework.Config.ConfigFieldType.Bool: return "bool";
                case HYC.Framework.Config.ConfigFieldType.Char: return "char";
                case HYC.Framework.Config.ConfigFieldType.Vector2: return "UnityEngine.Vector2";
                case HYC.Framework.Config.ConfigFieldType.Vector3: return "UnityEngine.Vector3";
                case HYC.Framework.Config.ConfigFieldType.Vector4: return "UnityEngine.Vector4";
                case HYC.Framework.Config.ConfigFieldType.Vector2Int: return "UnityEngine.Vector2Int";
                case HYC.Framework.Config.ConfigFieldType.Vector3Int: return "UnityEngine.Vector3Int";
                case HYC.Framework.Config.ConfigFieldType.Quaternion: return "UnityEngine.Quaternion";
                case HYC.Framework.Config.ConfigFieldType.Color: return "UnityEngine.Color";
                case HYC.Framework.Config.ConfigFieldType.Color32: return "UnityEngine.Color32";
                case HYC.Framework.Config.ConfigFieldType.Rect: return "UnityEngine.Rect";
                case HYC.Framework.Config.ConfigFieldType.RectInt: return "UnityEngine.RectInt";
                case HYC.Framework.Config.ConfigFieldType.Bounds: return "UnityEngine.Bounds";
                case HYC.Framework.Config.ConfigFieldType.BoundsInt: return "UnityEngine.BoundsInt";
                case HYC.Framework.Config.ConfigFieldType.LayerMask: return "UnityEngine.LayerMask";
                case HYC.Framework.Config.ConfigFieldType.Gradient: return "UnityEngine.Gradient";
                case HYC.Framework.Config.ConfigFieldType.AnimationCurve: return "UnityEngine.AnimationCurve";
                case HYC.Framework.Config.ConfigFieldType.RectOffset: return "UnityEngine.RectOffset";
                default: return "object";
            }
        }

        /// <summary>该类型能否用 <c>const</c> 声明（其余一律 <c>static readonly</c>）。</summary>
        public static bool IsConstType(HYC.Framework.Config.ConfigFieldType type)
        {
            switch (type)
            {
                case HYC.Framework.Config.ConfigFieldType.String:
                case HYC.Framework.Config.ConfigFieldType.Int:
                case HYC.Framework.Config.ConfigFieldType.Long:
                case HYC.Framework.Config.ConfigFieldType.Short:
                case HYC.Framework.Config.ConfigFieldType.Byte:
                case HYC.Framework.Config.ConfigFieldType.UInt:
                case HYC.Framework.Config.ConfigFieldType.Float:
                case HYC.Framework.Config.ConfigFieldType.Double:
                case HYC.Framework.Config.ConfigFieldType.Decimal:
                case HYC.Framework.Config.ConfigFieldType.Bool:
                case HYC.Framework.Config.ConfigFieldType.Char:
                    return true;
                default:
                    return false;
            }
        }

        // ---------------------------------------------------------------- 写盘

        /// <summary>写单个常量类；失败返回 false 并给出中文原因。</summary>
        public static bool WriteClass(HYC.Framework.Constants.ConstantClass cls,
            HYC.Framework.Constants.ConstantCatalog catalog, out string error)
        {
            if (!ValidateClass(cls, catalog, out error))
                return false;

            var target = FilePathFor(cls.className);
            if (!CanWriteGeneratedFile(target, out error))
                return false;

            EnsureFolder(OutputDir);
            var oldName = cls.lastGeneratedClassName;
            HYC.Framework.Editor.GeneratedCodeFile.WriteAndImport(target, GenerateClassCode(cls));
            cls.lastGeneratedClassName = cls.className;

            if (!string.IsNullOrEmpty(oldName)
                && !string.Equals(oldName, cls.className, System.StringComparison.OrdinalIgnoreCase))
            {
                DeleteGeneratedFile(FilePathFor(oldName));
            }
            return true;
        }

        /// <summary>
        /// 生成全部常量类并清理旧文件（只删输出目录里带 <c>&lt;auto-generated&gt;</c> 头、
        /// 且不再属于当前配置的 <c>.cs</c>）。返回写出的类数；校验失败返回 0 且不写任何文件。
        /// </summary>
        public static int WriteAll(HYC.Framework.Constants.ConstantCatalog catalog,
            out System.Collections.Generic.List<string> errors)
        {
            if (!Validate(catalog, out errors))
                return 0;
            if (catalog.classes == null || catalog.classes.Count == 0)
                return 0;

            // 先检查全部目标文件，避免写到一半才发现某个文件名被手写文件占用。
            for (var i = 0; i < catalog.classes.Count; i++)
            {
                var target = FilePathFor(catalog.classes[i].className);
                if (CanWriteGeneratedFile(target, out var conflict))
                {
                    continue;
                }
                errors.Add(conflict);
                return 0;
            }

            EnsureFolder(OutputDir);
            var expected = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var written = 0;
            for (var i = 0; i < catalog.classes.Count; i++)
            {
                var cls = catalog.classes[i];
                HYC.Framework.Editor.GeneratedCodeFile.WriteAndImport(
                    FilePathFor(cls.className), GenerateClassCode(cls));
                cls.lastGeneratedClassName = cls.className;
                expected.Add(cls.className + ".cs");
                written++;
            }

            DeleteStale(expected);
            UnityEditor.AssetDatabase.Refresh();
            return written;
        }

        // ---------------------------------------------------------------- 配置默认值集成

        /// <summary>解析出的常量引用（catalog + 类 + 字段）。</summary>
        public struct ConstantRef
        {
            public HYC.Framework.Constants.ConstantCatalog catalog;
            public HYC.Framework.Constants.ConstantClass cls;
            public HYC.Framework.Constants.ConstantField field;
        }

        /// <summary>工程内全部常量配置资产（按资产名排序）。配置模板的常量选择器与校验用。</summary>
        public static System.Collections.Generic.List<HYC.Framework.Constants.ConstantCatalog> LoadAllCatalogs()
        {
            var result = new System.Collections.Generic.List<HYC.Framework.Constants.ConstantCatalog>();
            var guids = UnityEditor.AssetDatabase.FindAssets("t:ConstantCatalog");
            for (var i = 0; i < guids.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<HYC.Framework.Constants.ConstantCatalog>(path);
                if (catalog != null)
                    result.Add(catalog);
            }
            result.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));
            return result;
        }

        /// <summary>
        /// 按「catalog + 类名 + 字段名」解析常量。catalog 为空时扫描全部 catalog；
        /// 多个 catalog 含同名类/字段时明确报歧义，要求重新选择以保存 catalog 引用。
        /// </summary>
        public static bool TryResolveConstant(HYC.Framework.Constants.ConstantCatalog catalog,
            string className, string fieldName, out ConstantRef resolved, out string error)
        {
            resolved = default;
            error = null;
            if (string.IsNullOrWhiteSpace(className) || string.IsNullOrWhiteSpace(fieldName))
            {
                error = "未选择常量（类名 / 字段名为空）";
                return false;
            }

            if (catalog != null)
            {
                var cls = FindClass(catalog, className);
                if (cls == null)
                {
                    error = $"常量类 {className} 不存在（catalog：{catalog.name}）";
                    return false;
                }
                var field = FindField(cls, fieldName);
                if (field == null)
                {
                    error = $"常量 {className}.{fieldName} 不存在";
                    return false;
                }
                resolved = new ConstantRef { catalog = catalog, cls = cls, field = field };
                return true;
            }

            var matches = new System.Collections.Generic.List<ConstantRef>();
            var catalogs = LoadAllCatalogs();
            for (var i = 0; i < catalogs.Count; i++)
            {
                var cat = catalogs[i];
                var cls = FindClass(cat, className);
                if (cls == null)
                    continue;
                var field = FindField(cls, fieldName);
                if (field == null)
                    continue;
                matches.Add(new ConstantRef { catalog = cat, cls = cls, field = field });
            }

            if (matches.Count == 0)
            {
                error = $"未找到常量 {className}.{fieldName}（可能已改名/删除）";
                return false;
            }
            if (matches.Count > 1)
            {
                error = $"多个常量配置都含 {className}.{fieldName}；请重新选择以保存 catalog 引用";
                return false;
            }
            resolved = matches[0];
            return true;
        }

        /// <summary>配置字段类型是否允许用常量作为默认值（精确类型匹配；Char / Decimal 暂不收）。</summary>
        public static bool CanUseConstant(HYC.Framework.Config.ConfigFieldType fieldType)
        {
            switch (fieldType)
            {
                case HYC.Framework.Config.ConfigFieldType.String:
                case HYC.Framework.Config.ConfigFieldType.Int:
                case HYC.Framework.Config.ConfigFieldType.Long:
                case HYC.Framework.Config.ConfigFieldType.Short:
                case HYC.Framework.Config.ConfigFieldType.Byte:
                case HYC.Framework.Config.ConfigFieldType.UInt:
                case HYC.Framework.Config.ConfigFieldType.Float:
                case HYC.Framework.Config.ConfigFieldType.Double:
                case HYC.Framework.Config.ConfigFieldType.Bool:
                case HYC.Framework.Config.ConfigFieldType.Vector2:
                case HYC.Framework.Config.ConfigFieldType.Vector3:
                case HYC.Framework.Config.ConfigFieldType.Vector4:
                case HYC.Framework.Config.ConfigFieldType.Vector2Int:
                case HYC.Framework.Config.ConfigFieldType.Vector3Int:
                case HYC.Framework.Config.ConfigFieldType.Quaternion:
                case HYC.Framework.Config.ConfigFieldType.Color:
                case HYC.Framework.Config.ConfigFieldType.Color32:
                case HYC.Framework.Config.ConfigFieldType.Rect:
                case HYC.Framework.Config.ConfigFieldType.RectInt:
                case HYC.Framework.Config.ConfigFieldType.Bounds:
                case HYC.Framework.Config.ConfigFieldType.BoundsInt:
                case HYC.Framework.Config.ConfigFieldType.LayerMask:
                case HYC.Framework.Config.ConfigFieldType.Gradient:
                case HYC.Framework.Config.ConfigFieldType.AnimationCurve:
                case HYC.Framework.Config.ConfigFieldType.RectOffset:
                case HYC.Framework.Config.ConfigFieldType.LocalizedKey:
                case HYC.Framework.Config.ConfigFieldType.Addressable:
                case HYC.Framework.Config.ConfigFieldType.AudioEvent:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>配置字段类型与常量类型是否兼容。字符串族（LocKey / Addressable / AudioEvent）按 string 兼容。</summary>
        public static bool IsTypeCompatible(HYC.Framework.Config.ConfigFieldType fieldType,
            HYC.Framework.Config.ConfigFieldType constantType)
        {
            switch (fieldType)
            {
                case HYC.Framework.Config.ConfigFieldType.LocalizedKey:
                case HYC.Framework.Config.ConfigFieldType.Addressable:
                case HYC.Framework.Config.ConfigFieldType.AudioEvent:
                    return constantType == HYC.Framework.Config.ConfigFieldType.String;
                default:
                    return fieldType == constantType;
            }
        }

        /// <summary>生成配置类字段初始化器里的常量表达式（全限定名，不依赖 using）。</summary>
        public static string ConstantExpression(HYC.Framework.Constants.ConstantClass cls,
            HYC.Framework.Constants.ConstantField field, string constantsNamespace)
        {
            if (cls == null || field == null)
                return "default";
            var ns = string.IsNullOrWhiteSpace(constantsNamespace) ? CodeNamespace : constantsNamespace.Trim();
            return ns + "." + cls.className + "." + field.name;
        }

        /// <summary>常量类是否已生成 C# 代码（配置默认值引用它之前必须已生成，否则配置生成物编译不过）。</summary>
        public static bool IsGenerated(HYC.Framework.Constants.ConstantClass cls)
        {
            if (cls == null || string.IsNullOrEmpty(cls.className))
                return false;
            var relative = FilePathFor(cls.className);
            var absolute = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(),
                relative.Replace('/', System.IO.Path.DirectorySeparatorChar));
            return System.IO.File.Exists(absolute);
        }

        /// <summary>
        /// 常量类文件存在，且确实包含该字段的声明（防止「类生成过，但新字段还没重新生成」导致配置生成物引用缺失字段）。
        /// </summary>
        public static bool IsGenerated(HYC.Framework.Constants.ConstantClass cls,
            HYC.Framework.Constants.ConstantField field)
        {
            if (!IsGenerated(cls) || field == null || string.IsNullOrEmpty(field.name))
                return false;
            var relative = FilePathFor(cls.className);
            var absolute = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(),
                relative.Replace('/', System.IO.Path.DirectorySeparatorChar));
            try
            {
                var text = System.IO.File.ReadAllText(absolute);
                var ns = CodeNamespace;
                if (!string.IsNullOrEmpty(ns)
                    && text.IndexOf("namespace " + ns, System.StringComparison.Ordinal) < 0)
                    return false; // 生成 root 改过但常量没重新生成
                return text.IndexOf(" " + field.name + " = ", System.StringComparison.Ordinal) >= 0;
            }
            catch (System.IO.IOException)
            {
                return false;
            }
        }

        private static HYC.Framework.Constants.ConstantClass FindClass(
            HYC.Framework.Constants.ConstantCatalog catalog, string className)
        {
            if (catalog == null || catalog.classes == null)
                return null;
            for (var i = 0; i < catalog.classes.Count; i++)
            {
                var cls = catalog.classes[i];
                if (cls != null && string.Equals(cls.className, className, System.StringComparison.Ordinal))
                    return cls;
            }
            return null;
        }

        private static HYC.Framework.Constants.ConstantField FindField(
            HYC.Framework.Constants.ConstantClass cls, string fieldName)
        {
            if (cls == null || cls.fields == null)
                return null;
            for (var i = 0; i < cls.fields.Count; i++)
            {
                var field = cls.fields[i];
                if (field != null && string.Equals(field.name, fieldName, System.StringComparison.Ordinal))
                    return field;
            }
            return null;
        }

        // ---------------------------------------------------------------- 字面量

        private static string FloatLiteral(float value)
        {
            if (float.IsNaN(value)) return "float.NaN";
            if (float.IsPositiveInfinity(value)) return "float.PositiveInfinity";
            if (float.IsNegativeInfinity(value)) return "float.NegativeInfinity";
            var text = value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            if (text.IndexOf('.') < 0 && text.IndexOf('E') < 0 && text.IndexOf('e') < 0)
                text += ".0";
            return text + "f";
        }

        private static string DoubleLiteral(double value)
        {
            if (double.IsNaN(value)) return "double.NaN";
            if (double.IsPositiveInfinity(value)) return "double.PositiveInfinity";
            if (double.IsNegativeInfinity(value)) return "double.NegativeInfinity";
            var text = value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            if (text.IndexOf('.') < 0 && text.IndexOf('E') < 0 && text.IndexOf('e') < 0)
                text += ".0";
            return text + "d";
        }

        private static string DecimalLiteral(string text)
        {
            if (!TryParseDecimal(text, out var value))
                return "0m";
            if (value == decimal.MinValue)
                return "decimal.MinValue";
            return value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "m";
        }

        private static string CharLiteral(char value)
        {
            switch (value)
            {
                case '\\': return "'\\\\'";
                case '\'': return "'\\''";
                case '\n': return "'\\n'";
                case '\r': return "'\\r'";
                case '\t': return "'\\t'";
                case '\0': return "'\\0'";
                default:
                    if (char.IsControl(value) || value == '\u2028' || value == '\u2029')
                        return "'\\u" + ((int)value).ToString("X4", System.Globalization.CultureInfo.InvariantCulture) + "'";
                    return "'" + value + "'";
            }
        }

        private static string Quote(string value)
        {
            var sb = new System.Text.StringBuilder("\"");
            var text = value ?? "";
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\0': sb.Append("\\0"); break;
                    default:
                        if (char.IsControl(c) || c == '\u2028' || c == '\u2029')
                        {
                            sb.Append("\\u").Append(((int)c).ToString("X4",
                                System.Globalization.CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        private static string GradientLiteral(HYC.Framework.Constants.ConstantField field)
        {
            var gradient = field.gradientValue;
            if (gradient == null || gradient.colorKeys == null || gradient.colorKeys.Length == 0
                || gradient.alphaKeys == null || gradient.alphaKeys.Length == 0)
                return "new UnityEngine.Gradient()";

            var sb = new System.Text.StringBuilder("new UnityEngine.Gradient { colorKeys = new UnityEngine.GradientColorKey[] { ");
            for (var i = 0; i < gradient.colorKeys.Length; i++)
            {
                var key = gradient.colorKeys[i];
                if (i > 0) sb.Append(", ");
                sb.Append("new UnityEngine.GradientColorKey(new UnityEngine.Color(")
                  .Append(FloatLiteral(key.color.r)).Append(", ")
                  .Append(FloatLiteral(key.color.g)).Append(", ")
                  .Append(FloatLiteral(key.color.b)).Append(", ")
                  .Append(FloatLiteral(key.color.a)).Append("), ")
                  .Append(FloatLiteral(key.time)).Append(')');
            }

            sb.Append(" }, alphaKeys = new UnityEngine.GradientAlphaKey[] { ");
            for (var i = 0; i < gradient.alphaKeys.Length; i++)
            {
                var key = gradient.alphaKeys[i];
                if (i > 0) sb.Append(", ");
                sb.Append("new UnityEngine.GradientAlphaKey(")
                  .Append(FloatLiteral(key.alpha)).Append(", ")
                  .Append(FloatLiteral(key.time)).Append(')');
            }

            sb.Append(" }, mode = UnityEngine.GradientMode.")
              .Append(gradient.mode.ToString())
              .Append(" }");
            return sb.ToString();
        }

        private static string CurveLiteral(HYC.Framework.Constants.ConstantField field)
        {
            var curve = field.curveValue;
            if (curve == null || curve.length == 0)
                return "new UnityEngine.AnimationCurve()";

            var keys = curve.keys;
            var sb = new System.Text.StringBuilder("new UnityEngine.AnimationCurve(");
            for (var i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                if (i > 0) sb.Append(", ");
                sb.Append("new UnityEngine.Keyframe(")
                  .Append(FloatLiteral(key.time)).Append(", ")
                  .Append(FloatLiteral(key.value)).Append(", ")
                  .Append(FloatLiteral(key.inTangent)).Append(", ")
                  .Append(FloatLiteral(key.outTangent)).Append(')');
            }
            sb.Append(')');
            return sb.ToString();
        }

        private static bool TryParseDecimal(string text, out decimal value)
        {
            return decimal.TryParse(text ?? "",
                System.Globalization.NumberStyles.Number | System.Globalization.NumberStyles.AllowExponent,
                System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static string XmlEscape(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            // XML 注释是单行注释：换行必须压成空格，否则下一行会掉出 /// 变成裸代码。
            return text.Replace("\r", " ").Replace("\n", " ")
                .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        // ---------------------------------------------------------------- 目录 / 旧文件

        private static void EnsureFolder(string projectRelativeDir)
        {
            var dir = (projectRelativeDir ?? "").Replace('\\', '/').Trim('/');
            if (dir.Length == 0 || UnityEditor.AssetDatabase.IsValidFolder(dir))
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

        /// <summary>目标路径不存在，或已存在但带自动生成头时才允许写；手写文件一律拒绝覆盖。</summary>
        private static bool CanWriteGeneratedFile(string projectRelativePath, out string error)
        {
            error = null;
            var absolute = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(),
                projectRelativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(absolute) || IsAutoGenerated(absolute))
                return true;
            error = "目标文件已存在且不是自动生成文件，拒绝覆盖：" + projectRelativePath;
            return false;
        }

        private static void DeleteStale(System.Collections.Generic.HashSet<string> expectedFileNames)
        {
            if (!UnityEditor.AssetDatabase.IsValidFolder(OutputDir))
                return;

            var absoluteDir = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(),
                OutputDir.Replace('/', System.IO.Path.DirectorySeparatorChar));
            if (!System.IO.Directory.Exists(absoluteDir))
                return;

            var files = System.IO.Directory.GetFiles(absoluteDir, "*.cs", System.IO.SearchOption.TopDirectoryOnly);
            for (var i = 0; i < files.Length; i++)
            {
                var fileName = System.IO.Path.GetFileName(files[i]);
                if (expectedFileNames.Contains(fileName))
                    continue;
                if (!IsAutoGenerated(files[i]))
                    continue;
                UnityEditor.AssetDatabase.DeleteAsset(OutputDir + "/" + fileName);
            }
        }

        private static void DeleteGeneratedFile(string projectRelativePath)
        {
            if (string.IsNullOrEmpty(projectRelativePath))
                return;
            var absolute = System.IO.Path.Combine(
                System.IO.Directory.GetCurrentDirectory(),
                projectRelativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(absolute) || !IsAutoGenerated(absolute))
                return;
            UnityEditor.AssetDatabase.DeleteAsset(projectRelativePath);
        }

        private static bool IsAutoGenerated(string absolutePath)
        {
            try
            {
                using (var reader = new System.IO.StreamReader(absolutePath, System.Text.Encoding.UTF8, true))
                {
                    var first = reader.ReadLine();
                    return first != null
                           && first.TrimStart('\uFEFF').StartsWith("// <auto-generated>",
                               System.StringComparison.Ordinal);
                }
            }
            catch (System.IO.IOException)
            {
                return false;
            }
        }
    }
}
