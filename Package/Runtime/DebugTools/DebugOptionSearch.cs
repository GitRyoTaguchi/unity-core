#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

namespace UnityCore.DebugTools
{
    /// <summary> デバッグオプションの検索。エディタWindowと実機メニューで同じ結果になるよう共通化している </summary>
    public static class DebugOptionSearch
    {
        // 検索語の区切り(半角・全角スペース)
        private static readonly char[] TermSeparators = { ' ', '　' };

        /// <summary> 検索語か「変更中のみ」の絞り込みが有効か判定する </summary>
        public static bool IsFiltering(string query, bool modifiedOnly)
        {
            return modifiedOnly || !string.IsNullOrWhiteSpace(query);
        }

        /// <summary>
        /// 表示名・説明・フォルダパスのいずれかに全検索語を含む項目を表示順に返す。
        /// 大文字小文字は区別せず、スペース区切りの語はAND条件として扱う。
        /// </summary>
        /// <param name="modifiedOnly"> trueなら初期値から変わっている項目だけに絞る </param>
        public static List<DebugOptionEntry> Find(DebugOptionFolder root, string query, bool modifiedOnly)
        {
            string[] terms = (query ?? string.Empty).Split(TermSeparators, StringSplitOptions.RemoveEmptyEntries);
            var results = new List<DebugOptionEntry>();
            foreach (var entry in root.EnumerateAll())
            {
                if (modifiedOnly && !entry.Option.IsModified)
                {
                    continue;
                }
                if (MatchesAll(entry, terms))
                {
                    results.Add(entry);
                }
            }
            return results;
        }

        /// <summary> フォルダパスを「共通 > 表示」の形の表示用文字列にする </summary>
        public static string ToDisplayPath(string folderPath)
        {
            return folderPath.Replace("/", " > ");
        }

        /// <summary> 項目がすべての検索語を含むか判定する </summary>
        private static bool MatchesAll(DebugOptionEntry entry, string[] terms)
        {
            foreach (var term in terms)
            {
                if (!Contains(entry.Option.Label, term)
                    && !Contains(entry.Option.Description, term)
                    && !Contains(entry.FolderPath, term))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary> 大文字小文字を区別せずに部分一致を判定する </summary>
        private static bool Contains(string text, string term)
        {
            return text.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
#endif
