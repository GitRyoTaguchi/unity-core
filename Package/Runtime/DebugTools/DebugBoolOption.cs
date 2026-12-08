#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> デバッグ用のON/OFFオプション1件分。PlayerPrefsで永続化し、再生・再起動をまたいで状態を保持する </summary>
    public class DebugBoolOption
    {
        // 通常のセーブデータとキーが衝突しないようデバッグ専用のプレフィックスを付ける
        private const string PrefsKeyPrefix = "UnityCore.DebugOptions.";

        private readonly string prefsKey;

        // オプションWindowに表示する名前
        public string Label { get; }

        // オプションWindowに表示する説明
        public string Description { get; }

        public bool Enabled
        {
            get { return PlayerPrefs.GetInt(prefsKey, 0) != 0; }
            set
            {
                PlayerPrefs.SetInt(prefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary> キー・表示名・説明を指定してオプションを生成する </summary>
        public DebugBoolOption(string key, string label, string description)
        {
            prefsKey = PrefsKeyPrefix + key;
            Label = label;
            Description = description;
        }
    }
}
#endif
