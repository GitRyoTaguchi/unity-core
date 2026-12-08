using System;
using System.Globalization;

namespace UnityCore.Editor.Utility
{
    /// <summary> 文字列化された値の比較。数値として読めるものは桁ずれを防ぐため数値順で比べる </summary>
    public static class NaturalValueComparer
    {
        /// <summary> 両方が数値なら数値順、そうでなければ文字列の序数順で比べる </summary>
        public static int Compare(string a, string b)
        {
            if (double.TryParse(a, NumberStyles.Any, CultureInfo.InvariantCulture, out var numberA)
                && double.TryParse(b, NumberStyles.Any, CultureInfo.InvariantCulture, out var numberB))
            {
                return numberA.CompareTo(numberB);
            }
            return string.Compare(a, b, StringComparison.Ordinal);
        }
    }
}
