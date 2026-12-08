using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityCore.Master;
using UnityEditor;
using UnityEngine;

namespace UnityCore.Editor.Master
{
    /// <summary>
    /// IMasterEntry実装マスタを全自動検出し、JSON→SOへ一括ベイクするインポータ。
    /// プロジェクト固有の処理は、このクラスを1つだけ継承してoverrideする(自動検出される)。
    /// </summary>
    public class MasterImporter
    {
        /// <summary> メニューやツールからの実行口。プロジェクトの派生クラスがあればそれで取り込む </summary>
        [MenuItem("UnityCore/Master/Import")]
        public static void ImportAll()
        {
            CreateForProject().Import();
        }

        /// <summary> 全マスタのJSONを読み込んでDatabaseアセットへ取り込む </summary>
        public void Import()
        {
            var databaseTypes = BuildDatabaseTypeMap();
            var importerTypes = BuildImporterTypeMap();

            var entryTypes = MasterEntryTypes.Find();
            var assetDirectory = UnityCoreMasterSettings.instance.AssetDirectory;

            foreach (var entryType in entryTypes)
            {
                if (!databaseTypes.TryGetValue(entryType, out var databaseType))
                {
                    throw new InvalidOperationException(
                        $"{entryType.Name} のDatabaseクラスがありません。先に UnityCore/Master/Generate Code を実行し、コンパイル完了後に再実行してください");
                }

                var entries = CreateImporter(entryType, importerTypes).Parse(ReadJson(entryType));
                Validate(entryType, entries);

                var assetPath = $"{assetDirectory}/{databaseType.Name}.asset";
                var database = LoadOrCreateDatabase(databaseType, assetPath);
                database.SetEntriesForImport(entries);
                EditorUtility.SetDirty(database);

                OnDatabaseImported(database, assetPath);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"マスタインポート完了: {entryTypes.Length}マスタ -> {assetDirectory}");
        }

        /// <summary> 1マスタ分のJSONを返す。既定は設定のJSONフォルダにある「型名.json」 </summary>
        protected virtual string ReadJson(Type entryType)
        {
            return File.ReadAllText($"{UnityCoreMasterSettings.instance.JsonDirectory}/{entryType.Name}.json");
        }

        /// <summary> 取り込み前の検証。不正なら例外を投げる。追加の検証はbaseを呼んだうえで足す </summary>
        protected virtual void Validate(Type entryType, Array entries)
        {
            // 外部データのため重複Idはここで弾く
            var usedIds = new HashSet<int>();
            foreach (IMasterEntry entry in entries)
            {
                if (!usedIds.Add(entry.Id))
                {
                    throw new InvalidDataException($"{entryType.Name} のIdが重複しています: {entry.Id}");
                }
            }
        }

        /// <summary> アセット1件の取り込み後に呼ばれる。Addressablesなどへの登録はここで行う </summary>
        protected virtual void OnDatabaseImported(MasterDatabaseBase database, string assetPath)
        {
        }

        /// <summary> 派生クラスがあれば生成し、無ければ基本のインポータを返す。複数あると例外 </summary>
        private static MasterImporter CreateForProject()
        {
            var types = TypeCache.GetTypesDerivedFrom<MasterImporter>().Where(type => !type.IsAbstract).ToArray();
            if (types.Length > 1)
            {
                throw new InvalidOperationException(
                    $"MasterImporterの派生クラスは1つにしてください: {string.Join(", ", types.Select(type => type.Name))}");
            }
            return types.Length == 0 ? new MasterImporter() : (MasterImporter)Activator.CreateInstance(types[0]);
        }

        /// <summary> カスタムインポータがあればそれを、無ければデフォルトを使う </summary>
        private static IMasterJsonImporter CreateImporter(Type entryType, Dictionary<Type, Type> importerTypes)
        {
            var importerType = importerTypes.TryGetValue(entryType, out var customType)
                ? customType
                : typeof(DefaultMasterJsonImporter<>).MakeGenericType(entryType);
            return (IMasterJsonImporter)Activator.CreateInstance(importerType);
        }

        /// <summary> Databaseアセットを読み込む。なければ新規作成する </summary>
        private static MasterDatabaseBase LoadOrCreateDatabase(Type databaseType, string assetPath)
        {
            var database = (MasterDatabaseBase)AssetDatabase.LoadAssetAtPath(assetPath, databaseType);
            if (database == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
                // 作ったばかりのフォルダはAssetDatabaseが未認識で、アセットを作れないため取り込む
                AssetDatabase.Refresh();
                database = (MasterDatabaseBase)ScriptableObject.CreateInstance(databaseType);
                AssetDatabase.CreateAsset(database, assetPath);
            }
            return database;
        }

        /// <summary> エントリ型→具象Databaseクラスの対応表 </summary>
        private static Dictionary<Type, Type> BuildDatabaseTypeMap()
        {
            var map = new Dictionary<Type, Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<MasterDatabaseBase>())
            {
                if (type.IsAbstract || type.IsGenericType)
                {
                    continue;
                }
                map.Add(GetGenericArgument(type, typeof(MasterDatabase<>)), type);
            }
            return map;
        }

        /// <summary> エントリ型→カスタムインポータの対応表 </summary>
        private static Dictionary<Type, Type> BuildImporterTypeMap()
        {
            var map = new Dictionary<Type, Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<IMasterJsonImporter>())
            {
                if (type.IsAbstract || type.IsGenericType)
                {
                    continue;
                }
                map.Add(GetGenericArgument(type, typeof(MasterJsonImporter<>)), type);
            }
            return map;
        }

        /// <summary> 指定のジェネリック基底まで遡ってエントリ型を取り出す </summary>
        private static Type GetGenericArgument(Type type, Type genericBase)
        {
            var current = type.BaseType;
            while (current != null)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == genericBase)
                {
                    return current.GetGenericArguments()[0];
                }
                current = current.BaseType;
            }
            throw new InvalidOperationException($"{type.Name} は {genericBase.Name} を継承していません");
        }
    }
}
