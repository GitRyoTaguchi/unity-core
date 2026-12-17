#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// 行と項目の値の変更を結び付ける。項目の値が変わるたびに行の表示を更新し、行の破棄と同時に購読を解除する。
    /// 一覧を作り直すたびに行が破棄されるため、解除しないと破棄済みの行を更新しようとしてしまう。
    /// </summary>
    internal sealed class DebugMenuRowBinding : MonoBehaviour
    {
        // 購読している項目
        private DebugOption option = null;

        // 項目の値が変わったときに行の表示を更新する処理
        private Action onChanged = null;

        /// <summary> 項目の値の変更の購読を始める </summary>
        public void Bind(DebugOption option, Action onChanged)
        {
            this.option = option;
            this.onChanged = onChanged;
            option.Changed += onChanged;
        }

        /// <summary> 購読を解除する </summary>
        private void OnDestroy()
        {
            option.Changed -= onChanged;
        }
    }
}
#endif
