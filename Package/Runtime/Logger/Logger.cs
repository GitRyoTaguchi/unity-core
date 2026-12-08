using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace UnityCore
{
    /// <summary> 条件付きログ表示 </summary>
    public static class Logger
    {
        // todo : とりあえず仮でEditor用のみで定義しておく
        
        /// <summary> 通常ログを出力する </summary>
        [Conditional("UNITY_EDITOR")]
        public static void Log(object message)
        {
            Debug.Log(message);
        }
        
        /// <summary> 警告ログを出力する </summary>
        [Conditional("UNITY_EDITOR")]
        public static void LogWarning(object message)
        {
            Debug.LogWarning(message);
        }
        
        /// <summary> エラーログを出力する </summary>
        [Conditional("UNITY_EDITOR")]
        public static void LogError(object message)
        {
            Debug.LogError(message);
        }
    }
}