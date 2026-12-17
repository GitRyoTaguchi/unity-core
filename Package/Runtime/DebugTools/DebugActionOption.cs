#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> 押すと処理を実行するデバッグ項目。値は持たず保存もしない </summary>
    public class DebugActionOption : DebugOption
    {
        // 押されたときに実行する処理
        private readonly Action action;

        // Play中でないと実行できない(ゲームの状態を操作する処理向け)
        public bool RequiresPlayMode { get; }

        // 今押せるか。エディタの非Play中はRequiresPlayModeの項目を押せない
        public bool CanExecute => !RequiresPlayMode || Application.isPlaying;

        /// <summary> キー・表示名・説明・実行する処理を指定して生成する </summary>
        public DebugActionOption(string key, string label, string description, Action action, bool requiresPlayMode = false)
            : base(key, label, description)
        {
            this.action = action;
            RequiresPlayMode = requiresPlayMode;
        }

        /// <summary> 処理を実行する。実行できない状態なら何もしない </summary>
        public void Execute()
        {
            if (!CanExecute)
            {
                return;
            }
            action();
        }

        /// <summary> ボタン行を生成する </summary>
        public override TRow CreateRow<TRow>(IDebugOptionRowFactory<TRow> factory)
        {
            return factory.CreateAction(this);
        }
    }
}
#endif
