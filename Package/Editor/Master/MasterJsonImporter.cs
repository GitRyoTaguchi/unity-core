using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityCore.Master;

namespace UnityCore.Editor.Master
{
    /// <summary> インポータがエントリ型を問わずJSONを解釈するための非ジェネリック窓口 </summary>
    public interface IMasterJsonImporter
    {
        Array Parse(string json);
    }

    /// <summary> マスタJSON共通のデシリアライズ設定 </summary>
    public static class MasterJsonSettings
    {
        /// <summary> モデルの[Serializable] privateフィールドへ流し込むための設定を作る </summary>
        public static JsonSerializerSettings Create()
        {
            return new JsonSerializerSettings
            {
                ContractResolver = new DefaultContractResolver { IgnoreSerializableAttribute = false },
            };
        }
    }

    /// <summary> マスタごとのJSON解釈基底。特殊な解釈が必要なマスタはこれを継承する(自動検出される) </summary>
    public abstract class MasterJsonImporter<TEntry> : IMasterJsonImporter where TEntry : class, IMasterEntry
    {
        Array IMasterJsonImporter.Parse(string json)
        {
            return ParseEntries(json);
        }

        protected abstract TEntry[] ParseEntries(string json);
    }

    /// <summary> カスタムインポータが無いマスタ用。recordsキー配下をエントリ配列として読む </summary>
    public sealed class DefaultMasterJsonImporter<TEntry> : MasterJsonImporter<TEntry> where TEntry : class, IMasterEntry
    {
        /// <summary> JSONの内容をエントリ配列に変換する </summary>
        protected override TEntry[] ParseEntries(string json)
        {
            return JsonConvert.DeserializeObject<Wrapper>(json, MasterJsonSettings.Create()).records;
        }

        /// <summary> JSONのルート構造 </summary>
        [Serializable]
        private class Wrapper
        {
            public TEntry[] records;
        }
    }
}
