// =============================================================================
//  HYCSimple · Dialogue 示例 · HYC UI Binder
//  说明: 手写 IComponentBinder。真实项目由「HYC Framework/UI/Generate UI Binders」
//        生成同形状的 Binder；本示例不依赖生成器/Addressables，运行时搭 Canvas 后绑定。
// =============================================================================

namespace HYC.Simple
{
    public sealed class HYCSimpleDialogueBinder : HYC.Framework.UI.IComponentBinder
    {
        public UnityEngine.GameObject Root;
        public UnityEngine.CanvasGroup Group;
        public UnityEngine.GameObject Panel;
        public UnityEngine.UI.Text Speaker;
        public UnityEngine.UI.Text Body;
        public UnityEngine.UI.Text Hint;
        public UnityEngine.UI.Text Prompt;
        public UnityEngine.UI.Text Toast;
        public UnityEngine.Transform ChoiceRoot;
        public UnityEngine.UI.Button Continue;

        public void Reset(UnityEngine.GameObject root)
        {
            Root = root;
            if (root == null) return;
            Group = root.GetComponent<UnityEngine.CanvasGroup>();
            Panel = Find(root, "Panel");
            Speaker = FindText(root, "Panel/Speaker");
            Body = FindText(root, "Panel/Body");
            Hint = FindText(root, "Panel/Hint");
            ChoiceRoot = Find(root, "Panel/ChoiceRoot")?.transform;
            Continue = Find(root, "Panel/Continue")?.GetComponent<UnityEngine.UI.Button>();
            Prompt = FindText(root, "Prompt");
            Toast = FindText(root, "Toast");
        }

        private static UnityEngine.GameObject Find(UnityEngine.GameObject root, string path)
        {
            var t = root.transform.Find(path);
            return t != null ? t.gameObject : null;
        }

        private static UnityEngine.UI.Text FindText(UnityEngine.GameObject root, string path)
            => Find(root, path)?.GetComponent<UnityEngine.UI.Text>();
    }
}
