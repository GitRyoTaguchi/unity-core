using System;
using System.Text.RegularExpressions;
using UnityCore.Editor.Utility;

namespace UnityCore.Editor.Master
{
    /// <summary> 絞り込み条件の比較方法 </summary>
    public enum MasterFilterOperator
    {
        Contains,
        NotContains,
        Equal,
        NotEqual,
        Greater,
        GreaterOrEqual,
        Less,
        LessOrEqual,
        StartsWith,
        EndsWith,
        IsEmpty,
        IsNotEmpty,
        Regex,
    }

    /// <summary> MasterViewerWindowの1カラムに対する絞り込み条件 </summary>
    public class MasterFilterCondition
    {
        public static readonly string[] OperatorLabels =
        {
            "含む", "含まない", "=", "!=", ">", ">=", "<", "<=", "前方一致", "後方一致", "空", "空でない", "正規表現",
        };

        public int ColumnIndex;
        public MasterFilterOperator Operator;
        public string Value = string.Empty;

        /// <summary> 値が未入力の条件は絞り込みに影響させない(追加直後に全行が消えるのを防ぐ) </summary>
        public bool IsActive => Operator is MasterFilterOperator.IsEmpty or MasterFilterOperator.IsNotEmpty
            || !string.IsNullOrEmpty(Value);

        /// <summary> セルの値が条件に一致するか判定する </summary>
        public bool Matches(string[] cells)
        {
            var cell = cells[ColumnIndex];
            switch (Operator)
            {
                case MasterFilterOperator.Contains:
                    return cell.IndexOf(Value, StringComparison.OrdinalIgnoreCase) >= 0;
                case MasterFilterOperator.NotContains:
                    return cell.IndexOf(Value, StringComparison.OrdinalIgnoreCase) < 0;
                case MasterFilterOperator.Equal:
                    return NaturalValueComparer.Compare(cell, Value) == 0;
                case MasterFilterOperator.NotEqual:
                    return NaturalValueComparer.Compare(cell, Value) != 0;
                case MasterFilterOperator.Greater:
                    return NaturalValueComparer.Compare(cell, Value) > 0;
                case MasterFilterOperator.GreaterOrEqual:
                    return NaturalValueComparer.Compare(cell, Value) >= 0;
                case MasterFilterOperator.Less:
                    return NaturalValueComparer.Compare(cell, Value) < 0;
                case MasterFilterOperator.LessOrEqual:
                    return NaturalValueComparer.Compare(cell, Value) <= 0;
                case MasterFilterOperator.StartsWith:
                    return cell.StartsWith(Value, StringComparison.OrdinalIgnoreCase);
                case MasterFilterOperator.EndsWith:
                    return cell.EndsWith(Value, StringComparison.OrdinalIgnoreCase);
                case MasterFilterOperator.IsEmpty:
                    return IsEmptyCell(cell);
                case MasterFilterOperator.IsNotEmpty:
                    return !IsEmptyCell(cell);
                case MasterFilterOperator.Regex:
                    return MatchesRegex(cell);
                default:
                    throw new ArgumentOutOfRangeException(nameof(Operator), Operator, null);
            }
        }

        /// <summary> セルが空(空文字)か判定する </summary>
        private static bool IsEmptyCell(string cell)
        {
            return cell.Length == 0 || cell == "null" || cell == "[]";
        }

        /// <summary> セルが正規表現に一致するか判定する </summary>
        private bool MatchesRegex(string cell)
        {
            try
            {
                return Regex.IsMatch(cell, Value, RegexOptions.IgnoreCase);
            }
            catch (ArgumentException)
            {
                // 入力途中の不正な正規表現は何にもマッチさせない
                return false;
            }
        }
    }
}
