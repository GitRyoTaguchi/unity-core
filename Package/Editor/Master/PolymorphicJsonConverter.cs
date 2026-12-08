using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace UnityCore.Editor.Master
{
    /// <summary> 種別enumのIdをディスクリミネータに具象型へ振り分ける多態デシリアライズ・シリアライズの共通基盤 </summary>
    public class PolymorphicJsonConverter<TBase, TTypeEnum> : JsonConverter<TBase>
        where TBase : class
        where TTypeEnum : struct, Enum
    {
        // 種別Idを持つJSONキー名
        private readonly string discriminatorKey;

        // 種別 → 具象型
        private readonly IReadOnlyDictionary<TTypeEnum, Type> typeMap;

        // 具象型 → 種別。書き込み時にdiscriminatorを引くための逆引き
        private readonly IReadOnlyDictionary<Type, TTypeEnum> reverseTypeMap;

        // 具象型を読み書きする用。ここでbaseのConverterを再帰させないため専用シリアライザを持つ
        private static readonly JsonSerializer ConcreteSerializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            // [Serializable]なクラスのprivateフィールドまで読み書きさせる
            ContractResolver = new DefaultContractResolver { IgnoreSerializableAttribute = false },
        });

        public override bool CanWrite => true;

        /// <summary> 判別キーと型対応表を指定してコンバーターを生成する </summary>
        public PolymorphicJsonConverter(string discriminatorKey, IReadOnlyDictionary<TTypeEnum, Type> typeMap)
        {
            this.discriminatorKey = discriminatorKey;
            this.typeMap = typeMap;
            reverseTypeMap = typeMap.ToDictionary(pair => pair.Value, pair => pair.Key);
        }

        /// <summary> 判別キーの値から具象型を決めてJSONを読み込む </summary>
        public override TBase ReadJson(JsonReader reader, Type objectType, TBase existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            var jsonObject = JObject.Load(reader);
            var discriminator = (TTypeEnum)Enum.ToObject(typeof(TTypeEnum), jsonObject[discriminatorKey].Value<int>());

            if (typeMap.TryGetValue(discriminator, out var concreteType) == false)
            {
                throw new NotSupportedException($"未対応の種別: {typeof(TTypeEnum).Name}.{discriminator}");
            }

            return (TBase)jsonObject.ToObject(concreteType, ConcreteSerializer);
        }

        /// <summary> オブジェクトをJSONへ書き出す </summary>
        public override void WriteJson(JsonWriter writer, TBase value, JsonSerializer serializer)
        {
            var concreteType = value.GetType();
            if (reverseTypeMap.TryGetValue(concreteType, out var discriminator) == false)
            {
                throw new NotSupportedException(
                    $"{typeof(TTypeEnum).Name} に未登録の型です: {concreteType.Name}。TypeMapへの追加が必要です");
            }

            var jsonObject = JObject.FromObject(value, ConcreteSerializer);
            jsonObject.AddFirst(new JProperty(discriminatorKey, Convert.ToInt32(discriminator)));
            jsonObject.WriteTo(writer);
        }
    }
}
