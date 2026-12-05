// ============================================================
// HYC Framework - Dialogue 模块(Runtime)
// 文件: Runtime/Dialogue/DialogueText.cs
// 说明: 台词/选项的文本解析。优先本地化 key, 缺失时回退到作者填的 fallbackText。
//
// 为什么保留 fallbackText:
//   · 新对话在文案表补齐之前要能在编辑器/样例里跑通;
//   · 运行期本地化表未导入时, 至少能显示作者写的占位文本, 而不是 "未找到Key"。
//   · 落盘主存储仍是 locKey; fallbackText 是编辑器预览与兜底, 不参与翻译。
// ============================================================

namespace HYC.Framework.Dialogue
{
    public static class DialogueText
    {
        /// <summary>优先当前语言文案；key 缺失/为空时回退 fallback。两者都为空返回空串。</summary>
        public static string Resolve(string locKey, string fallbackText)
        {
            if (!string.IsNullOrEmpty(locKey))
            {
                var ids = HYC.Framework.Loc.LocalizationManager.IDs;
                if (ids != null && ids.Length > 0 && HYC.Framework.Loc.LocalizationManager.HasKey(locKey))
                {
                    var text = HYC.Framework.Loc.LocalizationManager.GetText(locKey);
                    if (!string.IsNullOrEmpty(text)) return text;
                }
            }
            return fallbackText ?? string.Empty;
        }

        /// <summary>说话人显示名：优先 speakerName（作者/配置注入），否则 speakerId。</summary>
        public static string Speaker(string speakerName, string speakerId)
        {
            if (!string.IsNullOrEmpty(speakerName)) return speakerName;
            return speakerId ?? string.Empty;
        }
    }
}
