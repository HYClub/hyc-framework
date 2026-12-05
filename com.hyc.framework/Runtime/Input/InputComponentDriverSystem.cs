using HYC.Framework.Dots;
using Unity.Entities;
using UnityEngine.InputSystem;

namespace HYC.Framework.Input
{
    /// <summary>
    /// 输入组件驱动系统。挂在 <see cref="UpdateGroup_A0"/>（框架的「输入 tick 采样」组），随固定步长每帧执行。
    /// 遍历 <see cref="InputPlayerRegistry"/> 里所有已注册玩家，对每个玩家遍历所有已注册写入器，
    /// 读出该玩家 InputActionAsset 实例里对应 map 的动作当前值，写进玩家实体上的组件。
    /// <para>未标 [DisableAutoCreation] → 由框架自动装配创建并挂组，宿主无需手动接线。</para>
    /// <para>输入是对象化的（InputSystem），本系统不跑 Burst，属托管 system，符合输入采集的天然形态。</para>
    /// </summary>
    [UpdateInGroup(typeof(UpdateGroup_A0))]
    public partial class InputComponentDriverSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            var em = EntityManager;
            foreach (var kvp in InputPlayerRegistry.Slots)
            {
                var player = kvp.Key;
                var slot = kvp.Value;
                var asset = slot.asset;
                if (asset == null) continue;

                foreach (var writer in InputMapWriterRegistry.All)
                {
                    var map = asset.FindActionMap(writer.MapName);
                    if (map == null) continue;
                    if (!map.enabled) map.Enable();

                    // 单个写入器失败（宿主手写/生成器产物的读取错误、组件结构不匹配等）只跳过该写入器，
                    // 不让整个输入驱动系统中断——否则一个坏字段会把所有玩家的输入一起停掉。
                    try
                    {
                        writer.Write(em, player, map, slot.prev);
                    }
                    catch (System.Exception e)
                    {
                        HYC.Framework.Diagnostics.HycDiag.Error(
                            "HYC/INPUT-003",
                            "输入写入器执行失败：map=" + writer.MapName + "（玩家实体 " + player.Index + "），本帧跳过该写入器",
                            "写入器 " + writer.GetType().Name + " 把 action map 写进组件时抛出异常；其余写入器与玩家继续执行。",
                            "先看同帧是否有 HYC/INPUT-001/002（通常是 action 绑定类型与生成字段类型不相容）；" +
                            "生成物请回到 InputComponentMapping 重新生成，不要手改生成代码。",
                            key: "writer:" + writer.GetType().FullName + ":" + writer.MapName,
                            original: e);
                    }
                }

                // 写完本玩家全部输入组件后，立即回调所有注册方（如 UI 层 lambda），
                // 回调内读到的是本 tick 刚写好的最新组件值。
                InputPlayerRegistry.InvokeHandlers(em, player);
            }
        }
    }
}
