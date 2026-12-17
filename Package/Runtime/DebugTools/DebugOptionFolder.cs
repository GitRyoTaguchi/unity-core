#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;

namespace UnityCore.DebugTools
{
    /// <summary> 登録された項目1件分。項目と、表示するフォルダ・並び順の組 </summary>
    public sealed class DebugOptionEntry
    {
        public DebugOption Option { get; }

        // 所属フォルダの"/"区切りパス。ルート直下なら空文字
        public string FolderPath { get; }

        // フォルダ内での並び順。小さいほど上に並ぶ
        public int Order { get; }

        // 登録された順番。Orderが同じときの並びに使う
        public int RegistrationIndex { get; }

        /// <summary> 項目と表示位置を指定して生成する </summary>
        public DebugOptionEntry(DebugOption option, string folderPath, int order, int registrationIndex)
        {
            Option = option;
            FolderPath = folderPath;
            Order = order;
            RegistrationIndex = registrationIndex;
        }
    }

    /// <summary> 表示用のフォルダ。子フォルダと項目を表示順に持つ </summary>
    public sealed class DebugOptionFolder
    {
        // 子フォルダ(表示順)
        private readonly List<DebugOptionFolder> folders = new List<DebugOptionFolder>();

        // 直下の項目(表示順)
        private readonly List<DebugOptionEntry> options = new List<DebugOptionEntry>();

        // フォルダ名。ルートは空文字
        public string Name { get; }

        // "/"区切りのパス。ルートは空文字
        public string Path { get; }

        // 親フォルダ。ルートはnull
        public DebugOptionFolder Parent { get; }

        public IReadOnlyList<DebugOptionFolder> Folders => folders;

        public IReadOnlyList<DebugOptionEntry> Options => options;

        // 同じ階層のフォルダ間での並び順
        private int Order { get; set; }

        // 最初に項目が登録された順番。Orderが同じときの並びに使う
        private int FirstRegistrationIndex { get; set; }

        /// <summary> 名前と親を指定して生成する。親がnullならルート </summary>
        private DebugOptionFolder(string name, DebugOptionFolder parent)
        {
            Name = name;
            Parent = parent;
            Path = parent == null || parent.Path.Length == 0 ? name : parent.Path + "/" + name;
        }

        /// <summary> 配下(子フォルダ含む)で初期値から変わっている項目の数を数える </summary>
        public int CountModified()
        {
            int count = 0;
            foreach (var entry in options)
            {
                if (entry.Option.IsModified)
                {
                    count++;
                }
            }
            foreach (var folder in folders)
            {
                count += folder.CountModified();
            }
            return count;
        }

        /// <summary> 配下(子フォルダ含む)の項目を表示順に列挙する </summary>
        public IEnumerable<DebugOptionEntry> EnumerateAll()
        {
            foreach (var entry in options)
            {
                yield return entry;
            }
            foreach (var folder in folders)
            {
                foreach (var entry in folder.EnumerateAll())
                {
                    yield return entry;
                }
            }
        }

        /// <summary> 登録内容からルートフォルダを組み立てる </summary>
        internal static DebugOptionFolder BuildRoot(IReadOnlyList<DebugOptionEntry> entries, IReadOnlyDictionary<string, int> folderOrders)
        {
            var root = new DebugOptionFolder(string.Empty, null);
            foreach (var entry in entries)
            {
                var folder = root;
                if (entry.FolderPath.Length > 0)
                {
                    foreach (var name in entry.FolderPath.Split('/'))
                    {
                        folder = folder.GetOrCreateChild(name, entry.RegistrationIndex, folderOrders);
                    }
                }
                folder.options.Add(entry);
            }
            root.Sort();
            return root;
        }

        /// <summary> 名前の一致する子フォルダを返す。無ければ生成して追加する </summary>
        private DebugOptionFolder GetOrCreateChild(string name, int registrationIndex, IReadOnlyDictionary<string, int> folderOrders)
        {
            foreach (var folder in folders)
            {
                if (folder.Name == name)
                {
                    return folder;
                }
            }
            var child = new DebugOptionFolder(name, this) { FirstRegistrationIndex = registrationIndex };
            child.Order = folderOrders.TryGetValue(child.Path, out int order) ? order : 0;
            folders.Add(child);
            return child;
        }

        /// <summary> 配下すべてをOrderの昇順、同じOrderなら登録順に並べ替える </summary>
        private void Sort()
        {
            folders.Sort((a, b) => a.Order != b.Order
                ? a.Order.CompareTo(b.Order)
                : a.FirstRegistrationIndex.CompareTo(b.FirstRegistrationIndex));
            options.Sort((a, b) => a.Order != b.Order
                ? a.Order.CompareTo(b.Order)
                : a.RegistrationIndex.CompareTo(b.RegistrationIndex));
            foreach (var folder in folders)
            {
                folder.Sort();
            }
        }
    }
}
#endif
