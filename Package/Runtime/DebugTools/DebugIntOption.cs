#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> 範囲付きの整数のデバッグオプション。スライダーで表示する </summary>
    public class DebugIntOption : DebugValueOption<int>
    {
        // スライダーの下限
        public int Min { get; }

        // スライダーの上限
        public int Max { get; }

        /// <summary> キー・表示名・説明・初期値・範囲を指定してオプションを生成する </summary>
        public DebugIntOption(string key, string label, string description, int defaultValue, int min, int max)
            : base(key, label, description, defaultValue)
        {
            Min = min;
            Max = max;
        }

        /// <summary> スライダー行を生成する </summary>
        public override TRow CreateRow<TRow>(IDebugOptionRowFactory<TRow> factory)
        {
            return factory.CreateInt(this);
        }

        /// <summary> 範囲外の値を範囲内へ丸める </summary>
        protected override int Normalize(int value)
        {
            return Mathf.Clamp(value, Min, Max);
        }

        /// <summary> 保存値を読み込む。範囲を後から狭めた場合に備えて丸める </summary>
        protected override int Load()
        {
            return Normalize(PlayerPrefs.GetInt(PrefsKey));
        }

        /// <summary> 整数として保存する </summary>
        protected override void Save(int value)
        {
            PlayerPrefs.SetInt(PrefsKey, value);
        }
    }
}
#endif
