using UnityCore.DebugTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityCore.Editor.DebugTools
{
    /// <summary> デバッグオプションの有効化Window。定義(DebugOptionRegistry.All)を並べるだけなので項目追加時の修正は不要 </summary>
    public class DebugOptionsWindow : EditorWindow
    {
        private const string StyleSheetPath = "Packages/com.gitryotaguchi.unity-core/Editor/DebugTools/DebugOptionsWindow.uss";

        /// <summary> デバッグオプションウィンドウを開く </summary>
        [MenuItem("Tools/UnityCore/デバッグオプション")]
        private static void Open()
        {
            var window = GetWindow<DebugOptionsWindow>("デバッグオプション");
            window.minSize = new Vector2(320f, 200f);
        }

        /// <summary> 全デバッグオプションのトグルを並べたUIを構築する </summary>
        public void CreateGUI()
        {
            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath));

            var container = new VisualElement();
            container.AddToClassList("dbg-root");
            rootVisualElement.Add(container);

            var helpBox = new HelpBox(
                "デバッグオプション。設定はローカル(PlayerPrefs)に保持される。エディタとDevelopment Buildでのみ有効で、リリースビルドには含まれない。",
                HelpBoxMessageType.Info);
            container.Add(helpBox);

            foreach (var option in DebugOptionRegistry.All)
            {
                container.Add(BuildOption(option));
            }
        }

        /// <summary> デバッグオプション1件分のトグル行を生成する </summary>
        private static VisualElement BuildOption(DebugBoolOption option)
        {
            var card = new VisualElement();
            card.AddToClassList("dbg-option");
            card.EnableInClassList("dbg-option--on", option.Enabled);

            var toggle = new Toggle(option.Label) { value = option.Enabled };
            toggle.AddToClassList("dbg-option-toggle");
            toggle.RegisterValueChangedCallback(changed =>
            {
                option.Enabled = changed.newValue;
                card.EnableInClassList("dbg-option--on", changed.newValue);
            });
            card.Add(toggle);

            var description = new Label(option.Description);
            description.AddToClassList("dbg-option-description");
            card.Add(description);

            return card;
        }
    }
}
