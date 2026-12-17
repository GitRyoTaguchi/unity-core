#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace UnityCore.DebugTools
{
    /// <summary>
    /// 種類ごとの表示行の生成。エディタWindowと実機メニューがそれぞれ実装する。
    /// 項目の種類を増やしたときにここへメソッドを足せば、両方の表示側で対応漏れがコンパイルエラーになる。
    /// </summary>
    public interface IDebugOptionRowFactory<TRow>
    {
        /// <summary> トグル行を生成する </summary>
        TRow CreateBool(DebugBoolOption option);

        /// <summary> 整数スライダー行を生成する </summary>
        TRow CreateInt(DebugIntOption option);

        /// <summary> 小数スライダー行を生成する </summary>
        TRow CreateFloat(DebugFloatOption option);

        /// <summary> ドロップダウン行を生成する </summary>
        TRow CreateEnum(IDebugEnumOption option);

        /// <summary> 入力フィールド行を生成する </summary>
        TRow CreateString(DebugStringOption option);

        /// <summary> 実行ボタン行を生成する </summary>
        TRow CreateAction(DebugActionOption option);
    }
}
#endif
