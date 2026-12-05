// ============================================================
// HYC Framework - Diagnostics
// 文件: Runtime/Diagnostics/HycDiag.cs
// 说明: 框架统一的「读得懂的报错」入口。
//
// 为什么要有它（不是简单包一层 Debug.LogError）:
//   · 第三方 / Unity 抛出的原始异常（"Cannot read value of type 'float' from control ..."）
//     只说了"什么坏了"，没说"哪配错了、怎么改"。宿主拿到这种错误只能来问我们。
//   · 同一个配置错误往往每帧复发（输入读取、UI 刷新），裸 LogException 会把 Console 刷满，
//     真正有信息量的首次异常反而被淹没。
//   ⇒ 统一格式：[错误码] 现象 / 定位 / 原因 / 修法 + 首次完整堆栈；
//     同一 key 首次全量，之后按 RepeatSummaryInterval 秒汇总一次，结束时 Flush 汇总。
//     级别仍是 Error / Warning —— 只换内容，不静默、不吞异常。
//
// 错误码约定：[HYC/<模块>-<序号>]，码表见 Documentation~/97-错误码与诊断.md。
//
// 严格模式：编译宏 HYC_STRICT_DIAGNOSTICS（或运行时 HycDiag.StrictMode = true）下，
//   Error 在打印后抛出 HycDiagnosticException —— CI / 真机自测用来把"可容错"的错误变成硬失败。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名，不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Diagnostics
{
    /// <summary>严格模式下由 <see cref="HycDiag"/> 抛出的诊断异常（携带错误码）。</summary>
    public sealed class HycDiagnosticException : System.Exception
    {
        /// <summary>错误码，形如 <c>HYC/INPUT-001</c>。</summary>
        public string Code { get; }

        public HycDiagnosticException(string code, string message, System.Exception inner = null)
            : base(message, inner)
        {
            Code = code;
        }
    }

    /// <summary>
    /// 框架统一诊断入口：把"原始异常 + 修法"报成一条可读错误，并对高频重复做计数聚合。
    ///
    /// <para><b>调用约定</b>：框架在「配置 / 数据 / 外部资产」边界 catch 到异常时，不要直接
    /// <c>Debug.LogException</c>、也不要只打 <c>ex.Message</c>，一律走本类并给出四段内容：
    /// <c>what</c>（现象，一句话）/ <c>cause</c>（框架判断出的原因）/ <c>fix</c>（可执行的修法）。
    /// 判断不了原因时只写现象 + 原始异常，并在 <c>cause</c> 里列出常见原因，不要编造。</para>
    ///
    /// <para><b>线程</b>：内部有锁，任何线程可调；但 Unity 的 Debug 日志本身建议主线程。</para>
    /// </summary>
    public static class HycDiag
    {
        /// <summary>同一处错误再次输出汇总行的时间间隔（秒）。</summary>
        public const float RepeatSummaryInterval = 60f;

        /// <summary>错误码缺省值（调用方没给码时用）。</summary>
        public const string UnknownCode = "HYC/UNKNOWN-000";

#if HYC_STRICT_DIAGNOSTICS
        /// <summary>严格模式默认值（编译宏 <c>HYC_STRICT_DIAGNOSTICS</c> 打开时为 true）。</summary>
        public static bool StrictMode = true;
#else
        /// <summary>严格模式默认值；运行时可改。为 true 时 <see cref="Error"/> 打印后抛出 <see cref="HycDiagnosticException"/>。</summary>
        public static bool StrictMode = false;
#endif

        private static readonly object s_Gate = new object();
        private static readonly System.Collections.Generic.Dictionary<string, int> s_Counts =
            new System.Collections.Generic.Dictionary<string, int>();
        private static readonly System.Collections.Generic.Dictionary<string, float> s_FirstTime =
            new System.Collections.Generic.Dictionary<string, float>();
        private static readonly System.Collections.Generic.Dictionary<string, float> s_NextSummary =
            new System.Collections.Generic.Dictionary<string, float>();
        private static readonly System.Collections.Generic.Dictionary<string, string> s_What =
            new System.Collections.Generic.Dictionary<string, string>();
        private static readonly System.Collections.Generic.Dictionary<string, string> s_Code =
            new System.Collections.Generic.Dictionary<string, string>();

        private static int s_TotalCount;
        private static bool s_QuittingHooked;

        /// <summary>把原始异常 + 定位 + 原因 + 修法报成一条 Error（同一 key 首次全量，之后按间隔汇总）。</summary>
        public static void Error(
            string code,
            string what,
            string cause = null,
            string fix = null,
            string key = null,
            UnityEngine.Object context = null,
            System.Exception original = null,
            [System.Runtime.CompilerServices.CallerMemberName] string member = null,
            [System.Runtime.CompilerServices.CallerFilePath] string file = null,
            [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            Report(true, code, what, cause, fix, key, context, original, member, file, line);
        }

        /// <summary>同 <see cref="Error"/>，但输出为 Warning（可恢复 / 已降级的情况）。</summary>
        public static void Warn(
            string code,
            string what,
            string cause = null,
            string fix = null,
            string key = null,
            UnityEngine.Object context = null,
            System.Exception original = null,
            [System.Runtime.CompilerServices.CallerMemberName] string member = null,
            [System.Runtime.CompilerServices.CallerFilePath] string file = null,
            [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            Report(false, code, what, cause, fix, key, context, original, member, file, line);
        }

        /// <summary>把本会话累计的诊断打一张汇总表并清空计数（停止 Play / 退出应用 / 测试用）。</summary>
        public static void Flush(string reason = null)
        {
            string summary;
            int kinds;
            lock (s_Gate)
            {
                kinds = s_Counts.Count;
                if (kinds == 0) return;

                var sb = new System.Text.StringBuilder(256);
                sb.Append("[HYC/诊断汇总] 本会话共 ").Append(s_TotalCount).Append(" 次、")
                  .Append(kinds).Append(" 类诊断");
                if (!string.IsNullOrEmpty(reason)) sb.Append("（触发：").Append(reason).Append('）');
                sb.AppendLine();
                foreach (var pair in s_Counts)
                {
                    string code = s_Code.TryGetValue(pair.Key, out var c) ? c : UnknownCode;
                    sb.Append("  │ ").Append(code).Append(" × ").Append(pair.Value)
                      .Append(" — ").Append(s_What.TryGetValue(pair.Key, out var w) ? w : pair.Key)
                      .AppendLine();
                }

                s_Counts.Clear();
                s_FirstTime.Clear();
                s_NextSummary.Clear();
                s_What.Clear();
                s_Code.Clear();
                s_TotalCount = 0;
                summary = sb.ToString();
            }

            UnityEngine.Debug.Log(summary);
        }

        /// <summary>清空聚合状态（测试 / 域重载用）。</summary>
        public static void Reset()
        {
            lock (s_Gate)
            {
                s_Counts.Clear();
                s_FirstTime.Clear();
                s_NextSummary.Clear();
                s_What.Clear();
                s_Code.Clear();
                s_TotalCount = 0;
            }
        }

        private static void Report(
            bool isError, string code, string what, string cause, string fix,
            string key, UnityEngine.Object context, System.Exception original,
            string member, string file, int line)
        {
            if (string.IsNullOrEmpty(code)) code = UnknownCode;
            if (string.IsNullOrEmpty(what)) what = "（未填写现象）";
            if (string.IsNullOrEmpty(member)) member = "（未知成员）";

            string dedupKey = code + "|" + (string.IsNullOrEmpty(key) ? member + ":" + line : key);

            bool first;
            bool due;
            int count;
            float elapsed;
            float now = UnityEngine.Time.realtimeSinceStartup;

            lock (s_Gate)
            {
                EnsureQuitHook();
                s_TotalCount++;

                if (!s_Counts.TryGetValue(dedupKey, out count))
                {
                    first = true;
                    s_FirstTime[dedupKey] = now;
                    s_NextSummary[dedupKey] = now + RepeatSummaryInterval;
                    s_What[dedupKey] = what;
                    s_Code[dedupKey] = code;
                    count = 0;
                }
                else
                {
                    first = false;
                }

                count++;
                s_Counts[dedupKey] = count;

                float next = s_NextSummary.TryGetValue(dedupKey, out var n) ? n : now;
                due = !first && now >= next;
                if (due) s_NextSummary[dedupKey] = now + RepeatSummaryInterval;

                float firstTime = s_FirstTime.TryGetValue(dedupKey, out var f) ? f : now;
                elapsed = now - firstTime;
            }

            if (!first && !due)
                return; // 重复之间静默计数，等间隔汇总或 Flush

            string message;
            if (first)
            {
                message = BuildFull(code, what, cause, fix, member, file, line, original);
            }
            else
            {
                message = "[" + code + "] 仍在重复（本会话累计 " + count + " 次，距首次 " +
                          (int)elapsed + " 秒）：" + what;
            }

            if (isError)
                UnityEngine.Debug.LogError(message, context);
            else
                UnityEngine.Debug.LogWarning(message, context);

            if (isError && StrictMode)
                throw new HycDiagnosticException(code, "[" + code + "] " + what, original);
        }

        private static string BuildFull(
            string code, string what, string cause, string fix,
            string member, string file, int line, System.Exception original)
        {
            var sb = new System.Text.StringBuilder(384);
            sb.Append('[').Append(code).Append("] ").AppendLine(what);
            sb.Append("  │ 定位：").Append(member).Append("（").Append(Shorten(file)).Append(':').Append(line).AppendLine("）");
            if (!string.IsNullOrEmpty(cause))
                sb.Append("  │ 原因：").AppendLine(cause);
            if (!string.IsNullOrEmpty(fix))
                sb.Append("  │ 修法：").AppendLine(fix);
            if (original != null)
            {
                sb.Append("  │ 原始异常：").Append(original.GetType().Name).Append(": ").AppendLine(original.Message);
                string stack = original.StackTrace;
                if (!string.IsNullOrEmpty(stack))
                {
                    string[] lines = stack.Split('\n');
                    int max = lines.Length < 6 ? lines.Length : 6;
                    for (int i = 0; i < max; i++)
                        sb.Append("  │   ").AppendLine(lines[i].TrimEnd());
                }
            }
            sb.Append("  │ 说明：同一处错误只打一次全量，之后每 ")
              .Append((int)RepeatSummaryInterval).Append(" 秒汇总一次；会话结束时打总表。");
            return sb.ToString();
        }

        private static string Shorten(string file)
        {
            if (string.IsNullOrEmpty(file)) return "(unknown)";
            const string pkg = "com.hyc.framework";
            int i = file.LastIndexOf(pkg, System.StringComparison.OrdinalIgnoreCase);
            if (i >= 0) return file.Substring(i).Replace('\\', '/');
            return System.IO.Path.GetFileName(file);
        }

        private static void EnsureQuitHook()
        {
            if (s_QuittingHooked) return;
            s_QuittingHooked = true;
            UnityEngine.Application.quitting += OnQuitting;
        }

        private static void OnQuitting()
        {
            UnityEngine.Application.quitting -= OnQuitting;
            s_QuittingHooked = false;
            Flush("Application.quitting");
        }

        /// <summary>关闭域重载时静态状态会跨 Play 保留，进 Play 先清空，避免把上次会话的计数带进来。</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Reset();
            s_QuittingHooked = false;
        }
    }
}
