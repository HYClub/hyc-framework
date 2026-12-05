// ============================================================
// HYC Framework - 天赋树模块(Editor)
// 文件: Editor/Talent/TalentTreeViewEditor.cs
// 说明: TalentTreeView 的 Inspector —— 把「⚡ 生成 / 刷新 UI」放到组件上,
//       并给出树/样式/校验的状态摘要(根因: 只有菜单入口时, 用户会以为组件里没生成入口)。
//
// IMGUI 铁律(AGENTS §9.①): 摘要与按钮**每帧都画**, 只换文案 / 用 DisabledScope 表达不可用,
// 绝不按状态增删控件 —— 否则 Layout/Repaint 控件集合错位, 报 ArgumentNullException: target。
//
// ⚠ 本文件按仓库 AGENTS.md §9.⑧「命名空间铁律」写全名, 不引入 using 命名空间。
// ============================================================

namespace HYC.Framework.Talent.Editor
{
    /// <summary>TalentTreeView 的自定义 Inspector：状态摘要 + 一键生成。</summary>
    [UnityEditor.CustomEditor(typeof(TalentTreeView))]
    public class TalentTreeViewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            TalentTreeView view = (TalentTreeView)target;

            // ---- 摘要(始终两个字段, 只换文案) ----
            UnityEditor.EditorGUILayout.Space(2f);
            using (new UnityEditor.EditorGUILayout.VerticalScope(UnityEditor.EditorStyles.helpBox))
            {
                UnityEditor.EditorGUILayout.LabelField("状态", SummaryOf(view), UnityEditor.EditorStyles.miniLabel);
                UnityEditor.EditorGUILayout.LabelField("校验", ValidateText(view), UnityEditor.EditorStyles.miniLabel);
            }

            // ---- 操作(始终绘制; 不可用时置灰并说明原因) ----
            bool canBuild = view.treeAsset != null && ErrorCount(view) == 0;

            using (new UnityEditor.EditorGUI.DisabledScope(!canBuild))
            {
                if (UnityEngine.GUILayout.Button("⚡ 生成 / 刷新 UI", UnityEngine.GUILayout.Height(28f)))
                    RunBuild(view);
            }

            if (UnityEngine.GUILayout.Button("新建样式资产…"))
            {
                TalentStyleProfile created = TalentUIHierarchyBuilder.CreateStyleProfileAsset();
                if (created != null)
                {
                    UnityEditor.Undo.RecordObject(view, "指定天赋样式资产");
                    view.styleProfile = created;
                    UnityEditor.EditorUtility.SetDirty(view);
                }
            }

            using (new UnityEditor.EditorGUILayout.HorizontalScope())
            {
                if (UnityEngine.GUILayout.Button("收集子节点"))
                {
                    UnityEditor.Undo.RecordObject(view, "收集天赋卡片");
                    view.CollectNodes();
                    UnityEditor.EditorUtility.SetDirty(view);
                }

                using (new UnityEditor.EditorGUI.DisabledScope(view.treeAsset == null))
                {
                    if (UnityEngine.GUILayout.Button("打开树编辑器"))
                        TalentTreeWindow.Open();
                }
            }

            UnityEditor.EditorGUILayout.Space(4f);
            DrawDefaultInspector();
        }

        private void RunBuild(TalentTreeView view)
        {
            string err = TalentUIHierarchyBuilder.Build(view);
            if (err == null)
            {
                UnityEditor.EditorUtility.SetDirty(view);
                UnityEditor.SceneView.RepaintAll();
                return;
            }
            UnityEditor.EditorUtility.DisplayDialog("生成天赋 UI 失败", err, "好");
        }

        /// <summary>树内节点数 / 已生成卡片数 —— 直接回答"为什么 Nodes 是空的"。</summary>
        private static string SummaryOf(TalentTreeView view)
        {
            int treeNodes = view.treeAsset != null && view.treeAsset.nodes != null ? view.treeAsset.nodes.Count : 0;
            int treeLinks = view.treeAsset != null && view.treeAsset.links != null ? view.treeAsset.links.Count : 0;
            int cards = view.Nodes != null ? view.Nodes.Count : 0;

            string style = view.styleProfile != null ? view.styleProfile.name : "(未指定样式资产)";
            return "树内节点 " + treeNodes + " · 连线 " + treeLinks + " · 已生成卡片 " + cards + " · 样式 " + style;
        }

        private static int ErrorCount(TalentTreeView view)
        {
            if (view.treeAsset == null) return 0;
            System.Collections.Generic.List<TalentIssue> issues = TalentTreeValidator.Validate(view.treeAsset);
            int n = 0;
            for (int i = 0; i < issues.Count; i++) if (issues[i].IsError) n++;
            return n;
        }

        private static string ValidateText(TalentTreeView view)
        {
            if (view.treeAsset == null) return "未指定树资产";

            System.Collections.Generic.List<TalentIssue> issues = TalentTreeValidator.Validate(view.treeAsset);
            int errors = 0;
            int warns = 0;
            for (int i = 0; i < issues.Count; i++)
            {
                if (issues[i].IsError) errors++;
                else warns++;
            }

            if (errors == 0 && warns == 0) return "通过（无问题）";
            if (errors == 0) return "通过（" + warns + " 条警告，可生成）";

            // 只回显第一条错误, 完整列表在生成被拦时弹出 —— 避免 Inspector 里刷一屏。
            string first = "";
            for (int i = 0; i < issues.Count; i++)
            {
                if (!issues[i].IsError) continue;
                first = issues[i].Message;
                break;
            }
            return errors + " 条错误（需先修正）：" + first;
        }
    }
}
