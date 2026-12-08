using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> スマートUI選択の設定をProject Settingsに表示するプロバイダー </summary>
    public class SmartUISelectionSettingsProvider : SettingsProvider
    {
        public const string SettingsPath = "Project/Smart UI Selection";
        const string StyleSheetPath = "Packages/com.gitryotaguchi.unity-core/Editor/SmartUISelection/SmartUISelectionSettings.uss";

        SmartUISelectionSettingsProvider() : base(SettingsPath, SettingsScope.Project)
        {
        }

        [SettingsProvider]
        static SettingsProvider Create() => new SmartUISelectionSettingsProvider();

        /// <summary> 設定画面のUIを構築する </summary>
        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            var settings = SmartUISelectionSettings.instance;
            // ScriptableSingletonはNotEditableが付いておりSerializedObject経由の編集がブロックされるため外す
            settings.hideFlags &= ~HideFlags.NotEditable;
            var serializedSettings = new SerializedObject(settings);

            rootElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath));

            var container = new VisualElement();
            container.AddToClassList("sus-root");

            var smartSelection = AddSection(container, "スマート選択");
            AddFields(smartSelection, "enabled", "spriteAlphaHitTestEnabled", "alphaThreshold");

            var clickThrough = AddSection(container, "クリックスルー");
            AddFields(clickThrough, "clickThroughEnabled", "physicsRaycastEnabled");

            var autoHide = AddSection(container, "Auto Hide");
            AddFields(autoHide, "autoHideEnabled", "autoHideDistance");

            var keyOperation = AddSection(container, "キー操作");
            AddFields(keyOperation, "pushToUseMode", "pushToUseKey");
            keyOperation.Add(new HelpBox("ESCキー押下中は除外リストが一時的に無効になります。", HelpBoxMessageType.Info));

            var exclusion = AddSection(container, "除外リスト");
            AddFields(exclusion, "excludeNames", "excludeTags", "excludeCanvasNames");

            container.Bind(serializedSettings);
            // 変更のたびに永続化する
            container.TrackSerializedObjectValue(serializedSettings, _ => SmartUISelectionSettings.instance.Save());
            rootElement.Add(container);
        }

        /// <summary> タイトルつきのセクションを追加して返す </summary>
        static VisualElement AddSection(VisualElement container, string title)
        {
            var section = new VisualElement();
            section.AddToClassList("sus-section");

            var label = new Label(title);
            label.AddToClassList("sus-section-title");
            section.Add(label);

            container.Add(section);
            return section;
        }

        /// <summary> 指定したプロパティのフィールドをセクションへ追加する </summary>
        static void AddFields(VisualElement section, params string[] propertyNames)
        {
            foreach (var propertyName in propertyNames)
            {
                section.Add(new PropertyField { bindingPath = propertyName });
            }
        }
    }
}
