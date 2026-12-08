using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> カーソルが近づいたCanvasをSceneビューで自動的に非表示にするコントローラー </summary>
    [InitializeOnLoad]
    public static class AutoHideController
    {
        // 毎フレームの全Canvas走査を避けるための監視間隔
        const double UpdateIntervalSeconds = 0.25;

        static readonly HashSet<Canvas> hiddenCanvases = new();
        static double lastUpdateTime;

        /// <summary> エディタの更新イベントへ登録する </summary>
        static AutoHideController()
        {
            EditorApplication.update += Update;
        }

        /// <summary> 一定間隔でカーソル位置を調べ、Canvasの表示・非表示を切り替える </summary>
        static void Update()
        {
            if (EditorApplication.timeSinceStartup - lastUpdateTime < UpdateIntervalSeconds)
            {
                return;
            }
            lastUpdateTime = EditorApplication.timeSinceStartup;

            var settings = SmartUISelectionSettings.instance;
            if (!settings.autoHideEnabled)
            {
                ShowAll();
                return;
            }

            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null || sceneView.camera == null)
            {
                return;
            }

            var cameraPosition = sceneView.camera.transform.position;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.isRootCanvas)
                {
                    continue;
                }

                var shouldHide = DistanceToRect((RectTransform)canvas.transform, cameraPosition) < settings.autoHideDistance;
                if (shouldHide && hiddenCanvases.Add(canvas))
                {
                    SceneVisibilityManager.instance.Hide(canvas.gameObject, true);
                }
                else if (!shouldHide && hiddenCanvases.Remove(canvas))
                {
                    SceneVisibilityManager.instance.Show(canvas.gameObject, true);
                }
            }

            hiddenCanvases.RemoveWhere(canvas => canvas == null);
        }

        /// <summary> 非表示にしたCanvasをすべて元に戻す </summary>
        static void ShowAll()
        {
            if (hiddenCanvases.Count == 0)
            {
                return;
            }
            foreach (var canvas in hiddenCanvases.Where(canvas => canvas != null))
            {
                SceneVisibilityManager.instance.Show(canvas.gameObject, true);
            }
            hiddenCanvases.Clear();
        }

        /// <summary> ワールド座標からRectTransformの矩形までの距離を返す </summary>
        static float DistanceToRect(RectTransform rectTransform, Vector3 worldPosition)
        {
            var localPosition = rectTransform.InverseTransformPoint(worldPosition);
            var rect = rectTransform.rect;
            var clamped = new Vector3(
                Mathf.Clamp(localPosition.x, rect.xMin, rect.xMax),
                Mathf.Clamp(localPosition.y, rect.yMin, rect.yMax),
                0f);
            return Vector3.Distance(rectTransform.TransformPoint(clamped), worldPosition);
        }
    }
}
