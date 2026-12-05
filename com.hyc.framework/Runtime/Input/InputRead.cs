// ============================================================
// HYC Framework - 输入读取
// 文件: Runtime/Input/InputRead.cs
// 说明: 把 Input System 的 InputAction 当前值读成框架富状态 struct，并算好边沿
//       （justPressed/justReleased）。由生成的写入器（XxxInputComponentWriter）调用，宿主不直接用。
//
// 读取策略（「读得懂的报错」契约的一部分）:
//   · 首次读取某 action 出异常时，抛出的 Unity 原始异常（Cannot read value of type ...）
//     会被这里接住，转成 HYC/INPUT-001 诊断（现象 / 原因 / 修法 + 原始异常），
//     并把该 action 该类型标记为「读不了」，之后不再每帧抛异常。
//   · 不静默：每次读取仍会经过 HycDiag（同一字段首次全量、之后每 60 秒汇总一次）。
//   · 单个字段读失败只让该字段取默认值，不会中断 InputComponentDriverSystem 的其他字段/玩家。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名，不引入命名空间。
// ============================================================

namespace HYC.Framework.Input
{
    /// <summary>
    /// Input System → 框架富状态 struct 的读取入口。边沿（justPressed/justReleased）按
    /// 「每玩家一份」的上一帧代理值表 <paramref name="prev"/> 计算，key 由写入器拼成 "mapName:actionName"。
    /// </summary>
    public static class InputRead
    {
        /// <summary>按钮判定阈值。</summary>
        public const float ButtonThreshold = 0.5f;

        /// <summary>边沿判定的浮点容差。</summary>
        public const float Eps = 1e-5f;

        /// <summary>错误码：动作绑定的控制值类型与字段要读的类型不相容。</summary>
        public const string CodeTypeMismatch = "HYC/INPUT-001";

        /// <summary>错误码：读取动作时抛出非类型类异常（动作未启用 / 状态异常等）。</summary>
        public const string CodeReadFailed = "HYC/INPUT-002";

        // 「已确认可读」与「读不了」的类型位。正常 action 只有首次读走异常探测，之后直读；
        // 读不了的 action 每帧只报诊断（由 HycDiag 聚合），不再抛异常。
        private const int FlagFloat = 1 << 0;
        private const int FlagVector2 = 1 << 1;
        private const int FlagVector3 = 1 << 2;
        private const int FlagQuaternion = 1 << 3;
        private const int FlagInteger = 1 << 4;

        private static readonly System.Collections.Generic.Dictionary<UnityEngine.InputSystem.InputAction, int> s_OkFlags =
            new System.Collections.Generic.Dictionary<UnityEngine.InputSystem.InputAction, int>();

        private static readonly System.Collections.Generic.Dictionary<UnityEngine.InputSystem.InputAction, int> s_BadFlags =
            new System.Collections.Generic.Dictionary<UnityEngine.InputSystem.InputAction, int>();

        /// <summary>字段槽（fieldKey:flag）→ 首次失败时判定的错误码，供后续聚合沿用同一个码。</summary>
        private static readonly System.Collections.Generic.Dictionary<string, string> s_FailureCode =
            new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>关闭域重载时静态表会跨 Play 保留（旧 InputAction 引用 + 旧判定），进 Play 先清空。</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_OkFlags.Clear();
            s_BadFlags.Clear();
            s_FailureCode.Clear();
        }

        /// <summary>把 InputAction 的 phase 映射成框架枚举。</summary>
        public static InputActionPhaseKind FromPhase(UnityEngine.InputSystem.InputActionPhase p)
        {
            switch (p)
            {
                case UnityEngine.InputSystem.InputActionPhase.Started: return InputActionPhaseKind.Started;
                case UnityEngine.InputSystem.InputActionPhase.Performed: return InputActionPhaseKind.Performed;
                case UnityEngine.InputSystem.InputActionPhase.Canceled: return InputActionPhaseKind.Canceled;
                case UnityEngine.InputSystem.InputActionPhase.Waiting: return InputActionPhaseKind.Waiting;
                default: return InputActionPhaseKind.Disabled;
            }
        }

        public static InputButton ReadButton(
            UnityEngine.InputSystem.InputAction a,
            System.Collections.Generic.Dictionary<string, float> prev, string key)
        {
            if (a == null) return default;

            if (!TryReadFloat(a, FlagFloat, "InputButton（float）", key, out float v)) return default;

            float last = prev.TryGetValue(key, out var l) ? l : 0f;
            bool jp = last < ButtonThreshold && v >= ButtonThreshold;
            bool jr = last >= ButtonThreshold && v < ButtonThreshold;
            prev[key] = v;
            return new InputButton
            {
                value = v,
                phase = (byte)FromPhase(a.phase),
                justPressed = jp,
                justReleased = jr,
            };
        }

        public static InputAxis ReadAxis(
            UnityEngine.InputSystem.InputAction a,
            System.Collections.Generic.Dictionary<string, float> prev, string key)
        {
            if (a == null) return default;

            if (!TryReadFloat(a, FlagFloat, "InputAxis（float）", key, out float v)) return default;

            float last = prev.TryGetValue(key, out var l) ? l : 0f;
            bool jp = Unity.Mathematics.math.abs(last) < Eps && Unity.Mathematics.math.abs(v) >= Eps;
            bool jr = Unity.Mathematics.math.abs(last) >= Eps && Unity.Mathematics.math.abs(v) < Eps;
            prev[key] = v;
            return new InputAxis
            {
                value = v,
                phase = (byte)FromPhase(a.phase),
                justPressed = jp,
                justReleased = jr,
            };
        }

        public static InputVector2 ReadVector2(
            UnityEngine.InputSystem.InputAction a,
            System.Collections.Generic.Dictionary<string, float> prev, string key)
        {
            if (a == null) return default;

            if (!TryReadVector2(a, key, out UnityEngine.Vector2 v)) return default;

            Unity.Mathematics.float2 f = new Unity.Mathematics.float2(v.x, v.y);
            float mag = Unity.Mathematics.math.length(f);
            float last = prev.TryGetValue(key, out var l) ? l : 0f;
            bool jp = last < Eps && mag >= Eps;
            bool jr = last >= Eps && mag < Eps;
            prev[key] = mag;
            return new InputVector2
            {
                value = f,
                phase = (byte)FromPhase(a.phase),
                justPressed = jp,
                justReleased = jr,
            };
        }

        public static InputVector3 ReadVector3(
            UnityEngine.InputSystem.InputAction a,
            System.Collections.Generic.Dictionary<string, float> prev, string key)
        {
            if (a == null) return default;

            if (!TryReadVector3(a, key, out UnityEngine.Vector3 v)) return default;

            Unity.Mathematics.float3 f = new Unity.Mathematics.float3(v.x, v.y, v.z);
            float mag = Unity.Mathematics.math.length(f);
            float last = prev.TryGetValue(key, out var l) ? l : 0f;
            bool jp = last < Eps && mag >= Eps;
            bool jr = last >= Eps && mag < Eps;
            prev[key] = mag;
            return new InputVector3
            {
                value = f,
                phase = (byte)FromPhase(a.phase),
                justPressed = jp,
                justReleased = jr,
            };
        }

        public static InputQuaternion ReadQuaternion(
            UnityEngine.InputSystem.InputAction a,
            System.Collections.Generic.Dictionary<string, float> prev, string key)
        {
            if (a == null) return default;

            if (!TryReadQuaternion(a, key, out UnityEngine.Quaternion v)) return default;

            return new InputQuaternion
            {
                value = new Unity.Mathematics.quaternion(v.x, v.y, v.z, v.w),
                phase = (byte)FromPhase(a.phase),
            };
        }

        public static InputInteger ReadInteger(
            UnityEngine.InputSystem.InputAction a,
            System.Collections.Generic.Dictionary<string, float> prev, string key)
        {
            if (a == null) return default;

            if (!TryReadInteger(a, key, out int v)) return default;

            float fv = v;
            bool jp = false;
            if (prev.TryGetValue(key, out var l))
            {
                if (l != fv) jp = true;
                prev[key] = fv;
            }
            else
            {
                prev[key] = fv; // 首帧不触发边沿
            }
            return new InputInteger
            {
                value = v,
                phase = (byte)FromPhase(a.phase),
                justPressed = jp,
                justReleased = jp,
            };
        }

        // ===== 安全读取：正常路径只有一次字典查询；首次异常转诊断并记住"读不了" =====

        private static bool TryReadFloat(
            UnityEngine.InputSystem.InputAction a, int flag, string want, string fieldKey, out float value)
        {
            value = 0f;
            if (s_OkFlags.TryGetValue(a, out int ok) && (ok & flag) != 0)
            {
                value = a.ReadValue<float>();
                return true;
            }
            if (s_BadFlags.TryGetValue(a, out int bad) && (bad & flag) != 0)
            {
                ReportFailure(a, flag, want, fieldKey, null);
                return false;
            }

            try
            {
                value = a.ReadValue<float>();
                s_OkFlags[a] = ok | flag;
                return true;
            }
            catch (System.Exception e)
            {
                s_BadFlags[a] = bad | flag;
                ReportFailure(a, flag, want, fieldKey, e);
                value = 0f;
                return false;
            }
        }

        private static bool TryReadVector2(
            UnityEngine.InputSystem.InputAction a, string fieldKey, out UnityEngine.Vector2 value)
        {
            value = default;
            if (s_OkFlags.TryGetValue(a, out int ok) && (ok & FlagVector2) != 0)
            {
                value = a.ReadValue<UnityEngine.Vector2>();
                return true;
            }
            if (s_BadFlags.TryGetValue(a, out int bad) && (bad & FlagVector2) != 0)
            {
                ReportFailure(a, FlagVector2, "InputVector2（Vector2）", fieldKey, null);
                return false;
            }

            try
            {
                value = a.ReadValue<UnityEngine.Vector2>();
                s_OkFlags[a] = ok | FlagVector2;
                return true;
            }
            catch (System.Exception e)
            {
                s_BadFlags[a] = bad | FlagVector2;
                ReportFailure(a, FlagVector2, "InputVector2（Vector2）", fieldKey, e);
                value = default;
                return false;
            }
        }

        private static bool TryReadVector3(
            UnityEngine.InputSystem.InputAction a, string fieldKey, out UnityEngine.Vector3 value)
        {
            value = default;
            if (s_OkFlags.TryGetValue(a, out int ok) && (ok & FlagVector3) != 0)
            {
                value = a.ReadValue<UnityEngine.Vector3>();
                return true;
            }
            if (s_BadFlags.TryGetValue(a, out int bad) && (bad & FlagVector3) != 0)
            {
                ReportFailure(a, FlagVector3, "InputVector3（Vector3）", fieldKey, null);
                return false;
            }

            try
            {
                value = a.ReadValue<UnityEngine.Vector3>();
                s_OkFlags[a] = ok | FlagVector3;
                return true;
            }
            catch (System.Exception e)
            {
                s_BadFlags[a] = bad | FlagVector3;
                ReportFailure(a, FlagVector3, "InputVector3（Vector3）", fieldKey, e);
                value = default;
                return false;
            }
        }

        private static bool TryReadQuaternion(
            UnityEngine.InputSystem.InputAction a, string fieldKey, out UnityEngine.Quaternion value)
        {
            value = default;
            if (s_OkFlags.TryGetValue(a, out int ok) && (ok & FlagQuaternion) != 0)
            {
                value = a.ReadValue<UnityEngine.Quaternion>();
                return true;
            }
            if (s_BadFlags.TryGetValue(a, out int bad) && (bad & FlagQuaternion) != 0)
            {
                ReportFailure(a, FlagQuaternion, "InputQuaternion（Quaternion）", fieldKey, null);
                return false;
            }

            try
            {
                value = a.ReadValue<UnityEngine.Quaternion>();
                s_OkFlags[a] = ok | FlagQuaternion;
                return true;
            }
            catch (System.Exception e)
            {
                s_BadFlags[a] = bad | FlagQuaternion;
                ReportFailure(a, FlagQuaternion, "InputQuaternion（Quaternion）", fieldKey, e);
                value = default;
                return false;
            }
        }

        private static bool TryReadInteger(
            UnityEngine.InputSystem.InputAction a, string fieldKey, out int value)
        {
            value = 0;
            if (s_OkFlags.TryGetValue(a, out int ok) && (ok & FlagInteger) != 0)
            {
                value = a.ReadValue<int>();
                return true;
            }
            if (s_BadFlags.TryGetValue(a, out int bad) && (bad & FlagInteger) != 0)
            {
                ReportFailure(a, FlagInteger, "InputInteger（int）", fieldKey, null);
                return false;
            }

            try
            {
                value = a.ReadValue<int>();
                s_OkFlags[a] = ok | FlagInteger;
                return true;
            }
            catch (System.Exception e)
            {
                s_BadFlags[a] = bad | FlagInteger;
                ReportFailure(a, FlagInteger, "InputInteger（int）", fieldKey, e);
                value = 0;
                return false;
            }
        }

        /// <summary>
        /// 报一条读取失败诊断。首次（<paramref name="original"/> 非空）带完整原因与修法；
        /// 之后每帧的调用由 <see cref="HYC.Framework.Diagnostics.HycDiag"/> 聚合（不重复打全量）。
        /// </summary>
        private static void ReportFailure(
            UnityEngine.InputSystem.InputAction a, int flag, string want, string fieldKey, System.Exception original)
        {
            string slot = fieldKey + ":" + flag;
            string code;
            if (original != null)
            {
                code = original is System.InvalidOperationException ? CodeTypeMismatch : CodeReadFailed;
                s_FailureCode[slot] = code;
            }
            else
            {
                code = s_FailureCode.TryGetValue(slot, out var cached) ? cached : CodeTypeMismatch;
            }

            bool typeMismatch = code == CodeTypeMismatch;
            string what = typeMismatch
                ? "输入动作类型不匹配：字段 " + fieldKey + " 无法按 " + want + " 读取动作 \"" + SafeName(a) + "\""
                : "输入动作读取失败：字段 " + fieldKey + " 读取动作 \"" + SafeName(a) + "\"（" + want + "）时抛出异常";

            string cause = null;
            string fix = null;
            if (original != null)
            {
                cause = SafeDescribe(a) +
                        "；本字段按默认值处理，其他输入继续读取（输入驱动系统不会中断）。";
                fix = "把该 action 的绑定改成一维控制（例如 <Mouse>/scroll/y），" +
                      "或把 Control Type 改成与实际控制一致后重新生成组件" +
                      "（生成的字段类型必须与绑定控制的值类型相容：Button/Axis=float、Vector 2=Vector2、Vector 3=Vector3）。";
            }

            HYC.Framework.Diagnostics.HycDiag.Error(
                code, what, cause, fix,
                key: "input:" + fieldKey + ":" + flag,
                original: original);
        }

        private static string SafeName(UnityEngine.InputSystem.InputAction a)
        {
            try { return a != null && !string.IsNullOrEmpty(a.name) ? a.name : "(unnamed)"; }
            catch { return "(unnamed)"; }
        }

        /// <summary>
        /// 把动作的声明类型与绑定路径、解析到的控制值类型拼成一段可读的"原因"。
        /// 任何 InputSystem 内部异常都吞掉退化为基本信息 —— 诊断路径自己绝不能再抛。
        /// </summary>
        private static string SafeDescribe(UnityEngine.InputSystem.InputAction a)
        {
            try
            {
                var sb = new System.Text.StringBuilder(192);
                sb.Append("动作 \"").Append(SafeName(a)).Append("\"，声明 expectedControlType=")
                  .Append(string.IsNullOrEmpty(a.expectedControlType) ? "(未设置)" : a.expectedControlType);

                var bindings = a.bindings;
                if (bindings.Count > 0)
                {
                    sb.Append("，绑定 ").Append(bindings.Count).Append(" 条：");
                    int max = bindings.Count < 4 ? bindings.Count : 4;
                    for (int i = 0; i < max; i++)
                    {
                        if (i > 0) sb.Append("、");
                        string path = bindings[i].effectivePath;
                        sb.Append(string.IsNullOrEmpty(path) ? "(组合/无路径)" : path);
                    }
                    if (bindings.Count > max) sb.Append("…");
                }

                var controls = a.controls;
                if (controls.Count > 0)
                {
                    sb.Append("；解析到的控制值类型：");
                    bool any = false;
                    for (int i = 0; i < controls.Count; i++)
                    {
                        System.Type t = controls[i] != null ? controls[i].valueType : null;
                        if (t == null) continue;
                        if (any) sb.Append("、");
                        sb.Append(t.Name);
                        any = true;
                    }
                }
                return sb.ToString();
            }
            catch (System.Exception)
            {
                return "动作 \"" + SafeName(a) + "\"（读取其绑定/控制类型时也失败了，详见原始异常）";
            }
        }
    }
}
