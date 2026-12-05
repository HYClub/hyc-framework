using NUnit.Framework;
namespace HYC.Framework.Tests
{
    /// <summary>
    /// 常量系统生成器的契约测试：字面量、类型白名单、校验、静态类骨架。
    /// <para>
    /// 这些用例只走纯函数（不建资产、不写盘），因此不依赖 AssetDatabase 状态；
    /// 写盘 / 清理旧文件的行为由窗口在实际工程里验证。
    /// </para>
    /// </summary>
    public class ConstantCodeGenTests
    {
        private static HYC.Framework.Constants.ConstantField F(string name,
            HYC.Framework.Config.ConfigFieldType type)
        {
            return new HYC.Framework.Constants.ConstantField { name = name, type = type };
        }

        private static HYC.Framework.Constants.ConstantClass C(string className,
            params HYC.Framework.Constants.ConstantField[] fields)
        {
            var cls = new HYC.Framework.Constants.ConstantClass { className = className };
            if (fields != null)
                cls.fields.AddRange(fields);
            return cls;
        }

        private static string Generate(HYC.Framework.Constants.ConstantClass cls)
            => HYC.Framework.Constants.Editor.ConstantCodeGen.GenerateClassCode(cls, "Test.Constants");

        // ---------------------------------------------------------------- 基础字面量

        [NUnit.Framework.Test]
        public void 基础类型_全部生成_const_字段()
        {
            var cls = C("GameConstants",
                F("MaxLevel", HYC.Framework.Config.ConfigFieldType.Int),
                F("Title", HYC.Framework.Config.ConfigFieldType.String),
                F("Ratio", HYC.Framework.Config.ConfigFieldType.Float),
                F("Enabled", HYC.Framework.Config.ConfigFieldType.Bool),
                F("Letter", HYC.Framework.Config.ConfigFieldType.Char),
                F("Money", HYC.Framework.Config.ConfigFieldType.Decimal),
                F("Big", HYC.Framework.Config.ConfigFieldType.Long),
                F("Count", HYC.Framework.Config.ConfigFieldType.UInt),
                F("Tiny", HYC.Framework.Config.ConfigFieldType.Short),
                F("ByteValue", HYC.Framework.Config.ConfigFieldType.Byte));
            cls.fields[0].numberValue = 100;
            cls.fields[1].stringValue = "Hero";
            cls.fields[2].realValue = 1.5d;
            cls.fields[3].boolValue = true;
            cls.fields[4].numberValue = 'A';
            cls.fields[5].decimalValue = "12.50";
            cls.fields[6].numberValue = 9000000000L;
            cls.fields[7].numberValue = 7;
            cls.fields[8].numberValue = -3;
            cls.fields[9].numberValue = 255;

            var code = Generate(cls);

            NUnit.Framework.StringAssert.Contains("namespace Test.Constants", code);
            NUnit.Framework.StringAssert.Contains("public static class GameConstants", code);
            NUnit.Framework.StringAssert.Contains("public const int MaxLevel = 100;", code);
            NUnit.Framework.StringAssert.Contains("public const string Title = \"Hero\";", code);
            NUnit.Framework.StringAssert.Contains("public const float Ratio = 1.5f;", code);
            NUnit.Framework.StringAssert.Contains("public const bool Enabled = true;", code);
            NUnit.Framework.StringAssert.Contains("public const char Letter = 'A';", code);
            NUnit.Framework.StringAssert.Contains("public const decimal Money = 12.50m;", code);
            NUnit.Framework.StringAssert.Contains("public const long Big = 9000000000L;", code);
            NUnit.Framework.StringAssert.Contains("public const uint Count = 7u;", code);
            NUnit.Framework.StringAssert.Contains("public const short Tiny = -3;", code);
            NUnit.Framework.StringAssert.Contains("public const byte ByteValue = 255;", code);
        }

        [NUnit.Framework.Test]
        public void 结构体与曲线_生成_static_readonly()
        {
            var vector = F("Spawn", HYC.Framework.Config.ConfigFieldType.Vector3);
            vector.vectorValue = new UnityEngine.Vector4(1f, 2f, 3f, 0f);

            var color = F("Tint", HYC.Framework.Config.ConfigFieldType.Color);
            color.colorValue = new UnityEngine.Color(1f, 0f, 0f, 1f);

            var mask = F("Ground", HYC.Framework.Config.ConfigFieldType.LayerMask);
            mask.numberValue = 5;

            var gradient = new UnityEngine.Gradient();
            gradient.SetKeys(
                new[]
                {
                    new UnityEngine.GradientColorKey(UnityEngine.Color.red, 0f),
                    new UnityEngine.GradientColorKey(UnityEngine.Color.blue, 1f),
                },
                new[]
                {
                    new UnityEngine.GradientAlphaKey(1f, 0f),
                    new UnityEngine.GradientAlphaKey(1f, 1f),
                });
            var fade = F("Fade", HYC.Framework.Config.ConfigFieldType.Gradient);
            fade.gradientValue = gradient;

            var curve = new UnityEngine.AnimationCurve(
                new UnityEngine.Keyframe(0f, 0f, 0f, 0f),
                new UnityEngine.Keyframe(1f, 2f, 0f, 0f));
            var speed = F("SpeedCurve", HYC.Framework.Config.ConfigFieldType.AnimationCurve);
            speed.curveValue = curve;

            var offset = F("Padding", HYC.Framework.Config.ConfigFieldType.RectOffset);
            offset.rectOffsetValue = new UnityEngine.RectOffset(1, 2, 3, 4);

            var code = Generate(C("VisualConstants", vector, color, mask, fade, speed, offset));

            NUnit.Framework.StringAssert.Contains(
                "public static readonly UnityEngine.Vector3 Spawn = new UnityEngine.Vector3(1.0f, 2.0f, 3.0f);",
                code);
            NUnit.Framework.StringAssert.Contains(
                "public static readonly UnityEngine.Color Tint = new UnityEngine.Color(1.0f, 0.0f, 0.0f, 1.0f);",
                code);
            NUnit.Framework.StringAssert.Contains(
                "public static readonly UnityEngine.LayerMask Ground = (UnityEngine.LayerMask)5;",
                code);
            NUnit.Framework.StringAssert.Contains(
                "public static readonly UnityEngine.Gradient Fade = new UnityEngine.Gradient {", code);
            NUnit.Framework.StringAssert.Contains(
                "colorKeys = new UnityEngine.GradientColorKey[]", code);
            NUnit.Framework.StringAssert.Contains(
                "mode = UnityEngine.GradientMode.Blend", code);
            NUnit.Framework.StringAssert.Contains(
                "public static readonly UnityEngine.AnimationCurve SpeedCurve = new UnityEngine.AnimationCurve(",
                code);
            NUnit.Framework.StringAssert.Contains(
                "new UnityEngine.Keyframe(1.0f, 2.0f, 0.0f, 0.0f)", code);
            NUnit.Framework.StringAssert.Contains(
                "public static readonly UnityEngine.RectOffset Padding = new UnityEngine.RectOffset(1, 2, 3, 4);",
                code);
        }

        [NUnit.Framework.Test]
        public void 字符串与说明_正确转义()
        {
            var field = F("Path", HYC.Framework.Config.ConfigFieldType.String);
            field.stringValue = "a\\b\n";
            field.description = "A & B < C";

            var code = Generate(C("EscapeConstants", field));

            NUnit.Framework.StringAssert.Contains("/// <summary>A &amp; B &lt; C</summary>", code);
            NUnit.Framework.StringAssert.Contains("public const string Path = \"a\\\\b\\n\";", code);
        }

        [NUnit.Framework.Test]
        public void 浮点特殊值_生成具名常量()
        {
            var nan = F("NotANumber", HYC.Framework.Config.ConfigFieldType.Float);
            nan.realValue = float.NaN;
            var inf = F("PositiveInfinity", HYC.Framework.Config.ConfigFieldType.Double);
            inf.realValue = double.PositiveInfinity;

            var code = Generate(C("SpecialConstants", nan, inf));

            NUnit.Framework.StringAssert.Contains("public const float NotANumber = float.NaN;", code);
            NUnit.Framework.StringAssert.Contains("public const double PositiveInfinity = double.PositiveInfinity;", code);
        }

        [NUnit.Framework.Test]
        public void Long与Decimal最小值_使用具名常量()
        {
            var longField = F("MinLong", HYC.Framework.Config.ConfigFieldType.Long);
            longField.numberValue = long.MinValue;
            var decimalField = F("MinDecimal", HYC.Framework.Config.ConfigFieldType.Decimal);
            decimalField.decimalValue = decimal.MinValue.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var code = Generate(C("MinConstants", longField, decimalField));

            NUnit.Framework.StringAssert.Contains("public const long MinLong = long.MinValue;", code);
            NUnit.Framework.StringAssert.Contains("public const decimal MinDecimal = decimal.MinValue;", code);
        }

        [NUnit.Framework.Test]
        public void 空类_生成空静态类()
        {
            var code = Generate(C("EmptyConstants"));

            NUnit.Framework.StringAssert.Contains("public static class EmptyConstants", code);
            NUnit.Framework.StringAssert.Contains("    {", code);
            NUnit.Framework.StringAssert.Contains("    }", code);
        }

        [NUnit.Framework.Test]
        public void 类型白名单_允许值与曲线_拒绝引用与资源()
        {
            NUnit.Framework.Assert.IsTrue(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.String));
            NUnit.Framework.Assert.IsTrue(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.Gradient));
            NUnit.Framework.Assert.IsTrue(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.AnimationCurve));
            NUnit.Framework.Assert.IsTrue(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.RectOffset));

            NUnit.Framework.Assert.IsFalse(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.Reference));
            NUnit.Framework.Assert.IsFalse(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.Enum));
            NUnit.Framework.Assert.IsFalse(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.Texture2D));
            NUnit.Framework.Assert.IsFalse(HYC.Framework.Constants.ConstantFieldTypes.IsSupported(
                HYC.Framework.Config.ConfigFieldType.LocalizedKey));

            NUnit.Framework.Assert.IsNotNull(HYC.Framework.Constants.ConstantFieldTypes.UnsupportedReason(
                HYC.Framework.Config.ConfigFieldType.Reference));
            NUnit.Framework.Assert.IsNull(HYC.Framework.Constants.ConstantFieldTypes.UnsupportedReason(
                HYC.Framework.Config.ConfigFieldType.Int));
        }

        // ---------------------------------------------------------------- 校验

        [NUnit.Framework.Test]
        public void 非法类名_校验失败()
        {
            var ok = HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateClass(
                C("1Bad"), null, out var error);
            NUnit.Framework.Assert.IsFalse(ok);
            NUnit.Framework.Assert.IsNotNull(error);
        }

        [NUnit.Framework.Test]
        public void 重复字段名_校验失败()
        {
            var cls = C("DupConstants",
                F("Value", HYC.Framework.Config.ConfigFieldType.Int),
                F("Value", HYC.Framework.Config.ConfigFieldType.String));
            var ok = HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateClass(cls, null, out var error);
            NUnit.Framework.Assert.IsFalse(ok);
            NUnit.Framework.StringAssert.Contains("重复", error);
        }

        [NUnit.Framework.Test]
        public void 不支持的字段类型_校验失败()
        {
            var ok = HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateField(
                F("Target", HYC.Framework.Config.ConfigFieldType.Reference), out var error);
            NUnit.Framework.Assert.IsFalse(ok);
            NUnit.Framework.Assert.IsNotNull(error);
        }

        [NUnit.Framework.Test]
        public void 数值越界_校验失败()
        {
            var byteField = F("TooBig", HYC.Framework.Config.ConfigFieldType.Byte);
            byteField.numberValue = 300;
            NUnit.Framework.Assert.IsFalse(
                HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateField(byteField, out _));

            var charField = F("BadChar", HYC.Framework.Config.ConfigFieldType.Char);
            charField.numberValue = 70000;
            NUnit.Framework.Assert.IsFalse(
                HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateField(charField, out _));
        }

        [NUnit.Framework.Test]
        public void Decimal无法解析_校验失败()
        {
            var field = F("Money", HYC.Framework.Config.ConfigFieldType.Decimal);
            field.decimalValue = "abc";
            NUnit.Framework.Assert.IsFalse(
                HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateField(field, out var error));
            NUnit.Framework.StringAssert.Contains("Decimal", error);
        }

        [NUnit.Framework.Test]
        public void 类名重复_不区分大小写_校验失败()
        {
            var catalog = UnityEngine.ScriptableObject.CreateInstance<HYC.Framework.Constants.ConstantCatalog>();
            try
            {
                var first = C("GameConstants");
                var second = C("gameconstants");
                catalog.classes.Add(first);
                catalog.classes.Add(second);

                NUnit.Framework.Assert.IsFalse(
                    HYC.Framework.Constants.Editor.ConstantCodeGen.ValidateClass(second, catalog, out var error));
                NUnit.Framework.StringAssert.Contains("重复", error);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [NUnit.Framework.Test]
        public void 空配置_整体校验失败()
        {
            NUnit.Framework.Assert.IsFalse(
                HYC.Framework.Constants.Editor.ConstantCodeGen.Validate(null, out var errors));
            NUnit.Framework.Assert.IsTrue(errors.Count > 0);
        }
    }
}

