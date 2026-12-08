#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// 実機用デバッグメニューの起動導線。
    /// シーンへ配置せず起動時に自動生成することで、本番シーンにデバッグ用オブジェクトを残さない。
    /// </summary>
    public static class DebugMenuActivator
    {
        /// <summary> ゲーム起動時にデバッグメニューを生成する </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var menu = new GameObject("DebugMenu", typeof(DebugMenuView), typeof(TapVisualizer));
            Object.DontDestroyOnLoad(menu);

            // EventSystemが無いシーンでもメニューを操作できるようにする保険
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("DebugEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                Object.DontDestroyOnLoad(eventSystem);
            }
        }
    }
}
#endif
