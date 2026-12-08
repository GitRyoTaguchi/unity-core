using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> UIを無視して背後の非UIオブジェクトを選択するピッカー </summary>
    public static class ClickThroughPicker
    {
        // UIを飛ばして再ピックする際の無限ループ防止
        const int MaxPickIterations = 16;

        /// <summary>
        /// UIを透過して背後の3D/2Dオブジェクトを選択する。ヒットなしならnull。
        /// </summary>
        public static GameObject Pick(Vector2 guiPosition)
        {
            var picked = PickNonUIGameObject(guiPosition);
            if (picked != null)
            {
                return picked;
            }

            if (!SmartUISelectionSettings.instance.physicsRaycastEnabled)
            {
                return null;
            }

            // 見た目のないコライダーのみのオブジェクトも選択できるようにする
            var ray = HandleUtility.GUIPointToWorldRay(guiPosition);
            if (Physics.Raycast(ray, out var hit3D) && IsInCurrentStage(hit3D.collider.gameObject))
            {
                return hit3D.collider.gameObject;
            }

            var hit2D = Physics2D.GetRayIntersection(ray);
            if (hit2D.collider != null && IsInCurrentStage(hit2D.collider.gameObject))
            {
                return hit2D.collider.gameObject;
            }

            return null;
        }

        /// <summary> 現在編集中のステージに属するか判定する </summary>
        static bool IsInCurrentStage(GameObject gameObject)
        {
            return StageUtility.GetStageHandle(gameObject) == StageUtility.GetCurrentStageHandle();
        }

        /// <summary> 指定位置にあるUI以外のGameObjectを返す。なければnull </summary>
        static GameObject PickNonUIGameObject(Vector2 guiPosition)
        {
            var ignoreList = new GameObject[MaxPickIterations];
            for (var i = 0; i < MaxPickIterations; i++)
            {
                var picked = HandleUtility.PickGameObject(guiPosition, false, ignoreList);
                if (picked == null)
                {
                    return null;
                }

                if (picked.GetComponentInParent<Canvas>() == null)
                {
                    return picked;
                }

                ignoreList[i] = picked;
            }
            return null;
        }
    }
}
