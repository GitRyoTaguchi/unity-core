#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> 値を持つデバッグオプションの基底。PlayerPrefsで永続化し、再生・再起動をまたいで値を保持する </summary>
    public abstract class DebugValueOption<T> : DebugOption
    {
        // PlayerPrefsからの読み込み結果のキャッシュ。毎フレーム参照されても保存領域へアクセスしないようにする
        private T cachedValue;

        // キャッシュが読み込み済みか
        private bool isLoaded = false;

        // 保存値が無いときと、Reset時の値
        public T DefaultValue { get; }

        public T Value
        {
            get
            {
                if (!isLoaded)
                {
                    cachedValue = PlayerPrefs.HasKey(PrefsKey) ? Load() : DefaultValue;
                    isLoaded = true;
                }
                return cachedValue;
            }
            set
            {
                var normalized = Normalize(value);
                if (EqualityComparer<T>.Default.Equals(Value, normalized))
                {
                    return;
                }
                cachedValue = normalized;
                Save(normalized);
                PlayerPrefs.Save();
                NotifyChanged();
            }
        }

        public override bool IsModified => !EqualityComparer<T>.Default.Equals(Value, DefaultValue);

        /// <summary> 保存キー・表示名・説明・初期値を指定して生成する </summary>
        protected DebugValueOption(string key, string label, string description, T defaultValue)
            : base(key, label, description)
        {
            DefaultValue = defaultValue;
        }

        /// <summary> 保存値を消して初期値へ戻す </summary>
        public override void Reset()
        {
            bool wasModified = IsModified;
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            cachedValue = DefaultValue;
            isLoaded = true;
            if (wasModified)
            {
                NotifyChanged();
            }
        }

        /// <summary> 設定値を範囲内へ丸めるなど、保存前に正規化する。既定では何もしない </summary>
        protected virtual T Normalize(T value)
        {
            return value;
        }

        /// <summary> PlayerPrefsから値を読み込む。キーが存在するときだけ呼ばれる </summary>
        protected abstract T Load();

        /// <summary> PlayerPrefsへ値を書き込む </summary>
        protected abstract void Save(T value);
    }
}
#endif
