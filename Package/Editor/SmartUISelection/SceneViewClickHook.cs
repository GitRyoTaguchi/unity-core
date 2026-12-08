using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> Sceneビューのクリックを横取りしてスマートなUI選択を行うフック </summary>
    [InitializeOnLoad]
    public static class SceneViewClickHook
    {
        // これを超えるドラッグは矩形選択・視点操作とみなしてクリック扱いしない
        const float ClickDragThresholdPixels = 6f;
        // 前回クリックとこの距離以内なら同一地点としてサイクル選択を進める
        const float SameSpotThresholdPixels = 4f;

        static Vector2 mouseDownPosition;
        static bool mouseDownValid;
        static Vector2 lastPickPosition = new(float.MinValue, float.MinValue);
        static List<GameObject> cycleCandidates = new();
        static int cycleIndex;
        static bool pushKeyHeld;

        /// <summary> Sceneビューの描画イベントへ登録する </summary>
        static SceneViewClickHook()
        {
            SceneView.duringSceneGui += OnSceneGui;
        }

        /// <summary> Sceneビュー上の入力イベントを処理する </summary>
        static void OnSceneGui(SceneView sceneView)
        {
            var currentEvent = Event.current;
            HandleKeyEvents(currentEvent);

            if (!IsSmartSelectionActive())
            {
                return;
            }

            switch (currentEvent.type)
            {
                case EventType.MouseDown:
                    OnMouseDown(currentEvent);
                    break;
                case EventType.MouseUp:
                    OnMouseUp(currentEvent);
                    break;
            }
        }

        /// <summary> マウス押下を処理する </summary>
        static void OnMouseDown(Event currentEvent)
        {
            mouseDownValid = currentEvent.button == 0 && !currentEvent.alt;
            mouseDownPosition = currentEvent.mousePosition;
        }

        /// <summary> マウス解放を処理し、クリックと判定できれば選択対象を決定する </summary>
        static void OnMouseUp(Event currentEvent)
        {
            if (!mouseDownValid || currentEvent.button != 0 || currentEvent.alt)
            {
                return;
            }
            mouseDownValid = false;

            // ギズモ操作中はハンドルがhotControlを保持しているため、ここで除外できる
            if (GUIUtility.hotControl != 0)
            {
                return;
            }

            if ((currentEvent.mousePosition - mouseDownPosition).magnitude > ClickDragThresholdPixels)
            {
                return;
            }

            var target = PickTarget(currentEvent.mousePosition);
            if (target == null)
            {
                // 何もヒットしない場合は標準処理(選択解除など)に委譲する
                return;
            }

            ApplySelection(target, currentEvent);
            currentEvent.Use();
        }

        /// <summary> クリック位置から選択対象を決める。候補がなければnull </summary>
        static GameObject PickTarget(Vector2 mousePosition)
        {
            var sameSpot = (mousePosition - lastPickPosition).magnitude < SameSpotThresholdPixels;
            if (!sameSpot || cycleCandidates.Count == 0)
            {
                cycleCandidates = BuildCandidates(mousePosition);
                cycleIndex = 0;
            }
            else
            {
                cycleIndex++;
            }
            lastPickPosition = mousePosition;

            if (cycleCandidates.Count == 0)
            {
                return null;
            }

            // 破棄済みオブジェクトが混ざったらサイクルを作り直す
            var target = cycleCandidates[cycleIndex % cycleCandidates.Count];
            if (target == null)
            {
                cycleCandidates = BuildCandidates(mousePosition);
                cycleIndex = 0;
                return cycleCandidates.Count > 0 ? cycleCandidates[0] : null;
            }
            return target;
        }

        /// <summary> クリック位置にある選択候補を列挙する </summary>
        static List<GameObject> BuildCandidates(Vector2 mousePosition)
        {
            var candidates = UIPicker.Pick(mousePosition);

            // サイクルの最後にUI背後のオブジェクトも含める
            if (SmartUISelectionSettings.instance.clickThroughEnabled)
            {
                var behindObject = ClickThroughPicker.Pick(mousePosition);
                if (behindObject != null && !candidates.Contains(behindObject))
                {
                    candidates.Add(behindObject);
                }
            }
            return candidates;
        }

        /// <summary> 対象を選択状態にする </summary>
        static void ApplySelection(GameObject target, Event currentEvent)
        {
            if (currentEvent.shift || currentEvent.control || currentEvent.command)
            {
                var objects = new List<Object>(Selection.objects);
                if (!objects.Remove(target))
                {
                    objects.Add(target);
                }
                Selection.objects = objects.ToArray();
            }
            else
            {
                Selection.activeGameObject = target;
            }
        }

        /// <summary> 選択切り替え用のキー入力を処理する </summary>
        static void HandleKeyEvents(Event currentEvent)
        {
            var settings = SmartUISelectionSettings.instance;
            if (currentEvent.type == EventType.KeyDown)
            {
                if (currentEvent.keyCode == KeyCode.Escape)
                {
                    ExclusionFilter.TemporarilyDisabled = true;
                }
                if (currentEvent.keyCode == settings.pushToUseKey)
                {
                    pushKeyHeld = true;
                }
            }
            else if (currentEvent.type == EventType.KeyUp)
            {
                if (currentEvent.keyCode == KeyCode.Escape)
                {
                    ExclusionFilter.TemporarilyDisabled = false;
                }
                if (currentEvent.keyCode == settings.pushToUseKey)
                {
                    pushKeyHeld = false;
                }
            }
        }

        /// <summary> スマート選択が有効な状態か判定する </summary>
        static bool IsSmartSelectionActive()
        {
            var settings = SmartUISelectionSettings.instance;
            if (!settings.enabled)
            {
                return false;
            }
            return settings.pushToUseMode switch
            {
                PushToUseMode.HoldToActivate => pushKeyHeld,
                PushToUseMode.HoldToDeactivate => !pushKeyHeld,
                _ => true,
            };
        }
    }
}
