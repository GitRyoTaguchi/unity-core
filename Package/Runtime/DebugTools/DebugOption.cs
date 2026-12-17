#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

namespace UnityCore.DebugTools
{
    /// <summary> デバッグオプション1件分の基底。表示名・説明と、種類ごとの表示行の生成を受け持つ </summary>
    public abstract class DebugOption
    {
        // 通常のセーブデータとキーが衝突しないようデバッグ専用のプレフィックスを付ける
        private const string PrefsKeyPrefix = "UnityCore.DebugOptions.";

        // 保存キー。表示上のフォルダ(パス)とは独立しているため、項目を移動しても保存値は引き継がれる
        protected string PrefsKey { get; }

        // オプション一覧に表示する名前
        public string Label { get; }

        // オプション一覧に表示する説明
        public string Description { get; }

        // 初期値から変わっているか。フォルダの変更件数表示と「変更中のみ」の絞り込みに使う
        public virtual bool IsModified => false;

        // この項目の値が変わったときに通知する
        public event Action Changed;

        // いずれかの項目の値が変わったときに通知する。複数の表示(エディタと実機)の同期に使う
        public static event Action<DebugOption> AnyChanged;

        /// <summary> 保存キー・表示名・説明を指定して生成する </summary>
        protected DebugOption(string key, string label, string description)
        {
            PrefsKey = PrefsKeyPrefix + key;
            Label = label;
            Description = description;
        }

        /// <summary> 値を初期値へ戻す。値を持たない項目では何もしない </summary>
        public virtual void Reset()
        {
        }

        /// <summary> 種類に応じた表示行を生成する。種類の追加時に表示側の対応漏れをコンパイルエラーで検出するためのダブルディスパッチ </summary>
        public abstract TRow CreateRow<TRow>(IDebugOptionRowFactory<TRow> factory);

        /// <summary> 値の変更を購読者へ通知する </summary>
        protected void NotifyChanged()
        {
            Changed?.Invoke();
            AnyChanged?.Invoke(this);
        }
    }
}
#endif
