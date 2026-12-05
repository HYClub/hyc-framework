namespace HYC.Framework.Constants
{
    /// <summary>
    /// 一条常量定义：生成的 C# 静态字段名、类型与值。
    /// <para>
    /// 值按类型分槽存放（只有 <see cref="type"/> 对应的槽会被读取/生成）。这样做的原因：
    /// ① Unity 序列化对 <c>char</c> / <c>decimal</c> 支持不稳定，统一落 <see cref="numberValue"/> /
    /// <see cref="decimalValue"/> 可避开序列化丢失；② 结构体值的分量（Vector / Rect / Bounds）
    /// 直接存 Unity 原生类型，Inspector 与代码生成都能拿到无损分量。
    /// </para>
    /// </summary>
    [System.Serializable]
    public sealed class ConstantField
    {
        /// <summary>生成的 C# 字段名（必须是合法标识符，类内唯一）。</summary>
        public string name = "NewConstant";

        /// <summary>字段说明，生成成 XML 注释；可为空。</summary>
        public string description = "";

        /// <summary>取值类型。只允许「值类型 + Unity 结构体 + Gradient/AnimationCurve/RectOffset」。</summary>
        public HYC.Framework.Config.ConfigFieldType type = HYC.Framework.Config.ConfigFieldType.Int;

        // ---------------------------------------------------------------- 各类型专用值槽

        /// <summary>String 的值。</summary>
        public string stringValue = "";

        /// <summary>整数族（Int / Long / Short / Byte / UInt / Char / LayerMask）的值；Char 存字符码。</summary>
        public long numberValue;

        /// <summary>Float / Double 的值。</summary>
        public double realValue;

        /// <summary>Bool 的值。</summary>
        public bool boolValue;

        /// <summary>
        /// Decimal 的值（十进制字符串原文）。用字符串而不是 double：double 无法无损表示 decimal，
        /// 生成时应落成精确的 <c>m</c> 字面量。
        /// </summary>
        public string decimalValue = "0";

        /// <summary>Vector2 / Vector3 / Vector4 的分量（按 x,y,z,w 使用）。</summary>
        public UnityEngine.Vector4 vectorValue;

        /// <summary>Vector2Int 的值。</summary>
        public UnityEngine.Vector2Int vector2IntValue;

        /// <summary>Vector3Int 的值。</summary>
        public UnityEngine.Vector3Int vector3IntValue;

        /// <summary>Quaternion 的值。</summary>
        public UnityEngine.Quaternion quaternionValue = UnityEngine.Quaternion.identity;

        /// <summary>Color 的值。</summary>
        public UnityEngine.Color colorValue = UnityEngine.Color.white;

        /// <summary>Color32 的值。</summary>
        public UnityEngine.Color32 color32Value = new UnityEngine.Color32(255, 255, 255, 255);

        /// <summary>Rect 的值。</summary>
        public UnityEngine.Rect rectValue;

        /// <summary>RectInt 的值。</summary>
        public UnityEngine.RectInt rectIntValue;

        /// <summary>Bounds 的值。</summary>
        public UnityEngine.Bounds boundsValue;

        /// <summary>BoundsInt 的值。</summary>
        public UnityEngine.BoundsInt boundsIntValue;

        /// <summary>Gradient 的值（Unity 原生序列化）。</summary>
        public UnityEngine.Gradient gradientValue = new UnityEngine.Gradient();

        /// <summary>AnimationCurve 的值（Unity 原生序列化）。</summary>
        public UnityEngine.AnimationCurve curveValue = new UnityEngine.AnimationCurve();

        /// <summary>RectOffset 的值（Unity 原生序列化）。</summary>
        public UnityEngine.RectOffset rectOffsetValue = new UnityEngine.RectOffset();
    }

    /// <summary>
    /// 一个常量类：生成一个同名 C# <c>static class</c>，字段逐个落成 <c>const</c> / <c>static readonly</c>。
    /// </summary>
    [System.Serializable]
    public sealed class ConstantClass
    {
        /// <summary>生成的 C# 类名（必须是合法标识符，全 catalog 内不区分大小写唯一）。</summary>
        public string className = "NewConstants";

        /// <summary>类说明，生成成 XML 注释；可为空。</summary>
        public string description = "";

        /// <summary>常量字段列表（顺序即生成顺序）。</summary>
        public System.Collections.Generic.List<ConstantField> fields = new System.Collections.Generic.List<ConstantField>();

        /// <summary>上次成功生成时的类名；用于改名后清理旧生成文件。由生成器维护。</summary>
        [UnityEngine.HideInInspector]
        public string lastGeneratedClassName = "";
    }

    /// <summary>
    /// 常量配置的**唯一资产**（默认 <c>Assets/HYC/Constants/ConstantCatalog.asset</c>）。
    /// <para>
    /// 刻意<b>不标</b> <c>[CfgAsset]</c>：常量不是配置数据——没有 ID/GUID、不进 Blob、不参与配置导出；
    /// 它只是「生成 C# 静态类」的编辑器数据源，随工程进版本控制。
    /// </para>
    /// </summary>
    public sealed class ConstantCatalog : UnityEngine.ScriptableObject
    {
        /// <summary>全部常量类。左侧列表的顺序与这里一致。</summary>
        public System.Collections.Generic.List<ConstantClass> classes = new System.Collections.Generic.List<ConstantClass>();
    }

    /// <summary>
    /// 常量字段类型的**唯一白名单**：编辑器类型下拉的置灰原因与代码生成器的兜底校验共用这一份判断，
    /// 避免「UI 可选、生成期却拦」的错位。
    /// <para>
    /// 收录范围由使用方确认：值类型（含 string）+ Unity 结构体 + Gradient / AnimationCurve / RectOffset；
    /// 引用 / 枚举 / Unity 对象引用 / 框架能力 / 多语言 Key 一律不支持（菜单里保留但置灰）。
    /// </para>
    /// </summary>
    public static class ConstantFieldTypes
    {
        private static readonly System.Collections.Generic.HashSet<HYC.Framework.Config.ConfigFieldType> Supported =
            new System.Collections.Generic.HashSet<HYC.Framework.Config.ConfigFieldType>
            {
                // 值类型（string 虽为引用类型，但可编译期常量，配置模板也归在「值类型/字符串」）
                HYC.Framework.Config.ConfigFieldType.String,
                HYC.Framework.Config.ConfigFieldType.Int,
                HYC.Framework.Config.ConfigFieldType.Long,
                HYC.Framework.Config.ConfigFieldType.Short,
                HYC.Framework.Config.ConfigFieldType.Byte,
                HYC.Framework.Config.ConfigFieldType.UInt,
                HYC.Framework.Config.ConfigFieldType.Float,
                HYC.Framework.Config.ConfigFieldType.Double,
                HYC.Framework.Config.ConfigFieldType.Decimal,
                HYC.Framework.Config.ConfigFieldType.Bool,
                HYC.Framework.Config.ConfigFieldType.Char,
                // Unity 数学 / 结构体
                HYC.Framework.Config.ConfigFieldType.Vector2,
                HYC.Framework.Config.ConfigFieldType.Vector3,
                HYC.Framework.Config.ConfigFieldType.Vector4,
                HYC.Framework.Config.ConfigFieldType.Vector2Int,
                HYC.Framework.Config.ConfigFieldType.Vector3Int,
                HYC.Framework.Config.ConfigFieldType.Quaternion,
                HYC.Framework.Config.ConfigFieldType.Color,
                HYC.Framework.Config.ConfigFieldType.Color32,
                HYC.Framework.Config.ConfigFieldType.Rect,
                HYC.Framework.Config.ConfigFieldType.RectInt,
                HYC.Framework.Config.ConfigFieldType.Bounds,
                HYC.Framework.Config.ConfigFieldType.BoundsInt,
                HYC.Framework.Config.ConfigFieldType.LayerMask,
                // 曲线 / 矩形偏移（不是值类型，但可用 static readonly 构造出真正的常量对象）
                HYC.Framework.Config.ConfigFieldType.Gradient,
                HYC.Framework.Config.ConfigFieldType.AnimationCurve,
                HYC.Framework.Config.ConfigFieldType.RectOffset,
            };

        /// <summary>该类型是否能作为常量生成。</summary>
        public static bool IsSupported(HYC.Framework.Config.ConfigFieldType type)
            => Supported.Contains(type);

        /// <summary>
        /// <c>null</c> = 可用；非 <c>null</c> = 类型下拉里置灰时追加到标签末尾的原因。
        /// 与编辑器侧 <c>ConfigFieldTypeMenu</c> 的约定一致。
        /// </summary>
        public static string UnsupportedReason(HYC.Framework.Config.ConfigFieldType type)
        {
            if (Supported.Contains(type))
                return null;

            switch (type)
            {
                case HYC.Framework.Config.ConfigFieldType.Reference:
                case HYC.Framework.Config.ConfigFieldType.Enum:
                    return "（常量不支持引用 / 枚举）";
                case HYC.Framework.Config.ConfigFieldType.LocalizedKey:
                    return "（常量不支持多语言 Key）";
                case HYC.Framework.Config.ConfigFieldType.BehaviourTree:
                case HYC.Framework.Config.ConfigFieldType.DialogueTree:
                case HYC.Framework.Config.ConfigFieldType.AnimationClip:
                case HYC.Framework.Config.ConfigFieldType.AnimatorController:
                case HYC.Framework.Config.ConfigFieldType.Addressable:
                case HYC.Framework.Config.ConfigFieldType.AudioEvent:
                    return "（常量不支持框架引用）";
                case HYC.Framework.Config.ConfigFieldType.Sprite:
                case HYC.Framework.Config.ConfigFieldType.Texture2D:
                case HYC.Framework.Config.ConfigFieldType.GameObject:
                case HYC.Framework.Config.ConfigFieldType.AudioClip:
                case HYC.Framework.Config.ConfigFieldType.Material:
                case HYC.Framework.Config.ConfigFieldType.Mesh:
                case HYC.Framework.Config.ConfigFieldType.PhysicMaterial:
                case HYC.Framework.Config.ConfigFieldType.Font:
                case HYC.Framework.Config.ConfigFieldType.Shader:
                case HYC.Framework.Config.ConfigFieldType.TextAsset:
                case HYC.Framework.Config.ConfigFieldType.Object:
                    return "（常量不支持资源引用；请用配置 / Addressables）";
                default:
                    return "（常量不支持该类型）";
            }
        }
    }
}
