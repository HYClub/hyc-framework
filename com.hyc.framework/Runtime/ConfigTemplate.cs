using System;
using System.Collections.Generic;
using UnityEngine;

namespace HYC.Framework.Config
{
    /// <summary>Field primitive/reference kinds supported by config templates.</summary>
    public enum ConfigFieldType
    {
        String,
        Int,
        Long,
        Float,
        Double,
        Bool,
        Short,
        Byte,
        UInt,
        Char,
        Decimal,
        Sprite,
        Texture2D,
        GameObject,
        AudioClip,
        Material,
        Mesh,
        PhysicMaterial,
        Font,
        Shader,
        TextAsset,
        Object,
        Vector2,
        Vector3,
        Vector4,
        Vector2Int,
        Vector3Int,
        Quaternion,
        Color,
        Color32,
        Rect,
        RectInt,
        RectOffset,
        Bounds,
        BoundsInt,
        Gradient,
        AnimationCurve,
        LayerMask,
        /// <summary>枚举类型（引用 <see cref="ConfigEnumDefinition"/>，见 <see cref="ConfigTemplateField.EnumRefClassName"/>）。</summary>
        Enum,
        /// <summary>多语言 key（需要 loc 包；生成 string + [LocKey]，见 <see cref="LocKeyAttribute"/>）。</summary>
        LocalizedKey,
        /// <summary>Asset reference to another <c>[CfgAsset]</c> type (see <see cref="ConfigTemplateField.RefTypeFullName"/>).</summary>
        Reference,
        /// <summary>行为树引用（存 BTTreeAsset.TreeId，long）。运行时经 BTManager 加载执行。</summary>
        BehaviourTree,
        /// <summary>动画片段（拖 .anim 文件, 生成 AnimationClip 字段）。</summary>
        AnimationClip,
        /// <summary>动画控制器（拖 .controller 文件, 生成 AnimatorController 字段）。</summary>
        AnimatorController,
        /// <summary>Addressable 资源地址（拖资源自动填地址, 生成 string 字段, 运行时按地址加载）。</summary>
        Addressable,
        /// <summary>
        /// 框架音频引用（生成 string 字段 + [AudioField]，见 <see cref="Audio.AudioFieldAttribute"/>）。
        /// 存带前缀的字符串：<c>clip:&lt;Addressables地址&gt;</c> 走框架默认后端，
        /// <c>wwise:&lt;事件名&gt;</c> 走 Wwise。前缀决定路由，切后端不改配置表。
        /// </summary>
        AudioEvent,
        /// <summary>
        /// 对话/交互树引用（生成 long 字段 + [DialogueTreeField]；存
        /// <see cref="Dialogue.DialogueTreeAsset.dialogueId"/>，运行时经 DialogueManager 启动）。
        /// <para>必须追加在枚举末尾：该枚举按 int 序列化，插到中间会改变既有序号、破坏已有模板。</para>
        /// </summary>
        DialogueTree,
    }

    /// <summary>
    /// 导出目标：客户端 / 服务器 / 两者。现供<b>枚举定义</b>（<see cref="ConfigEnumDefinition.exportTarget"/>）使用；
    /// 配置模板字段不再用它判定进哪一侧，改由该侧 <see cref="ConfigFieldExportSetting.mode"/> 是否
    /// 为 <see cref="ConfigFieldExportMode.None"/> 决定（单一真源）。
    /// </summary>
    public enum ConfigExportTarget
    {
        Client,
        Server,
        Both,
    }

    /// <summary>检查规则级别：None = 该规则不启用。</summary>
    public enum ConfigCheckLevel
    {
        None,
        Info,
        Warning,
        Error,
    }

    /// <summary>
    /// 字段"导出设置"：决定导出的客户端/服务端数据里，这个字段取哪个值、用什么类型表示。
    /// 编辑器里存原值，导出时按此设置投影。<see cref="ConfigFieldExportMode.None"/> 表示该侧不导出此字段。
    /// </summary>
    public enum ConfigFieldExportMode
    {
        /// <summary>直接导出（保持现有行为，按字段自身类型/对象原样导出）。</summary>
        Direct,
        /// <summary>转字符串（数值/布尔/枚举/结构用 ToString，导出 string）。</summary>
        ToString,
        /// <summary>字符串字段在 Blob 里用 BlobString（变长，BlobBuilder 分配）。</summary>
        BlobString,
        /// <summary>字符串字段在 Blob 里用 FixedString（定长内联，见 <see cref="ConfigFieldExportSetting.fixedStringSize"/>）。</summary>
        FixedString,
        /// <summary>配置引用字段导出其某个标量成员（如 ID/GUID，见 <see cref="ConfigFieldExportSetting.memberName"/>）。</summary>
        Member,
        /// <summary>资源/对象字段导出资源名字（导出 string）。</summary>
        AssetName,
        /// <summary>资源/对象字段导出项目内资源路径（Assets/...，导出 string，需在导出时解析）。</summary>
        AssetPath,
        /// <summary>资源/对象字段导出 Addressable 地址（导出 string，需在导出时解析）。</summary>
        AssetAddressable,
        /// <summary>不导出（该侧产物里不包含此字段）。落在枚举末尾，不改动既有序号，避免破坏已序列化设置。</summary>
        None,
    }

    /// <summary>FixedString 定长容量档位（映射 Unity.Collections.FixedString{size}Bytes）。</summary>
    public enum ConfigFixedStringSize
    {
        Size32 = 32,
        Size64 = 64,
        Size128 = 128,
        Size512 = 512,
        Size4096 = 4096,
    }

    /// <summary>一个字段在一侧的"导出设置"。</summary>
    [Serializable]
    public class ConfigFieldExportSetting
    {
        /// <summary>导出方式。</summary>
        public ConfigFieldExportMode mode = ConfigFieldExportMode.Direct;

        /// <summary><see cref="ConfigFieldExportMode.Member"/> 时引用的成员名（如 ID/GUID/…）。</summary>
        public string memberName = "";

        /// <summary><see cref="ConfigFieldExportMode.FixedString"/> 时选用的容量。</summary>
        public ConfigFixedStringSize fixedStringSize = ConfigFixedStringSize.Size128;

        public bool IsDirect => mode == ConfigFieldExportMode.Direct;
        public bool IsStringValue => mode == ConfigFieldExportMode.BlobString
                                     || mode == ConfigFieldExportMode.FixedString;
    }

    /// <summary>
    /// 字段可见性条件（模板字段「关联参数」）：本字段仅当 <see cref="targetField"/> 指向的
    /// 字段满足条件时，才在数据编辑器的配置面板上显示。
    /// <para>
    /// 多条条件之间为 AND（全部满足才显示）；目标字段缺失 / 类型不符时<b>视为满足</b>
    /// （保持显示，模板编辑器给警告）——配置面板不能因为目标字段被改名/删除就把字段吞掉。
    /// 仅影响数据编辑器面板展示，不影响反射赋值与导出。
    /// </para>
    /// </summary>
    [Serializable]
    public class ConfigVisibilityCondition
    {
        /// <summary>目标字段名（本模板或继承链上的一个 bool/enum 标量字段）。</summary>
        public string targetField = "";

        /// <summary>目标字段为 bool 时要求的值（勾选 = 要求 true）。</summary>
        public bool boolValue = true;

        /// <summary>目标字段为 enum 时允许的值名列表（命中任一即满足；空列表 = 不满足）。</summary>
        public List<string> enumValues = new List<string>();

        /// <summary>目标字段为 bool 时求值。</summary>
        public bool MatchesBool(bool actual) => actual == boolValue;

        /// <summary>目标字段为 enum 时求值（当前值名命中 <see cref="enumValues"/> 任一即满足）。</summary>
        public bool MatchesEnum(string actualValueName)
        {
            if (enumValues == null || enumValues.Count == 0)
                return false;
            for (var i = 0; i < enumValues.Count; i++)
            {
                if (string.Equals(enumValues[i], actualValueName, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }

    /// <summary>A single field definition inside a <see cref="ConfigTemplate"/>.</summary>
    [Serializable]
    public class ConfigTemplateField
    {
        public string name = "newField";
        public string description = "";
        public ConfigFieldType type = ConfigFieldType.String;
        public bool isList;
        /// <summary>Assembly-qualified name of the referenced config type when <see cref="type"/> is <see cref="ConfigFieldType.Reference"/>.</summary>
        public string refTypeFullName = "";
        /// <summary>引用的枚举类名（<see cref="ConfigEnumDefinition.className"/>），当 <see cref="type"/> 为 <see cref="ConfigFieldType.Enum"/> 时使用。</summary>
        public string enumRefClassName = "";

        /// <summary>
        /// 数据编辑器中该字段只读（生成代码打 [ReadOnly]，绘制时禁用输入）；
        /// 同时作为派生模板的继承锁：基类字段勾选只读后，派生模板不可覆盖该字段的默认值（生成校验硬报错）。
        /// 不影响反射赋值（如 ID/GUID 自动发号）与导出。
        /// </summary>
        public bool readOnly;

        /// <summary>是否启用数值范围限制。</summary>
        public bool hasRange;
        /// <summary>范围下限（未启用忽略）。</summary>
        public float minValue;
        /// <summary>范围上限（未启用忽略）。</summary>
        public float maxValue;

        /// <summary>检查规则：非空（级别，None=不检查）。</summary>
        public ConfigCheckLevel notEmptyCheck = ConfigCheckLevel.None;
        /// <summary>检查规则：非0（级别，None=不检查）。</summary>
        public ConfigCheckLevel notZeroCheck = ConfigCheckLevel.None;
        /// <summary>检查规则：范围（级别，None=不检查）。</summary>
        public ConfigCheckLevel rangeCheck = ConfigCheckLevel.None;

        /// <summary>客户端导出设置（决定导出的客户端数据里本字段取什么值/什么类型）。</summary>
        public ConfigFieldExportSetting clientExport = new ConfigFieldExportSetting();

        /// <summary>服务端导出设置（决定导出的服务端数据里本字段取什么值/什么类型）。</summary>
        public ConfigFieldExportSetting serverExport = new ConfigFieldExportSetting();

        /// <summary>
        /// 关联参数：条件显示规则（AND）。生成代码时转成字段上的
        /// <see cref="CfgVisibleWhenAttribute"/>，数据编辑器据此按条件绘制/跳过本字段。
        /// 目标字段只能是 bool/enum 标量字段；无效条件在生成时跳过、求值时视为满足。
        /// </summary>
        public List<ConfigVisibilityCondition> visibility = new List<ConfigVisibilityCondition>();

        /// <summary>
        /// 是否为该字段生成默认值初始化器（新建配置资产时生效）。
        /// 只写主类 ScriptableObject 的字段声明：侧类型 / Blob 是 struct，C# 不允许实例字段初始化器。
        /// 支持范围见 <see cref="ConfigFieldTypes.DefaultSlotOf"/>。
        /// </summary>
        public bool useDefault;

        /// <summary>整数族（Int / Long / Short / Byte / UInt）的默认值。</summary>
        public long defaultNumber;
        /// <summary>
        /// 枚举字段的默认值：按 <see cref="ConfigEnumDefinition.ValueOf"/> 的数值存。
        /// 模板是通用数据结构，编译期不认识生成出来的枚举类型，故按值存、生成期反查成员名还原成
        /// <c>{枚举类型}.{成员名}</c>；与导出侧枚举落 int 一致。
        /// </summary>
        public int defaultEnumValue;
        /// <summary>浮点族（Float / Double）的默认值。</summary>
        public double defaultReal;
        /// <summary>Bool 的默认值。</summary>
        public bool defaultFlag;
        /// <summary>字符串族（String / LocalizedKey / Addressable / AudioEvent）的默认值。</summary>
        public string defaultText = "";

        /// <summary>
        /// 默认值来源切换：<c>true</c> = 使用常量系统里的常量（忽略上面的字面量值槽），
        /// <c>false</c> = 使用字面量槽。仅在 <see cref="useDefault"/> 为 true 时生效。
        /// </summary>
        public bool useConstantDefault;

        /// <summary>
        /// 常量所属的 <c>ConstantCatalog</c> 资产。存资产引用而不是只存类名，
        /// 便于多个 catalog 时消歧、资产移动/删除后可校验；生成代码只用类名 + 字段名。
        /// </summary>
        public HYC.Framework.Constants.ConstantCatalog constantCatalog;

        /// <summary>常量类名（<c>ConstantClass.className</c>），与 <see cref="constantCatalog"/> 一起定位常量。</summary>
        public string constantClassName = "";

        /// <summary>常量字段名（<c>ConstantField.name</c>），与 <see cref="constantClassName"/> 一起定位常量。</summary>
        public string constantFieldName = "";
    }

    /// <summary>
    /// Saveable config-type template used by the data editor to generate a new
    /// <c>[CfgAsset]</c> C# class. It is itself a config asset (visible in the
    /// data editor tree) so templates can be reopened and re-generated later.
    /// </summary>
    [CfgAsset("模板/配置模板", 0, Hide = true)]
    public class ConfigTemplate : ScriptableObject
    {
        [Tooltip("显示名，支持 分类/名称，例如 装备/时装")]
        public string displayName = "分类/名称";

        [Tooltip("生成的 C# 类名，例如 FashionConfig")]
        public string className = "NewConfig";

        /// <summary>上次生成代码时的类名。用于检测 className 改名，触发改名处理流程。</summary>
        [HideInInspector]
        public string lastGeneratedClassName = "";

        /// <summary>
        /// 是否由代码生成器产出 C# 代码。默认 true。框架级基类（如 ConfigBase）设为 false：
        /// 其主类随框架预编译（<c>HYC.Framework.Config.ConfigBase</c>），生成器对其不再吐任何代码。
        /// 由模板自身声明，不写死类名。
        /// </summary>
        [HideInInspector]
        public bool generateCode = true;

        [Tooltip("基类模板：生成类将继承基类模板生成的类。基类字段定义只读，但未勾选只读的字段可在派生模板里覆盖默认值")]
        public ConfigTemplate baseTemplate;

        [Tooltip("唯一（Single）：勾选后该类型全工程只能存在一份配置；生成 [CfgAsset(..., unique: true)]，创建器不再提供二次创建")]
        public bool unique;

        [Tooltip("内置图标名（EditorGUIUtility.IconContent），与 iconCustom 二选一")]
        public string iconBuiltInName = "";

        [Tooltip("自定义图标（项目内 Texture2D），优先级高于内置图标")]
        public Texture2D iconCustom;

        public List<ConfigTemplateField> fields = new List<ConfigTemplateField>();

        /// <summary>
        /// 基类字段默认值覆盖（派生模板专用）：按继承链字段名一一对齐的影子条目，编辑器自动同步，用户不可见。
        /// 只使用 <see cref="ConfigTemplateField.useDefault"/>（= 启用覆盖）与六个默认值槽；
        /// type / isList / enumRefClassName 由编辑器按基类字段同步，生成期一律以基类字段为准。
        /// 基类字段 <see cref="ConfigTemplateField.readOnly"/> 为 true 时禁止覆盖（生成校验硬报错）。
        /// </summary>
        public List<ConfigTemplateField> baseDefaultOverrides = new List<ConfigTemplateField>();
    }
}
