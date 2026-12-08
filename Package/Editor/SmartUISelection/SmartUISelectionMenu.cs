using UnityEditor;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> スマートUI選択のメニュー項目 </summary>
    public static class SmartUISelectionMenu
    {
        const string EnabledMenuPath = "Tools/Smart UI Selection/Enabled";
        const string AutoHideMenuPath = "Tools/Smart UI Selection/Turn Auto Hide On";
        const string SettingsMenuPath = "Tools/Smart UI Selection/Settings...";

        /// <summary> スマートUI選択の有効/無効を切り替える </summary>
        [MenuItem(EnabledMenuPath)]
        static void ToggleEnabled()
        {
            var settings = SmartUISelectionSettings.instance;
            settings.enabled = !settings.enabled;
            settings.Save();
        }

        /// <summary> 有効/無効メニューのチェック状態を更新する </summary>
        [MenuItem(EnabledMenuPath, true)]
        static bool ValidateToggleEnabled()
        {
            Menu.SetChecked(EnabledMenuPath, SmartUISelectionSettings.instance.enabled);
            return true;
        }

        /// <summary> Canvas自動非表示の有効/無効を切り替える </summary>
        [MenuItem(AutoHideMenuPath)]
        static void ToggleAutoHide()
        {
            var settings = SmartUISelectionSettings.instance;
            settings.autoHideEnabled = !settings.autoHideEnabled;
            settings.Save();
        }

        /// <summary> 自動非表示メニューのチェック状態を更新する </summary>
        [MenuItem(AutoHideMenuPath, true)]
        static bool ValidateToggleAutoHide()
        {
            Menu.SetChecked(AutoHideMenuPath, SmartUISelectionSettings.instance.autoHideEnabled);
            return true;
        }

        /// <summary> スマートUI選択の設定画面を開く </summary>
        [MenuItem(SettingsMenuPath)]
        static void OpenSettings()
        {
            SettingsService.OpenProjectSettings(SmartUISelectionSettingsProvider.SettingsPath);
        }
    }
}
