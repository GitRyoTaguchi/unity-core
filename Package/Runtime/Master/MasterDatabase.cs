using System;
using UnityEngine;

namespace UnityCore.Master
{
    /// <summary> マスタのベイク先SO基底。Addressablesのラベル一括ロードのため非ジェネリックで定義する </summary>
    public abstract class MasterDatabaseBase : ScriptableObject
    {
        public abstract Type EntryType { get; }

        public abstract IMaster CreateMaster();

#if UNITY_EDITOR
        /// <summary> インポータからのベイク専用 </summary>
        public abstract void SetEntriesForImport(Array entries);

        /// <summary> ビューア専用。型を知らずにエントリを取り出す </summary>
        public abstract Array GetEntriesForViewer();
#endif
    }

    /// <summary> マスタごとの具象SOはコード生成でこのクラスを継承して作られる </summary>
    public abstract class MasterDatabase<TEntry> : MasterDatabaseBase where TEntry : class, IMasterEntry
    {
        [SerializeField] private TEntry[] entries;
        public TEntry[] Entries => entries;

        public override Type EntryType => typeof(TEntry);

        /// <summary> エントリからマスタを生成する </summary>
        public override IMaster CreateMaster()
        {
            return new MasterTable<TEntry>(entries);
        }

#if UNITY_EDITOR
        /// <summary> 取り込み用にエントリを設定する </summary>
        public override void SetEntriesForImport(Array entries)
        {
            this.entries = (TEntry[])entries;
        }

        /// <summary> ビューア表示用にエントリ配列を返す </summary>
        public override Array GetEntriesForViewer()
        {
            return entries;
        }
#endif
    }
}
