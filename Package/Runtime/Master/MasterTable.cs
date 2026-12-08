using System.Collections.Generic;

namespace UnityCore.Master
{
    /// <summary> マスタ管理クラスが型を問わずマスタを保持するためのマーカー </summary>
    public interface IMaster
    {
    }

    /// <summary> Idからエントリを引くマスタテーブル(読み取り専用) </summary>
    public class MasterTable<TEntry> : IMaster where TEntry : class, IMasterEntry
    {
        private readonly Dictionary<int, TEntry> entries;

        public IReadOnlyList<TEntry> All { get; }

        /// <summary> エントリ配列からIdで引けるテーブルを生成する </summary>
        public MasterTable(TEntry[] entries)
        {
            this.entries = new Dictionary<int, TEntry>(entries.Length);
            foreach (var entry in entries)
            {
                this.entries.Add(entry.Id, entry);
            }
            All = entries;
        }

        /// <summary> Idに対応するエントリを返す </summary>
        public TEntry Find(int id)
        {
            return entries[id];
        }

        /// <summary> Idに対応するエントリを取得する。存在しなければfalse </summary>
        public bool TryGet(int id, out TEntry entry)
        {
            return entries.TryGetValue(id, out entry);
        }
    }
}
