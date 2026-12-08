#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// デバッグメニューとオプションWindowに並べる項目の登録先。
    /// プロジェクト固有の項目は、シーン読み込み前(とエディタ読み込み時)にRegisterする。
    /// </summary>
    public static class DebugOptionRegistry
    {
        public static readonly DebugBoolOption TapVisualizer = new DebugBoolOption(
            "TapVisualizer", "タップ可視化", "タップ/クリック可能なボタンを枠で強調表示する");

        private static readonly List<DebugBoolOption> options = new List<DebugBoolOption> { TapVisualizer };

        /// <summary> 表示順に並んだ登録済みの項目 </summary>
        public static IReadOnlyList<DebugBoolOption> All => options;

        /// <summary> 項目を末尾に追加する。登録済みのものは無視する </summary>
        public static void Register(params DebugBoolOption[] additions)
        {
            foreach (var option in additions)
            {
                // Domain Reload無効時は同じ項目が繰り返し登録されるため弾く
                if (!options.Contains(option))
                {
                    options.Add(option);
                }
            }
        }
    }
}
#endif
