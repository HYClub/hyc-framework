// =============================================================================
//  HYCSimple · Examples · SceneContent 标记组件（手写版）
//
//  为什么不用「生成器产出的标记组件」：
//    生成器（SceneContentTypeCodeGen）是**编辑器程序集**产物，且建类型/加字段只有窗口 GUI 一条路
//    （源码里没有 AddField 之类的公开 API）。为了让例子「导入即跑、不依赖先点过窗口」，
//    这里手写一个等价的标记组件：实现 `ISceneContentMarker` + `ISceneContentMarkerPayload` 两个
//    公开运行时接口，导出器照样认（它只扫 `ISceneContentMarker`）。
//
//  真实项目里请走生成器（画布/字段/类型 id 都有校验与代码同步），手写只适合这种自包含样例。
// =============================================================================

namespace HYC.Simple.Examples.SceneContent
{
    /// <summary>示例关卡内容物：一个「宝箱」标记（类型 id 固定 2001）。</summary>
    public sealed class HySceneChestMarker : UnityEngine.MonoBehaviour,
        HYC.Framework.SceneContent.ISceneContentMarker,
        HYC.Framework.SceneContent.ISceneContentMarkerPayload
    {
        /// <summary>类型 id（真实项目由生成器按类名 FNV-1a 算出并写成 const）。</summary>
        public const int TypeId = 2001;

        public string label = "宝箱";
        public int price = 100;
        public string lootKey = "loot/common";

        public int ContentTypeId => TypeId;

        /// <summary>payload 是 UTF8 JSON；导出器会把它塞进 Blob，运行期由 spawner 收到字节。</summary>
        public string ToPayloadJson(UnityEngine.GameObject levelRoot,
            HYC.Framework.SceneContent.SceneContentSide side)
        {
            var p = transform.localPosition;
            var path = BuildPath(levelRoot);
            // 手搓 JSON：字段少、避免依赖序列化器的多态行为（真实项目用生成器产出的实现即可）。
            return "{"
                + "\"label\":\"" + Escape(label) + "\","
                + "\"price\":" + price + ","
                + "\"lootKey\":\"" + Escape(lootKey) + "\","
                + "\"localPos\":[" + p.x.ToString("0.###") + "," + p.y.ToString("0.###") + "," + p.z.ToString("0.###") + "],"
                + "\"path\":\"" + Escape(path) + "\""
                + "}";
        }

        private string BuildPath(UnityEngine.GameObject levelRoot)
        {
            if (levelRoot == null) return name;
            var sb = new System.Text.StringBuilder(name);
            var t = transform.parent;
            while (t != null && t.gameObject != levelRoot)
            {
                sb.Insert(0, t.name + "/");
                t = t.parent;
            }
            return sb.ToString();
        }

        private static string Escape(string s)
            => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
