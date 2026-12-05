// =============================================================================
//  HYCSimple · Examples · 存档（系统线）
//
//  演示「类型即键」的存档：
//    SaveManager.Save<T>(data)  → 落盘 <persistentDataPath>/Save/<类型全名>.dat
//    SaveManager.Get<T>() / GetOrCreate<T>() / Has<T>() / Delete<T>()
//
//  ⚠️ 三个事实（别按文档想当然）：
//    1. 没有「传 JSON 字符串」的入口：写就是 `Save<T>(T data)`，payload 由序列化器在信封内生成。
//    2. 没有版本迁移接口：只有 FormatVersion=1；不符 = 按坏档备份后返回 default。
//    3. 文件名键是**类型全名**（Sanitize 后）：改命名空间/类名 = 老档读不到。
// =============================================================================

namespace HYC.Simple.Examples.Save
{
    /// <summary>示例存档数据（类型就是存档键：一个类型一个 .dat）。</summary>
    [System.Serializable]
    public sealed class HySaveDemoData
    {
        public int level;
        public string playerName = "玛拉";
        public System.Collections.Generic.List<int> items = new System.Collections.Generic.List<int>();
    }
}
