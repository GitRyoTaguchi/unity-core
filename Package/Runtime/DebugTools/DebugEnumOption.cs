#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCore.DebugTools
{
    /// <summary> 表示側が型引数を知らずに選択肢を扱うためのEnumオプションの窓口 </summary>
    public interface IDebugEnumOption
    {
        // 以下2つはDebugOptionの同名メンバーが実装する。表示側がDebugOptionへキャストせずに済むよう窓口へ出している
        string Label { get; }

        string Description { get; }

        // 種類によらない共通の行の生成に使うため、DebugOptionとして取り出す
        DebugOption Option { get; }

        // 選択肢の表示名(enumの定義順)
        IReadOnlyList<string> ChoiceNames { get; }

        // 選択中の選択肢の位置(ChoiceNamesのindex)
        int SelectedIndex { get; set; }
    }

    /// <summary> enumから1つを選ぶデバッグオプション。ドロップダウンで表示する </summary>
    public class DebugEnumOption<TEnum> : DebugValueOption<TEnum>, IDebugEnumOption where TEnum : struct, Enum
    {
        // 選択肢の値(enumの定義順)
        private static readonly TEnum[] ChoiceValues = (TEnum[])Enum.GetValues(typeof(TEnum));

        // 選択肢の表示名(ChoiceValuesと同じ並び)
        private static readonly string[] ChoiceNameArray = Array.ConvertAll(ChoiceValues, value => value.ToString());

        public IReadOnlyList<string> ChoiceNames => ChoiceNameArray;

        DebugOption IDebugEnumOption.Option => this;

        public int SelectedIndex
        {
            get { return Array.IndexOf(ChoiceValues, Value); }
            set { Value = ChoiceValues[value]; }
        }

        /// <summary> キー・表示名・説明・初期値を指定してオプションを生成する </summary>
        public DebugEnumOption(string key, string label, string description, TEnum defaultValue)
            : base(key, label, description, defaultValue)
        {
        }

        /// <summary> ドロップダウン行を生成する </summary>
        public override TRow CreateRow<TRow>(IDebugOptionRowFactory<TRow> factory)
        {
            return factory.CreateEnum(this);
        }

        /// <summary> 名前で保存された値を読み込む。enumから消えた名前なら初期値を返す </summary>
        protected override TEnum Load()
        {
            return Enum.TryParse(PlayerPrefs.GetString(PrefsKey), out TEnum value) ? value : DefaultValue;
        }

        /// <summary> enumの並び替えで値がずれないよう、数値ではなく名前で保存する </summary>
        protected override void Save(TEnum value)
        {
            PlayerPrefs.SetString(PrefsKey, value.ToString());
        }
    }
}
#endif
