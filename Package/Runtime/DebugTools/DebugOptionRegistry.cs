#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// デバッグメニューとオプションWindowに並べる項目の登録先。
    /// プロジェクト固有の項目は、シーン読み込み前(とエディタ読み込み時)に「バトル/プレイヤー」のような"/"区切りのフォルダパス付きでRegisterする。
    /// </summary>
    public static class DebugOptionRegistry
    {
        // 共通項目を置くフォルダ
        public const string CommonFolderPath = "共通";

        public static readonly DebugBoolOption TapVisualizer = new DebugBoolOption(
            "TapVisualizer", "タップ可視化", "タップ/クリック可能なボタンを枠で強調表示する");

        // 登録順に並んだ項目
        private static readonly List<DebugOptionEntry> entries = new List<DebugOptionEntry>();

        // SetFolderOrderで指定されたフォルダの並び順(キーは正規化済みのパス)
        private static readonly Dictionary<string, int> folderOrders = new Dictionary<string, int>();

        // 組み立て済みのツリー。登録内容が変わるまで使い回す
        private static DebugOptionFolder cachedRoot = null;

        /// <summary> 登録順に並んだ登録済みの項目 </summary>
        public static IReadOnlyList<DebugOptionEntry> Entries => entries;

        /// <summary> 登録内容からフォルダのツリーを組み立てて返す。並びはOrderの昇順、同じOrderなら登録順 </summary>
        public static DebugOptionFolder Root => cachedRoot ??= DebugOptionFolder.BuildRoot(entries, folderOrders);

        /// <summary> 共通項目を登録する </summary>
        static DebugOptionRegistry()
        {
            Register(CommonFolderPath, TapVisualizer);
        }

        /// <summary> フォルダに入れずルート直下へ項目を追加する </summary>
        public static void Register(params DebugOption[] options)
        {
            Register(string.Empty, 0, options);
        }

        /// <summary> 指定のフォルダパス("/"区切り)へ項目を追加する </summary>
        public static void Register(string folderPath, params DebugOption[] options)
        {
            Register(folderPath, 0, options);
        }

        /// <summary> 指定のフォルダパスへ並び順付きで項目を追加する。登録済みの項目は無視する </summary>
        /// <param name="order"> フォルダ内での並び順。小さいほど上に並ぶ </param>
        public static void Register(string folderPath, int order, params DebugOption[] options)
        {
            string normalizedPath = NormalizePath(folderPath);
            foreach (var option in options)
            {
                // Domain Reload無効時は同じ項目が繰り返し登録されるため弾く
                if (Contains(option))
                {
                    continue;
                }
                entries.Add(new DebugOptionEntry(option, normalizedPath, order, entries.Count));
            }
            cachedRoot = null;
        }

        /// <summary> フォルダの並び順を指定する。指定しないフォルダは0で、同じ値なら先に登録された順に並ぶ </summary>
        /// <param name="order"> 同じ階層のフォルダ間での並び順。小さいほど上に並ぶ </param>
        public static void SetFolderOrder(string folderPath, int order)
        {
            folderOrders[NormalizePath(folderPath)] = order;
            cachedRoot = null;
        }

        /// <summary> 登録済みの項目か判定する </summary>
        private static bool Contains(DebugOption option)
        {
            foreach (var entry in entries)
            {
                if (entry.Option == option)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary> 前後の空白・空の区切りを取り除き、表記ゆれで別フォルダにならないようそろえる </summary>
        private static string NormalizePath(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                return string.Empty;
            }
            var names = new List<string>();
            foreach (var name in folderPath.Split('/'))
            {
                string trimmed = name.Trim();
                if (trimmed.Length > 0)
                {
                    names.Add(trimmed);
                }
            }
            return string.Join("/", names);
        }
    }
}
#endif
