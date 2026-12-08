using System;
using System.Collections.Generic;

namespace UnityCore.Master
{
    /// <summary> マスタ管理クラス。読み込み済みのマスタアセットを受け取り、読み取りアクセスを提供する。読み込み方法はプロジェクト側で決める </summary>
    public class MasterManager : SingletonBase<MasterManager>
    {
        private readonly Dictionary<Type, IMaster> masters = new Dictionary<Type, IMaster>();

        public bool IsLoaded { get; private set; } = false;

        /// <summary> 渡されたアセットで全マスタを登録し直す。同じエントリ型が重複していると例外 </summary>
        public void Load(IEnumerable<MasterDatabaseBase> databases)
        {
            masters.Clear();
            foreach (var database in databases)
            {
                masters.Add(database.EntryType, database.CreateMaster());
            }
            IsLoaded = true;
        }

        /// <summary> エントリ型を指定してマスタテーブルを取得する </summary>
        public MasterTable<TEntry> Get<TEntry>() where TEntry : class, IMasterEntry
        {
            return (MasterTable<TEntry>)masters[typeof(TEntry)];
        }
    }
}
