#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> 範囲付きの小数のデバッグオプション。スライダーで表示する </summary>
    public class DebugFloatOption : DebugValueOption<float>
    {
        // スライダーの下限
        public float Min { get; }

        // スライダーの上限
        public float Max { get; }

        // 値の刻み幅。0以下なら刻まない
        public float Step { get; }

        /// <summary> キー・表示名・説明・初期値・範囲・刻み幅を指定してオプションを生成する </summary>
        public DebugFloatOption(string key, string label, string description, float defaultValue, float min, float max, float step = 0f)
            : base(key, label, description, defaultValue)
        {
            Min = min;
            Max = max;
            Step = step;
        }

        /// <summary> スライダー行を生成する </summary>
        public override TRow CreateRow<TRow>(IDebugOptionRowFactory<TRow> factory)
        {
            return factory.CreateFloat(this);
        }

        /// <summary> 刻み幅へ丸めたうえで範囲内に収める </summary>
        protected override float Normalize(float value)
        {
            if (Step > 0f)
            {
                value = Min + Mathf.Round((value - Min) / Step) * Step;
            }
            return Mathf.Clamp(value, Min, Max);
        }

        /// <summary> 保存値を読み込む。範囲を後から狭めた場合に備えて丸める </summary>
        protected override float Load()
        {
            return Normalize(PlayerPrefs.GetFloat(PrefsKey));
        }

        /// <summary> 小数として保存する </summary>
        protected override void Save(float value)
        {
            PlayerPrefs.SetFloat(PrefsKey, value);
        }
    }
}
#endif
