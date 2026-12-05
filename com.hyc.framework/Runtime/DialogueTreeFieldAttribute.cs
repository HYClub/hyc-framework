// ============================================================
// HYC Framework - 对话/交互树字段特性
// 文件: Runtime/DialogueTreeFieldAttribute.cs
// 说明: 标记 long 字段为对话树引用（存 DialogueTreeAsset.dialogueId）。
//       生成配置类时由 ConfigFieldType.DialogueTree 自动附加；
//       数据编辑器识别此特性并绘制“对话树选择下拉”。
// ============================================================

namespace HYC.Framework.Config
{
    /// <summary>标记 long 字段为对话/交互树引用。数据编辑器识别并绘制对话树选择器。</summary>
    [System.AttributeUsage(System.AttributeTargets.Field)]
    public sealed class DialogueTreeFieldAttribute : UnityEngine.PropertyAttribute
    {
    }
}
