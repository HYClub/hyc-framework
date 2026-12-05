using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace HYC.Framework.IO
{
    /// <summary>
    /// 统一 StreamingAssets 读取入口。
    ///
    /// <para><b>设计目标：</b>上层（配置 blob / 本地化 / 音频总览 / 行为树）只调
    /// <see cref="ReadBytes"/> / <see cref="ReadText"/>，<b>不出现任何 #if 平台分支</b>——
    /// 平台差异全部收在本类里，游戏层无需为切平台写不同代码。</para>
    ///
    /// <para><b>为什么需要它：</b>StreamingAssets 并不是在所有平台都能当普通文件夹读：</para>
    /// <list type="bullet">
    ///   <item><description>PC / macOS / Linux / iOS：真实文件夹，<c>File.ReadAllBytes</c> 直接可读。</description></item>
    ///   <item><description>WebGL：浏览器沙箱没有文件系统，<c>System.IO.File</c> 整个被禁，只能当 HTTP 资源用 <c>UnityWebRequest</c> 异步拉取。</description></item>
    ///   <item><description>Android：StreamingAssets 被打进 APK 压缩包（<c>jar:file://…!/assets</c>），<c>File</c> 读不到，同样必须走 <c>UnityWebRequest</c>。</description></item>
    /// </list>
    ///
    /// <para><b>两类"不能直接读文件"的平台（见 <see cref="NeedsPreload"/>）走同一条路：</b>
    /// 构建时生成预取清单 → 启动时 <see cref="PreloadAsync"/> 逐文件 HTTP 进内存缓存 →
    /// 之后 <see cref="ReadBytes"/> 同步读缓存。PC / iOS 上 <see cref="PreloadAsync"/> 是 no-op。</para>
    ///
    /// <para><b>时序约束：</b>读取都发生在 System.OnCreate（建 World 时），所以
    /// <see cref="NeedsPreload"/> 为 true 的平台上，<b>创建游戏世界之前</b>必须先
    /// <c>await StreamingAssets.PreloadAsync()</c> 完成预取。框架的
    /// <c>FrameworkBootstrap.InitializeAsync</c> 已内置这一步，游戏层直接调它即可。</para>
    /// </summary>
    public static class StreamingAssets
    {
        /// <summary>预加载清单文件名，由构建后处理器（仅 WebGL / Android）在打包时生成。</summary>
        public const string ManifestFileName = "hyc_streaming_manifest.txt";

        public static bool IsWebGL => Application.platform == RuntimePlatform.WebGLPlayer;

        public static bool IsAndroid => Application.platform == RuntimePlatform.Android;

        /// <summary>
        /// 该平台是否<b>不能</b>直接用 <c>System.IO.File</c> 读 StreamingAssets，
        /// 必须先 <see cref="PreloadAsync"/> 把数据 HTTP 进内存缓存。
        /// WebGL（浏览器无文件系统）与 Android（文件在 APK 压缩包内）同属此类。
        /// </summary>
        public static bool NeedsPreload => IsWebGL || IsAndroid;

        /// <summary>
        /// <see cref="PreloadAsync"/> 是否已完成。
        /// PC / macOS / Linux / iOS 上恒为 true（无需预取，直接读文件）。
        /// </summary>
        public static bool IsPreloaded => !NeedsPreload || s_Preloaded;

        private static bool s_Preloaded;

        private static readonly Dictionary<string, byte[]> s_Cache = new Dictionary<string, byte[]>();

        /// <summary>
        /// 预取：下载清单 → 逐文件 HTTP 拉取进内存缓存。
        /// <para>仅在 <see cref="NeedsPreload"/> 为 true 的平台（WebGL / Android）有实际动作；
        /// PC / iOS 上是 no-op（缓存始终为空，读取走 File）。</para>
        /// <para>必须在创建世界前 await 完成；框架的 <c>FrameworkBootstrap.InitializeAsync</c> 已内置。</para>
        /// </summary>
        public static async Task PreloadAsync()
        {
            if (!NeedsPreload) return;

            var manifest = await GetTextAsync(ManifestFileName);
            if (string.IsNullOrEmpty(manifest))
            {
                HYC.Framework.Diagnostics.HycDiag.Error(
                    "HYC/IO-003",
                    "预加载清单缺失（" + ManifestFileName + "），StreamingAssets 预取已跳过",
                    "NeedsPreload 平台靠构建期生成的 hyc_streaming_manifest.txt 逐项预取；清单没有，" +
                    "后续所有 ReadBytes/ReadText 都会读空（配置 / 本地化 / 音频 / 地图 / BT 全不可用）。",
                    "确认构建流程调用了 StreamingAssetsManifestBuilder 并把清单写到 StreamingAssets 根目录；" +
                    "不要在构建后手动删改 StreamingAssets。",
                    key: "stream:manifest");
                return;
            }

            var lines = manifest.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in lines)
            {
                var rel = raw.Trim();
                if (rel.Length == 0) continue;
                var bytes = await GetBytesAsync(rel);
                if (bytes != null)
                    s_Cache[Normalize(rel)] = bytes;
            }
            s_Preloaded = true;
        }

        /// <summary>按相对 StreamingAssets 根的路径读取字节；相对路径统一用 '/' 分隔。</summary>
        /// <remarks>
        /// <see cref="NeedsPreload"/> 平台（WebGL / Android）读内存缓存——必须先完成
        /// <see cref="PreloadAsync"/>；其余平台直接 <c>File.ReadAllBytes</c>。
        /// </remarks>
        public static byte[] ReadBytes(string relativePath)
        {
            var key = Normalize(relativePath);
            if (NeedsPreload)
            {
                if (s_Cache.TryGetValue(key, out var b)) return b;
                HYC.Framework.Diagnostics.HycDiag.Error(
                    "HYC/IO-004",
                    "读取 StreamingsAssets 未命中预取缓存：" + key,
                    "NeedsPreload 平台只从内存缓存读；该文件没被构建清单收录，或读取发生在 PreloadAsync 完成之前。",
                    "确认该文件在构建清单里（StreamingAssetsManifestBuilder 递归收录）；" +
                    "读数据必须晚于 PreloadAsync（框架 InitializeAsync 已保证）。",
                    key: "stream:miss:" + key);
                return null;
            }
            var full = Path.Combine(Application.streamingAssetsPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
            // 缺失不是异常：目录/文件不存在时返回 null，由上层按「没有这个产物」降级
            // （音频总览 / 配置 blob / 本地化 / 地图 / BT 的调用方都已按 null 处理）。
            // 此前直接 File.ReadAllBytes 会抛 FileNotFoundException / DirectoryNotFoundException，
            // 让「未导出时只警告」的约定失效，Play 时一片红。
            if (!File.Exists(full))
                return null;
            return File.ReadAllBytes(full);
        }

        /// <summary>等价于 <see cref="ReadBytes"/> + UTF8 解码；空内容返回 null。</summary>
        public static string ReadText(string relativePath)
        {
            var b = ReadBytes(relativePath);
            return b == null ? null : Encoding.UTF8.GetString(b);
        }

        /// <summary>直接读文件的平台走 <c>File.Exists</c>；<see cref="NeedsPreload"/> 平台查缓存。</summary>
        public static bool Exists(string relativePath)
        {
            var key = Normalize(relativePath);
            if (NeedsPreload) return s_Cache.ContainsKey(key);
            return File.Exists(Path.Combine(Application.streamingAssetsPath, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        }

        /// <summary><see cref="NeedsPreload"/> 平台：返回缓存里所有相对路径键；其余平台：空集合。</summary>
        public static IEnumerable<string> GetKeys() => s_Cache.Keys;

        /// <summary><see cref="NeedsPreload"/> 平台：返回缓存中位于 <paramref name="relativeFolder"/> 下的所有键；其余平台：空集合。</summary>
        public static IEnumerable<string> GetKeysUnder(string relativeFolder)
        {
            var prefix = Normalize(relativeFolder).TrimEnd('/') + "/";
            foreach (var k in s_Cache.Keys)
                if (k.StartsWith(prefix)) yield return k;
        }

        // ---- NeedsPreload 平台（WebGL / Android）HTTP 子程序 ----

        private static async Task<byte[]> GetBytesAsync(string relativePath)
        {
            var url = Application.streamingAssetsPath.TrimEnd('/') + "/" + relativePath.Replace('\\', '/');
            using var req = UnityWebRequest.Get(url);
            try
            {
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
            }
            catch (Exception e)
            {
                HYC.Framework.Diagnostics.HycDiag.Error(
                    "HYC/IO-001",
                    "下载 StreamingAssets 失败（异常）：" + url,
                    "NeedsPreload 平台（WebGL / Android）通过 UnityWebRequest 读取 StreamingAssets；" +
                    "异常通常来自 URL 不可达、包体缺文件或网络中断。",
                    "确认文件确实打进包体（Build 后检查 StreamingAssets 目录）、路径大小写与包内一致。",
                    key: "stream:" + url,
                    original: e);
                return null;
            }
            if (req.result != UnityWebRequest.Result.Success)
            {
                HYC.Framework.Diagnostics.HycDiag.Error(
                    "HYC/IO-002",
                    "下载 StreamingAssets 失败（HTTP）：" + url,
                    "UnityWebRequest 返回非成功结果：" + req.error,
                    "确认文件已打进包体、路径大小写与包内一致；Android 的 jar:file:// 前缀由框架统一处理，" +
                    "宿主不要自己拼 StreamingAssets 路径。",
                    key: "stream:" + url);
                return None();
            }
            return req.downloadHandler.data;
        }

        private static byte[] None() => null;

        private static async Task<string> GetTextAsync(string relativePath)
        {
            var b = await GetBytesAsync(relativePath);
            return b == null ? null : Encoding.UTF8.GetString(b);
        }

        private static string Normalize(string p) => p.Replace('\\', '/');
    }
}
