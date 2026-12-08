using UnityEditor;

namespace UnityCore.Editor.Master
{
    /// <summary> マスタ関連ツールの入出力先の設定。ProjectSettingsに保存し、プロジェクトごとに変えられる </summary>
    [FilePath("ProjectSettings/UnityCoreMasterSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public class UnityCoreMasterSettings : ScriptableSingleton<UnityCoreMasterSettings>
    {
        public string JsonDirectory = "Assets/MasterJson";
        public string AssetDirectory = "Assets/MasterData";
        public string GeneratedDirectory = "Assets/Scripts/Generated/Master";
        public string GeneratedNamespace = "Generated";

        /// <summary> 現在の値をProjectSettingsへ保存する </summary>
        public void Save()
        {
            Save(true);
        }

        /// <summary> Project Settingsに設定画面を登録する </summary>
        [SettingsProvider]
        private static SettingsProvider CreateProvider()
        {
            return new SettingsProvider("Project/UnityCore Master", SettingsScope.Project)
            {
                guiHandler = _ =>
                {
                    EditorGUI.BeginChangeCheck();
                    var jsonDirectory = EditorGUILayout.DelayedTextField("マスタJSONの場所", instance.JsonDirectory);
                    var assetDirectory = EditorGUILayout.DelayedTextField("マスタアセットの場所", instance.AssetDirectory);
                    var generatedDirectory = EditorGUILayout.DelayedTextField("生成コードの出力先", instance.GeneratedDirectory);
                    var generatedNamespace = EditorGUILayout.DelayedTextField("生成コードの名前空間", instance.GeneratedNamespace);
                    if (EditorGUI.EndChangeCheck())
                    {
                        instance.JsonDirectory = jsonDirectory;
                        instance.AssetDirectory = assetDirectory;
                        instance.GeneratedDirectory = generatedDirectory;
                        instance.GeneratedNamespace = generatedNamespace;
                        instance.Save();
                    }
                },
            };
        }
    }
}
