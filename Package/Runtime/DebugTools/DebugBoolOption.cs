#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> ON/OFFのデバッグオプション。トグルで表示する </summary>
    public class DebugBoolOption : DebugValueOption<bool>
    {
        // Valueの別名。ON/OFFの項目として読みやすくするため残している
        public bool Enabled
        {
            get { return Value; }
            set { Value = value; }
        }

        /// <summary> キー・表示名・説明・初期値を指定してオプションを生成する </summary>
        public DebugBoolOption(string key, string label, string description, bool defaultValue = false)
            : base(key, label, description, defaultValue)
        {
        }

        /// <summary> トグル行を生成する </summary>
        public override TRow CreateRow<TRow>(IDebugOptionRowFactory<TRow> factory)
        {
            return factory.CreateBool(this);
        }

        /// <summary> 0/1の整数で保存された値を読み込む </summary>
        protected override bool Load()
        {
            return PlayerPrefs.GetInt(PrefsKey) != 0;
        }

        /// <summary> 0/1の整数で保存する </summary>
        protected override void Save(bool value)
        {
            PlayerPrefs.SetInt(PrefsKey, value ? 1 : 0);
        }
    }
}
#endif
