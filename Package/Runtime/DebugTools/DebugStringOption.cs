#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> 文字列のデバッグオプション。入力フィールドで表示する </summary>
    public class DebugStringOption : DebugValueOption<string>
    {
        /// <summary> キー・表示名・説明・初期値を指定してオプションを生成する </summary>
        public DebugStringOption(string key, string label, string description, string defaultValue = "")
            : base(key, label, description, defaultValue)
        {
        }

        /// <summary> 入力フィールド行を生成する </summary>
        public override TRow CreateRow<TRow>(IDebugOptionRowFactory<TRow> factory)
        {
            return factory.CreateString(this);
        }

        /// <summary> 未入力とnullを同じ扱いにするため空文字へそろえる </summary>
        protected override string Normalize(string value)
        {
            return value ?? string.Empty;
        }

        /// <summary> 保存値を読み込む </summary>
        protected override string Load()
        {
            return PlayerPrefs.GetString(PrefsKey);
        }

        /// <summary> 文字列として保存する </summary>
        protected override void Save(string value)
        {
            PlayerPrefs.SetString(PrefsKey, value);
        }
    }
}
#endif
