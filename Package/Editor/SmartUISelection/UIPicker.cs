using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> クリック位置にあるUI要素を取得するピッカー </summary>
    public static class UIPicker
    {
        // 同一平面上のUIをレイ距離で同グループとして扱うための量子化単位
        const float DistanceQuantize = 0.001f;

        /// <summary>
        /// GUI座標に対してヒットしたUI要素を、SceneView上の見た目の手前から順に返す。
        /// </summary>
        public static List<GameObject> Pick(Vector2 guiPosition)
        {
            var settings = SmartUISelectionSettings.instance;
            var ray = HandleUtility.GUIPointToWorldRay(guiPosition);
            var candidates = new List<(GameObject gameObject, float rayDistance, int sortingLayerValue, int sortingOrder, int depth)>();

            // FindObjectsByTypeはPrefab編集中のステージを含まないため、現在のステージから直接取得する
            foreach (var graphic in StageUtility.GetCurrentStageHandle().FindComponentsOfType<Graphic>())
            {
                if (!graphic.isActiveAndEnabled)
                {
                    continue;
                }

                var canvas = graphic.canvas;
                if (canvas == null || !canvas.isActiveAndEnabled)
                {
                    continue;
                }

                if (SceneVisibilityManager.instance.IsHidden(graphic.gameObject))
                {
                    continue;
                }

                if (IsInvisible(graphic) || ExclusionFilter.IsExcluded(graphic))
                {
                    continue;
                }

                // SceneView上ではOverlay Canvasもワールド平面として描画されるため、
                // RenderModeによらずレイと矩形平面の交差で統一的に判定する
                var rectTransform = graphic.rectTransform;
                var plane = new Plane(rectTransform.forward, rectTransform.position);
                if (!plane.Raycast(ray, out var rayDistance))
                {
                    continue;
                }

                var localPoint = (Vector2)rectTransform.InverseTransformPoint(ray.GetPoint(rayDistance));
                if (!rectTransform.rect.Contains(localPoint))
                {
                    continue;
                }

                if (settings.spriteAlphaHitTestEnabled && graphic is Image image &&
                    !SpriteAlphaHitTester.IsOpaqueAt(image, localPoint, settings.alphaThreshold))
                {
                    continue;
                }

                var sortingLayerValue = SortingLayer.GetLayerValueFromID(canvas.sortingLayerID);
                candidates.Add((graphic.gameObject, rayDistance, sortingLayerValue, canvas.sortingOrder, graphic.depth));
            }

            // カメラに近い平面が最優先、同一平面内は描画順(後に描かれたもの)が手前
            return candidates
                .OrderBy(candidate => Mathf.RoundToInt(candidate.rayDistance / DistanceQuantize))
                .ThenByDescending(candidate => candidate.sortingLayerValue)
                .ThenByDescending(candidate => candidate.sortingOrder)
                .ThenByDescending(candidate => candidate.depth)
                .Select(candidate => candidate.gameObject)
                .ToList();
        }

        /// <summary> 透明で見えないGraphicか判定する </summary>
        static bool IsInvisible(Graphic graphic)
        {
            if (graphic.color.a <= 0f)
            {
                return true;
            }

            // CanvasGroupの累積アルファが0なら描画されていない
            var accumulatedAlpha = 1f;
            foreach (var group in graphic.GetComponentsInParent<CanvasGroup>())
            {
                accumulatedAlpha *= group.alpha;
                if (group.ignoreParentGroups)
                {
                    break;
                }
            }
            return accumulatedAlpha <= 0f;
        }
    }
}
