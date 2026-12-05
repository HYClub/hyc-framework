namespace HYC.Framework.Tests
{
    /// <summary>
    /// 配置模板「默认值 = 常量」的契约测试：解析、类型匹配、表达式、覆盖快照。
    /// 纯内存对象，不建资产、不写盘。
    /// </summary>
    public class ConfigConstantDefaultTests
    {
        private static HYC.Framework.Constants.ConstantField F(string name,
            HYC.Framework.Config.ConfigFieldType type)
        {
            return new HYC.Framework.Constants.ConstantField { name = name, type = type };
        }

        private static HYC.Framework.Constants.ConstantCatalog Catalog(string className,
            params HYC.Framework.Constants.ConstantField[] fields)
        {
            var catalog = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Constants.ConstantCatalog>();
            var cls = new HYC.Framework.Constants.ConstantClass { className = className };
            if (fields != null)
                cls.fields.AddRange(fields);
            catalog.classes.Add(cls);
            return catalog;
        }

        private static HYC.Framework.Config.ConfigTemplateField ConstantDefault(
            HYC.Framework.Config.ConfigFieldType type, HYC.Framework.Constants.ConstantCatalog catalog,
            string className, string fieldName)
        {
            return new HYC.Framework.Config.ConfigTemplateField
            {
                name = "armor",
                type = type,
                useDefault = true,
                useConstantDefault = true,
                constantCatalog = catalog,
                constantClassName = className,
                constantFieldName = fieldName,
            };
        }

        [NUnit.Framework.Test]
        public void 整数常量默认值_生成全限定表达式()
        {
            var heavy = F("Heavy", HYC.Framework.Config.ConfigFieldType.Int);
            heavy.numberValue = 20;
            var catalog = Catalog("MonsterArmor", heavy);
            try
            {
                var field = ConstantDefault(HYC.Framework.Config.ConfigFieldType.Int,
                    catalog, "MonsterArmor", "Heavy");

                NUnit.Framework.Assert.IsTrue(HYC.Framework.Config.Editor.ConfigDefaultValue.TryValidate(field, out var error),
                    error);
                NUnit.Framework.Assert.AreEqual("Test.Constants.MonsterArmor.Heavy",
                    HYC.Framework.Config.Editor.ConfigDefaultValue.FormatLiteral(field, "int", "Test.Constants"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [NUnit.Framework.Test]
        public void 结构体常量默认值_字面量不支持但常量支持()
        {
            var spawn = F("Spawn", HYC.Framework.Config.ConfigFieldType.Vector3);
            spawn.vectorValue = new UnityEngine.Vector4(1f, 2f, 3f, 0f);
            var catalog = Catalog("MonsterArmor", spawn);
            try
            {
                var field = ConstantDefault(HYC.Framework.Config.ConfigFieldType.Vector3,
                    catalog, "MonsterArmor", "Spawn");

                NUnit.Framework.Assert.IsTrue(HYC.Framework.Config.Editor.ConfigDefaultValue.IsSupported(field));
                NUnit.Framework.Assert.IsTrue(HYC.Framework.Config.Editor.ConfigDefaultValue.TryValidate(field, out var error),
                    error);
                NUnit.Framework.Assert.AreEqual("Test.Constants.MonsterArmor.Spawn",
                    HYC.Framework.Config.Editor.ConfigDefaultValue.FormatLiteral(field, "Vector3", "Test.Constants"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [NUnit.Framework.Test]
        public void 类型不匹配_校验失败()
        {
            var name = F("Heavy", HYC.Framework.Config.ConfigFieldType.String);
            name.stringValue = "Heavy";
            var catalog = Catalog("MonsterArmor", name);
            try
            {
                var field = ConstantDefault(HYC.Framework.Config.ConfigFieldType.Int,
                    catalog, "MonsterArmor", "Heavy");

                var ok = HYC.Framework.Config.Editor.ConfigDefaultValue.TryValidate(field, out var error);
                NUnit.Framework.Assert.IsFalse(ok);
                NUnit.Framework.StringAssert.Contains("不匹配", error);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [NUnit.Framework.Test]
        public void 未选择常量_校验失败()
        {
            var heavy = F("Heavy", HYC.Framework.Config.ConfigFieldType.Int);
            var catalog = Catalog("MonsterArmor", heavy);
            try
            {
                var field = ConstantDefault(HYC.Framework.Config.ConfigFieldType.Int,
                    catalog, "", "");

                var ok = HYC.Framework.Config.Editor.ConfigDefaultValue.TryValidate(field, out var error);
                NUnit.Framework.Assert.IsFalse(ok);
                NUnit.Framework.StringAssert.Contains("未选择常量", error);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [NUnit.Framework.Test]
        public void 列表与Char_不支持常量默认值()
        {
            var heavy = F("Heavy", HYC.Framework.Config.ConfigFieldType.Int);
            var catalog = Catalog("MonsterArmor", heavy);
            try
            {
                var list = ConstantDefault(HYC.Framework.Config.ConfigFieldType.Int,
                    catalog, "MonsterArmor", "Heavy");
                list.isList = true;
                NUnit.Framework.Assert.IsFalse(
                    HYC.Framework.Config.Editor.ConfigDefaultValue.TryValidate(list, out _));

                var character = ConstantDefault(HYC.Framework.Config.ConfigFieldType.Char,
                    catalog, "MonsterArmor", "Heavy");
                NUnit.Framework.Assert.IsFalse(
                    HYC.Framework.Config.Editor.ConfigDefaultValue.TryValidate(character, out _));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [NUnit.Framework.Test]
        public void 覆盖快照_复制常量信息()
        {
            var heavy = F("Heavy", HYC.Framework.Config.ConfigFieldType.Int);
            var catalog = Catalog("MonsterArmor", heavy);
            try
            {
                var baseField = new HYC.Framework.Config.ConfigTemplateField
                {
                    name = "armor",
                    type = HYC.Framework.Config.ConfigFieldType.Int,
                    useDefault = true,
                };
                var overrideEntry = new HYC.Framework.Config.ConfigTemplateField
                {
                    name = "armor",
                    useDefault = true,
                    useConstantDefault = true,
                    constantCatalog = catalog,
                    constantClassName = "MonsterArmor",
                    constantFieldName = "Heavy",
                };

                var snapshot = HYC.Framework.Config.Editor.ConfigDefaultValue.MakeOverrideSnapshot(
                    baseField, overrideEntry);
                NUnit.Framework.Assert.IsNotNull(snapshot);
                NUnit.Framework.Assert.IsTrue(snapshot.useConstantDefault);
                NUnit.Framework.Assert.AreEqual(catalog, snapshot.constantCatalog);
                NUnit.Framework.Assert.AreEqual("MonsterArmor", snapshot.constantClassName);
                NUnit.Framework.Assert.AreEqual("Heavy", snapshot.constantFieldName);
                NUnit.Framework.Assert.AreEqual(HYC.Framework.Config.ConfigFieldType.Int, snapshot.type);
                NUnit.Framework.Assert.IsTrue(
                    HYC.Framework.Config.Editor.ConfigDefaultValue.TryValidateOverride(baseField, overrideEntry, out var error),
                    error);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }
    }
}
