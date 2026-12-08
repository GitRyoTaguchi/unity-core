using System;
using UnityEngine;

namespace UnityCore
{
    /// <summary> MonoBehaviourのシングルトン基底クラス </summary>
    public abstract class SingletonMonoBehaviour<T> : MonoBehaviour where T : SingletonMonoBehaviour<T>
    {
        private static T instance = null;

        public static T Instance
        {
            get
            {
                // 未初期化ならエラー出しとく
                if (instance == null)
                {
                    Logger.LogError($"No Object : {typeof(T).Name}");
                    return null;
                }

                return instance;
            }
        }

        /// <summary> インスタンスを登録する </summary>
        protected virtual void Awake()
        {
            if (instance == null)
            {
                instance = (T)this;
            }
            // 同一クラスが重複してるならエラー出す
            else
            {
                Logger.LogError($"Duplicate Object {typeof(T).Name}");
            }
        }
    }
}