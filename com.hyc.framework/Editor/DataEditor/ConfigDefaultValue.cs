namespace HYC.Framework.Config.Editor
{
    /// <summary>
    /// 模板字段「默认值」的唯一真源：按值槽读取 → 校验 → 生成 C# 字段初始化器字面量。
    /// 编辑器（折叠区控件 / 顶部错误汇总）与代码生成器共用，保证 UI 可选性与生成条件一致。
    /// 只落主类 ScriptableObject 的字段声明；侧类型与 Blob 是 struct，不允许实例字段初始化器。
    /// </summary>
    public static class ConfigDefaultValue
    {
        /// <summary>该字段能否设置默认值（列表一律不支持；常量模式按常量类型白名单判断）。</summary>
        public static bool IsSupported(HYC.Framework.Config.ConfigTemplateField f)
            => f != null && !f.isList
               && (f.useConstantDefault
                   ? HYC.Framework.Constants.Editor.ConstantCodeGen.CanUseConstant(f.type)
                   : HYC.Framework.Config.ConfigFieldTypes.SupportsDefaultValue(f.type));

        /// <summary>
        /// 枚举默认值按数值反查成员名（数值由 <see cref="HYC.Framework.Config.ConfigEnumDefinition.ValueOf"/> 分配）。
        /// 定义不存在 / 数值无对应成员（含 Flags 组合值）时返回 null。
        /// </summary>
        public static string EnumMemberName(HYC.Framework.Config.ConfigTemplateField f)
        {
            var def = HYC.Framework.Config.Editor.ConfigEnumCodeGen.FindEnum(f.enumRefClassName);
            if (def == null || def.values == null)
                return null;
            for (var i = 0; i < def.values.Count; i++)
            {
                if (def.values[i] != null
                    && HYC.Framework.Config.ConfigEnumDefinition.ValueOf(def, i) == f.defaultEnumValue)
                    return def.values[i].name;
            }
            return null;
        }

        /// <summary>
        /// 把「基类字段 + 派生模板覆盖条目」合成校验/格式化用的快照：类型恒取自基类字段，值槽取自覆盖条目。
        /// 生成器与编辑器共用，保证覆盖值不会写进错误的槽、枚举成员名按基类枚举定义反查。
        /// </summary>
        public static HYC.Framework.Config.ConfigTemplateField MakeOverrideSnapshot(
            HYC.Framework.Config.ConfigTemplateField baseField,
            HYC.Framework.Config.ConfigTemplateField overrideEntry)
        {
            if (baseField == null || overrideEntry == null)
                return null;
            return new HYC.Framework.Config.ConfigTemplateField
            {
                name = baseField.name,
                type = baseField.type,
                isList = baseField.isList,
                enumRefClassName = baseField.enumRefClassName,
                useDefault = true,
                useConstantDefault = overrideEntry.useConstantDefault,
                constantCatalog = overrideEntry.constantCatalog,
                constantClassName = overrideEntry.constantClassName ?? "",
                constantFieldName = overrideEntry.constantFieldName ?? "",
                defaultNumber = overrideEntry.defaultNumber,
                defaultEnumValue = overrideEntry.defaultEnumValue,
                defaultReal = overrideEntry.defaultReal,
                defaultFlag = overrideEntry.defaultFlag,
                defaultText = overrideEntry.defaultText ?? "",
            };
        }

        /// <summary>
        /// 校验一条派生默认值覆盖：目标基类字段必须存在、未只读、类型支持默认值，且值本身合法。
        /// 未启用覆盖恒通过。基类字段被删/改名/改为只读时生成期硬报错，不静默丢弃。
        /// </summary>
        public static bool TryValidateOverride(
            HYC.Framework.Config.ConfigTemplateField baseField,
            HYC.Framework.Config.ConfigTemplateField overrideEntry,
            out string error)
        {
            error = null;
            if (overrideEntry == null || !overrideEntry.useDefault)
                return true;
            if (baseField == null)
            {
                error = "基类字段不存在（已删除或改名），请取消该覆盖";
                return false;
            }
            if (baseField.readOnly)
            {
                error = "基类字段已勾选只读，不可覆盖默认值，请取消该覆盖";
                return false;
            }

            var snapshot = MakeOverrideSnapshot(baseField, overrideEntry);
            if (!IsSupported(snapshot))
            {
                error = snapshot.isList ? "列表字段不支持默认值覆盖" : $"类型 {snapshot.type} 不支持默认值覆盖";
                return false;
            }
            return TryValidate(snapshot, out error);
        }

        /// <summary>校验默认值能否安全落成字段初始化器；未启用默认值恒通过。</summary>
        public static bool TryValidate(HYC.Framework.Config.ConfigTemplateField f, out string error)
        {
            error = null;
            if (f == null || !f.useDefault)
                return true;

            if (f.useConstantDefault)
                return TryValidateConstant(f, out error);

            if (!IsSupported(f))
            {
                error = f.isList ? "列表字段不支持默认值，请取消勾选"
                    : $"类型 {f.type} 不支持默认值，请取消勾选或改用标量类型";
                return false;
            }

            var slot = HYC.Framework.Config.ConfigFieldTypes.DefaultSlotOf(f.type);
            if (slot == HYC.Framework.Config.ConfigDefaultSlot.Number)
            {
                var n = f.defaultNumber;
                var inRange = true;
                switch (f.type)
                {
                    case HYC.Framework.Config.ConfigFieldType.Int:
                        inRange = n >= System.Int32.MinValue && n <= System.Int32.MaxValue; break;
                    case HYC.Framework.Config.ConfigFieldType.Short:
                        inRange = n >= System.Int16.MinValue && n <= System.Int16.MaxValue; break;
                    case HYC.Framework.Config.ConfigFieldType.Byte:
                        inRange = n >= System.Byte.MinValue && n <= System.Byte.MaxValue; break;
                    case HYC.Framework.Config.ConfigFieldType.UInt:
                        inRange = n >= 0 && n <= System.UInt32.MaxValue; break;
                }
                if (!inRange)
                {
                    error = $"默认值 {n} 超出 {f.type} 的取值范围";
                    return false;
                }
            }
            else if (slot == HYC.Framework.Config.ConfigDefaultSlot.Real)
            {
                var d = f.defaultReal;
                if (System.Double.IsNaN(d) || System.Double.IsInfinity(d)
                    || (f.type == HYC.Framework.Config.ConfigFieldType.Float
                        && (d < -System.Single.MaxValue || d > System.Single.MaxValue)))
                {
                    error = $"默认值 {d} 不是 {f.type} 可表示的有限数值";
                    return false;
                }
            }
            else if (slot == HYC.Framework.Config.ConfigDefaultSlot.Enum)
            {
                var member = EnumMemberName(f);
                if (string.IsNullOrEmpty(member))
                {
                    error = $"枚举 {f.enumRefClassName} 中没有数值为 {f.defaultEnumValue} 的成员（Flags 组合值暂不支持）";
                    return false;
                }
                if (!HYC.Framework.Config.Editor.ConfigTemplateCodeGen.IsValidIdentifier(member))
                {
                    error = $"枚举成员名 “{member}” 不是合法的 C# 标识符";
                    return false;
                }
            }
            return true;
        }

        // ---------------------------------------------------------------- 常量默认值

        /// <summary>
        /// 解析常量默认值：校验常量存在、字段类型匹配、常量自身值合法。
        /// 只做「引用是否有效」，不要求常量类已生成 C#（生成前置检查见 <see cref="ValidateConstantGenerated"/>）。
        /// </summary>
        public static bool TryResolveConstant(HYC.Framework.Config.ConfigTemplateField f,
            out HYC.Framework.Constants.Editor.ConstantCodeGen.ConstantRef resolved, out string error)
        {
            resolved = default;
            error = null;
            if (f == null)
            {
                error = "字段为空";
                return false;
            }

            var className = (f.constantClassName ?? "").Trim();
            var fieldName = (f.constantFieldName ?? "").Trim();
            if (!HYC.Framework.Constants.Editor.ConstantCodeGen.TryResolveConstant(
                    f.constantCatalog, className, fieldName, out resolved, out error))
                return false;

            if (!HYC.Framework.Constants.Editor.ConstantCodeGen.IsTypeCompatible(f.type, resolved.field.type))
            {
                error = $"字段类型 {f.type} 与常量 {className}.{fieldName} 的类型 {resolved.field.type} 不匹配";
                return false;
            }
            if (!HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateField(resolved.field, out var fieldError))
            {
                error = $"常量 {className}.{fieldName} 的值无效：{fieldError}";
                return false;
            }
            return true;
        }

        /// <summary>常量默认值校验（不含「常量类已生成」检查，便于模板先建后生成）。</summary>
        public static bool TryValidateConstant(HYC.Framework.Config.ConfigTemplateField f, out string error)
        {
            error = null;
            if (f == null || !f.useDefault || !f.useConstantDefault)
                return true;
            if (f.isList)
            {
                error = "列表字段不支持常量默认值";
                return false;
            }
            if (!HYC.Framework.Constants.Editor.ConstantCodeGen.CanUseConstant(f.type))
            {
                error = $"类型 {f.type} 不支持常量默认值（Char / Decimal / 引用 / 枚举 / 资源对象等）";
                return false;
            }
            if (string.IsNullOrWhiteSpace(f.constantClassName) || string.IsNullOrWhiteSpace(f.constantFieldName))
            {
                error = "未选择常量";
                return false;
            }
            return TryResolveConstant(f, out _, out error);
        }

        /// <summary>
        /// 生成配置代码前的硬校验：引用的常量类必须已经生成 C# 文件，
        /// 否则配置生成物会引用一个不存在的类型。模板可以先建，生成前必须先到 Constants Editor 生成。
        /// </summary>
        public static bool ValidateConstantGenerated(HYC.Framework.Config.ConfigTemplateField f, out string error)
        {
            error = null;
            if (f == null || !f.useDefault || !f.useConstantDefault)
                return true;
            if (!TryResolveConstant(f, out var resolved, out error))
                return false;
            if (!HYC.Framework.Constants.Editor.ConstantCodeGen.IsGenerated(resolved.cls, resolved.field))
            {
                error = $"常量类 {resolved.cls.className} 的生成文件缺少字段 {resolved.field.name}"
                        + "（或命名空间已变）；请到 HYC Framework/Config/Constants Editor 重新生成常量";
                return false;
            }
            return true;
        }

        /// <summary>UI 展示用：当前常量默认值的短名（未选择/为空时给占位）。</summary>
        public static string ConstantDisplay(HYC.Framework.Config.ConfigTemplateField f)
        {
            if (f == null || !f.useConstantDefault)
                return "";
            var className = (f.constantClassName ?? "").Trim();
            var fieldName = (f.constantFieldName ?? "").Trim();
            if (string.IsNullOrEmpty(className) || string.IsNullOrEmpty(fieldName))
                return "（未选择常量）";
            return className + "." + fieldName;
        }

        /// <summary>
        /// 生成 C# 字面量。前置条件：<see cref="TryValidate"/> 通过。
        /// declaredTypeName 取生成器解析出的字段类型名（枚举为带命名空间的枚举类名）。
        /// </summary>
        public static string FormatLiteral(HYC.Framework.Config.ConfigTemplateField f, string declaredTypeName)
            => FormatLiteral(f, declaredTypeName, null);

        /// <summary>
        /// 生成 C# 字面量；<paramref name="constantsNamespace"/> 供常量默认值使用（null = 取当前生成 root 的 Constants 命名空间）。
        /// </summary>
        public static string FormatLiteral(HYC.Framework.Config.ConfigTemplateField f, string declaredTypeName,
            string constantsNamespace)
        {
            if (f == null || !f.useDefault)
                return "default";

            if (f.useConstantDefault)
            {
                if (!TryResolveConstant(f, out var constant, out _))
                    return "default";
                return HYC.Framework.Constants.Editor.ConstantCodeGen.ConstantExpression(
                    constant.cls, constant.field, constantsNamespace);
            }

            var slot = HYC.Framework.Config.ConfigFieldTypes.DefaultSlotOf(f.type);
            switch (slot)
            {
                case HYC.Framework.Config.ConfigDefaultSlot.Number:
                    return NumberLiteral(f);
                case HYC.Framework.Config.ConfigDefaultSlot.Real:
                    return f.type == HYC.Framework.Config.ConfigFieldType.Float
                        ? ((float)f.defaultReal).ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "f"
                        : f.defaultReal.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "d";
                case HYC.Framework.Config.ConfigDefaultSlot.Flag:
                    return f.defaultFlag ? "true" : "false";
                case HYC.Framework.Config.ConfigDefaultSlot.Text:
                    return Quote(f.defaultText);
                case HYC.Framework.Config.ConfigDefaultSlot.Enum:
                    return declaredTypeName + "." + EnumMemberName(f);
                default:
                    return "default";
            }
        }

        private static string NumberLiteral(HYC.Framework.Config.ConfigTemplateField f)
        {
            var text = f.defaultNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
            switch (f.type)
            {
                case HYC.Framework.Config.ConfigFieldType.Long:
                    return text + "L";
                case HYC.Framework.Config.ConfigFieldType.UInt:
                    return text + "u";
                default:
                    // int / short / byte：整数字面量在目标类型范围内可隐式常量转换
                    return text;
            }
        }

        /// <summary>转成 C# 字符串字面量（含转义）；控制字符用 \uXXXX，避免生成代码里出现裸换行。</summary>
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
                        if (System.Char.IsControl(c))
                            sb.Append("\\u").Append(((int)c).ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            return sb.Append("\"").ToString();
        }
    }
}
