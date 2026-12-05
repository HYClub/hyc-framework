using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HYC.Simple.Tests
{
    /// <summary>
    /// HYCSimple/Dialogue 的 PlayMode 冒烟：
    /// Demo 会创建 Player/Mara + HYC BaseDialogSystem<Binder>；这里验证对话面板真的打开、台词非空、选项按钮生成。
    /// 导入示例后才会随 Assets/HYCSimple 一起编译。
    /// </summary>
    public sealed class HYCSimpleDialogueHyUiTests
    {
        [UnityTest]
        public IEnumerator Demo_打开HYC对话UI并推进到选项()
        {
            var go = new GameObject("HYCSimpleDialogueDemo");
            var demo = go.AddComponent<HYCSimpleDialogueDemo>();
            yield return null;
            yield return null;

            var canvas = GameObject.Find("HYCSimpleDialogueCanvas");
            Assert.IsNotNull(canvas, "HYC UI canvas 没有创建");
            var agent = Object.FindObjectOfType<HYC.Framework.NPC.NpcAgent>();
            Assert.IsNotNull(agent, "场景没有 NPC");
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            Assert.IsNotNull(world, "没有 World");
            var dialog = world.GetExistingSystemManaged<HYCSimpleDialogueDialogSystem>();
            Assert.IsNotNull(dialog, "HYC BaseDialogSystem 没有实例化");

            var ctx = new HYC.Framework.Dialogue.DialogueContext(
                new HYC.Framework.Dialogue.DialogueSaveData());
            ctx.EnsureFlag("mara_rep", 12);
            ctx.EnsureFlag("met_mara", 1);
            var session = HYC.Framework.Dialogue.DialogueManager.Start(
                agent.Profile.dialogueId, agent.Profile.defaultEntry, ctx);
            Assert.IsNotNull(session, "对话没有启动");
            dialog.Attach(session);
            yield return null;

            var panel = canvas.transform.Find("Panel");
            var body = canvas.transform.Find("Panel/Body")?.GetComponent<UnityEngine.UI.Text>();
            Assert.IsNotNull(panel, "Panel 不存在");
            Assert.IsTrue(panel.gameObject.activeInHierarchy, "对话框没有打开");
            Assert.IsNotNull(body, "Body 不存在");
            Assert.IsTrue(!string.IsNullOrEmpty(body.text), "台词为空");

            dialog.Advance(); // 完成打字机
            dialog.Advance(); // 推进到选项
            yield return null;
            var choices = canvas.transform.Find("Panel/ChoiceRoot");
            Assert.IsNotNull(choices, "ChoiceRoot 不存在");
            Assert.Greater(choices.childCount, 0, "选项按钮没有生成");

            dialog.ClosePanel();
            HYC.Framework.Dialogue.DialogueManager.Stop();
            HYC.Framework.Dialogue.DialogueManager.UnregisterAll();
            HYC.Framework.NPC.NpcInteractionService.Clear();
            HYC.Framework.NPC.NpcProfileRegistry.Clear();
            Object.DestroyImmediate(go);
        }
    }
}

