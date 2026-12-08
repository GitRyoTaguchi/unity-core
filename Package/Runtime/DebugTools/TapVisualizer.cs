#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// 実行中の画面上でタップ/クリック可能なSelectableを枠で可視化するデバッグ機能。
    /// DebugOptionRegistry.TapVisualizerのON/OFFに追従し、対象の動的増減も一定間隔で拾い直す。
    /// 枠はraycastTarget=falseで実UIのタップを一切奪わない。
    /// </summary>
    public class TapVisualizer : MonoBehaviour
    {
        // ゲームUIより手前・DebugMenu(32000)より奥へ出すための描画順
        private const int CanvasSortingOrder = 31000;

        // 対象の再スキャン間隔(秒)。動的増減の追従とコストの折り合い
        private const float RescanInterval = 0.15f;

        // 枠線の太さ(px, 基準解像度)
        private const float FrameLineWidth = 3f;

        // 枠の色
        private static readonly Color FrameColor = new Color(0f, 1f, 1f, 0.9f);

        // UIレイアウトの基準解像度(DebugMenuViewと揃える)
        private static readonly Vector2 ReferenceResolution = new Vector2(1280f, 720f);

        // オーバーレイCanvas直下の全画面矩形。座標変換の基準
        private RectTransform overlayContentRect = null;

        // 枠オブジェクトのプール
        private readonly List<Highlight> pool = new List<Highlight>();

        // AllSelectablesNoAlloc用の再利用バッファ
        private Selectable[] selectableBuffer = new Selectable[64];

        // GetWorldCorners用の再利用バッファ
        private readonly Vector3[] worldCorners = new Vector3[4];

        // 配下Graphic探索用の再利用バッファ
        private readonly List<Graphic> graphicBuffer = new List<Graphic>();

        // 再スキャン計測(timeScale非依存)
        private float rescanTimer = 0f;

        /// <summary> 可視化用のUIを生成する </summary>
        private void Awake()
        {
            CreateOverlayCanvas();
        }

        /// <summary> タップ中の位置とタップ対象のUIを可視化する </summary>
        private void Update()
        {
            // 倍速などのtimeScale変更に影響されないようunscaledで計測する
            rescanTimer += Time.unscaledDeltaTime;
            if (rescanTimer < RescanInterval)
            {
                return;
            }
            rescanTimer = 0f;
            Refresh();
        }

        /// <summary> 枠描画専用のオーバーレイCanvasを生成する。入力は拾わないためGraphicRaycasterは付けない </summary>
        private void CreateOverlayCanvas()
        {
            var canvasObject = new GameObject("TapVisualizerCanvas", typeof(RectTransform));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            overlayContentRect = (RectTransform)canvasObject.transform;
        }

        /// <summary> タップ可能なSelectableを列挙し、枠の配置と余りの休止をまとめて行う </summary>
        private void Refresh()
        {
            if (!DebugOptionRegistry.TapVisualizer.Enabled)
            {
                HideAll();
                return;
            }

            int count = CollectSelectables();
            int activeCount = 0;
            for (int i = 0; i < count; i++)
            {
                var selectable = selectableBuffer[i];
                if (!IsTappable(selectable))
                {
                    continue;
                }

                var graphic = GetRaycastGraphic(selectable);
                var srcCanvas = graphic.canvas;
                var srcCamera = srcCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : srcCanvas.worldCamera;
                if (!TryComputeOverlayRect((RectTransform)selectable.transform, srcCamera, out Vector2 center, out Vector2 size))
                {
                    continue;
                }

                var highlight = GetOrCreateHighlight(activeCount);
                ApplyHighlight(highlight, center, size);
                activeCount++;
            }

            // 使わなかった枠を休止する
            for (int i = activeCount; i < pool.Count; i++)
            {
                pool[i].Root.gameObject.SetActive(false);
            }
        }

        /// <summary> 可視化用の表示をすべて隠す </summary>
        private void HideAll()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                pool[i].Root.gameObject.SetActive(false);
            }
        }

        /// <summary> allSelectableCountを見てバッファを拡張し、無確保版で有効なSelectableを書き出す </summary>
        private int CollectSelectables()
        {
            int total = Selectable.allSelectableCount;
            if (selectableBuffer.Length < total)
            {
                selectableBuffer = new Selectable[Mathf.NextPowerOfTwo(total)];
            }
            return Selectable.AllSelectablesNoAlloc(selectableBuffer);
        }

        /// <summary> 実際にタップを受け付ける状態かを判定する </summary>
        private bool IsTappable(Selectable selectable)
        {
            if (selectable == null || !selectable.gameObject.activeInHierarchy)
            {
                return false;
            }

            // interactableフラグと親CanvasGroupの伝播を両方考慮した公式判定
            if (!selectable.IsInteractable())
            {
                return false;
            }

            if (GetRaycastGraphic(selectable) == null)
            {
                return false;
            }

            // blocksRaycasts=falseの親があればタップを受けない(IsInteractableはこれを見ない)
            var group = selectable.GetComponentInParent<CanvasGroup>();
            while (group != null)
            {
                if (!group.blocksRaycasts)
                {
                    return false;
                }
                if (group.ignoreParentGroups)
                {
                    break;
                }
                var parent = group.transform.parent;
                group = parent != null ? parent.GetComponentInParent<CanvasGroup>() : null;
            }

            return true;
        }

        /// <summary>
        /// 実際にレイキャストを受けるGraphicを取得する。
        /// targetGraphicがraycastを受けない構成(別の子Graphicでタップを受けるボタン)にも対応するため配下も探す。
        /// </summary>
        private Graphic GetRaycastGraphic(Selectable selectable)
        {
            var target = selectable.targetGraphic;
            if (IsRaycastReceivable(target))
            {
                return target;
            }

            selectable.GetComponentsInChildren(false, graphicBuffer);
            for (int i = 0; i < graphicBuffer.Count; i++)
            {
                if (IsRaycastReceivable(graphicBuffer[i]))
                {
                    return graphicBuffer[i];
                }
            }
            return null;
        }

        /// <summary> レイキャストを受け取れるGraphicか判定する </summary>
        private bool IsRaycastReceivable(Graphic graphic)
        {
            return graphic != null && graphic.enabled && graphic.raycastTarget && graphic.canvas != null;
        }

        /// <summary> RectTransformのワールドコーナーをオーバーレイ上の矩形へ変換する。画面外はfalse </summary>
        private bool TryComputeOverlayRect(RectTransform rect, Camera srcCamera, out Vector2 center, out Vector2 size)
        {
            center = Vector2.zero;
            size = Vector2.zero;

            rect.GetWorldCorners(worldCorners);
            var screenMin = new Vector2(float.MaxValue, float.MaxValue);
            var screenMax = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(srcCamera, worldCorners[i]);
                screenMin = Vector2.Min(screenMin, screenPoint);
                screenMax = Vector2.Max(screenMax, screenPoint);
            }

            // 画面外は描画しない
            if (screenMax.x < 0f || screenMin.x > Screen.width || screenMax.y < 0f || screenMin.y > Screen.height)
            {
                return false;
            }

            // オーバーレイもScreenSpaceOverlayなのでカメラはnull
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayContentRect, screenMin, null, out Vector2 localMin);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayContentRect, screenMax, null, out Vector2 localMax);

            size = localMax - localMin;
            center = (localMin + localMax) * 0.5f;
            return true;
        }

        /// <summary> プールから枠を取得する。足りなければ生成して末尾に追加する </summary>
        private Highlight GetOrCreateHighlight(int index)
        {
            if (index < pool.Count)
            {
                var existing = pool[index];
                existing.Root.gameObject.SetActive(true);
                return existing;
            }

            var highlight = CreateHighlight();
            pool.Add(highlight);
            return highlight;
        }

        /// <summary> 枠ルート+4辺のImageを生成する </summary>
        private Highlight CreateHighlight()
        {
            var root = CreateUIObject("Highlight", overlayContentRect);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);

            // 4辺はアンカーで端に張り付け、枠ルートのサイズ更新だけで追従させる
            CreateEdge(rootRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, FrameLineWidth));
            CreateEdge(rootRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, FrameLineWidth));
            CreateEdge(rootRect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(FrameLineWidth, 0f));
            CreateEdge(rootRect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(FrameLineWidth, 0f));

            return new Highlight { Root = rootRect };
        }

        /// <summary> 枠の1辺を生成する。sizeDeltaで太さ方向のみ厚みを持たせる </summary>
        private void CreateEdge(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 sizeDelta)
        {
            var edge = CreateUIObject("Edge", parent);
            var edgeRect = (RectTransform)edge.transform;
            edgeRect.anchorMin = anchorMin;
            edgeRect.anchorMax = anchorMax;
            edgeRect.pivot = new Vector2(0.5f, 0.5f);
            edgeRect.sizeDelta = sizeDelta;
            edgeRect.anchoredPosition = Vector2.zero;

            var image = edge.AddComponent<Image>();
            image.color = FrameColor;
            // 実UIのタップを奪わないため必須
            image.raycastTarget = false;
        }

        /// <summary> ハイライト枠を指定の中心・サイズに配置して表示する </summary>
        private void ApplyHighlight(Highlight highlight, Vector2 center, Vector2 size)
        {
            highlight.Root.sizeDelta = size;
            highlight.Root.anchoredPosition = center;
        }

        /// <summary> RectTransformを持つ空のUIオブジェクトを生成する </summary>
        private GameObject CreateUIObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = LayerMask.NameToLayer("UI");
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        /// <summary> 枠1件分。ルートのサイズと位置だけ更新して使い回す </summary>
        private sealed class Highlight
        {
            public RectTransform Root;
        }
    }
}
#endif
