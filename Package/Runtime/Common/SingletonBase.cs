using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityCore
{
    /// <summary> MonoBehaviourを継承しない純粋C#のシングルトン基底クラス </summary>
    public abstract class SingletonBase<T> where T : SingletonBase<T>, new()
    {
        private static T instance = null;

        public static T Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new T();
#if UNITY_EDITOR
                    // Domain Reload無効時にPlay間で状態が持ち越されないよう、破棄処理を登録する
                    SingletonResetRegistry.Register(() => instance = null);
#endif
                }

                return instance;
            }
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// SingletonBaseのインスタンス破棄を一括で行う。エディタ専用。
    /// Enter Play ModeのReload Domainを無効にしたとき、static変数が前回Playのまま残るのを防ぐ。
    /// </summary>
    internal static class SingletonResetRegistry
    {
        private static readonly List<Action> resetActions = new List<Action>();

        /// <summary> インスタンス破棄処理を登録する </summary>
        public static void Register(Action resetAction)
        {
            resetActions.Add(resetAction);
        }

        /// <summary> Play開始時に全Singletonのインスタンスを破棄する </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            foreach (var resetAction in resetActions)
            {
                resetAction();
            }
            resetActions.Clear();
        }
    }
#endif
}
