using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.UI
{
    /// <summary> アイテムを並べる方向 </summary>
    public enum ScrollGridDirection
    {
        Vertical,
        Horizontal,
    }

    /// <summary> 表示領域ぶんのアイテムだけを生成し、スクロールで見切れたものを使い回すGrid表示 </summary>
    public class ScrollGrid : ScrollRect
    {
        // 使い回す元プレハブ。セルサイズもこのRectサイズから取得する
        [SerializeField] private ScrollGridItem itemPrefab = null;

        // スクロール方向。ScrollRectのhorizontal/verticalはこの値で上書きする
        [SerializeField] private ScrollGridDirection direction = ScrollGridDirection.Vertical;

        // セル間の隙間
        [SerializeField] private Vector2 spacing = Vector2.zero;

        // content内側の余白
        [SerializeField] private RectOffset padding = new RectOffset();

        // 可視範囲の前後に余分に確保しておくライン数
        [SerializeField] private int bufferLineCount = 1;

        // 表示中のindex→実体
        private Dictionary<int, ScrollGridItem> activeItems = new Dictionary<int, ScrollGridItem>();

        // 待機中の実体
        private Stack<ScrollGridItem> pool = new Stack<ScrollGridItem>();

        // 回収対象indexの一時バッファ。毎フレームのGC Allocを避けるため使い回す
        private List<int> recycleIndices = new List<int>();

        // 表示対象のViewデータ一覧。要素の型はItem側のジェネリック層で復元する
        private IList viewDataList = null;
        public int ItemCount => viewDataList != null ? viewDataList.Count : 0;

        // itemPrefabのRectサイズから取得したセルサイズ
        private Vector2 cellSize = Vector2.zero;

        // viewportサイズから算出した交差軸の並び数(Vertical時は列数)
        private int crossAxisCount = 1;

        // スクロール検知用の前フレーム位置
        private Vector2 lastContentPosition = Vector2.zero;

        private bool IsVertical => direction == ScrollGridDirection.Vertical;

        // 1ライン分の送り量(スクロール方向のセルサイズ+隙間)
        private float LineStride => IsVertical ? cellSize.y + spacing.y : cellSize.x + spacing.x;

        // 交差軸1つ分の送り量
        private float CrossStride => IsVertical ? cellSize.x + spacing.x : cellSize.y + spacing.y;

        private float PaddingMainStart => IsVertical ? padding.top : padding.left;
        private float PaddingMainEnd => IsVertical ? padding.bottom : padding.right;
        private float PaddingCrossStart => IsVertical ? padding.left : padding.top;
        private float PaddingCrossEnd => IsVertical ? padding.right : padding.bottom;

        private float ViewportMainSize => IsVertical ? GetViewportSize().y : GetViewportSize().x;
        private float ViewportCrossSize => IsVertical ? GetViewportSize().x : GetViewportSize().y;

        /// <summary> 有効化時にレイアウトを再構築する </summary>
        protected override void OnEnable()
        {
            base.OnEnable();

            ApplyDirection();
            EnsureContentLayout();
            RebuildContent();
            UpdateVisibleItems();
        }

        /// <summary> スクロール位置に応じて表示アイテムを更新する </summary>
        protected override void LateUpdate()
        {
            base.LateUpdate();

            if (content == null || content.anchoredPosition == lastContentPosition)
            {
                return;
            }

            lastContentPosition = content.anchoredPosition;
            UpdateVisibleItems();
        }

        /// <summary> サイズが変わったときにレイアウトを再構築する </summary>
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();

            // Awake前にも呼ばれるためガードする
            if (!isActiveAndEnabled || content == null || itemPrefab == null)
            {
                return;
            }

            int previousCrossAxisCount = crossAxisCount;
            RebuildContent();
            if (previousCrossAxisCount != crossAxisCount)
            {
                // 列数が変わるとindexごとの座標が全て変わるため作り直す
                ClearItems();
            }
            UpdateVisibleItems();
        }

#if UNITY_EDITOR
        /// <summary> インスペクター変更時にレイアウトを再構築する </summary>
        protected override void OnValidate()
        {
            base.OnValidate();

            bufferLineCount = Mathf.Max(0, bufferLineCount);
            ApplyDirection();

            if (content != null && content.GetComponent<LayoutGroup>() != null)
            {
                Logger.LogWarning($"{name} : ScrollGridのcontentにLayoutGroupが付いているとサイズ計算が壊れるため外してください");
            }
            if (content != null && content.GetComponent<ContentSizeFitter>() != null)
            {
                Logger.LogWarning($"{name} : ScrollGridのcontentにContentSizeFitterが付いているとサイズ計算が壊れるため外してください");
            }
            if (itemPrefab != null && itemPrefab.RectTransform.anchorMin != itemPrefab.RectTransform.anchorMax)
            {
                Logger.LogWarning($"{name} : ScrollGridのitemPrefabのアンカーがstretchだとセルサイズが確定しないため固定アンカーにしてください");
            }
        }
#endif

        /// <summary> 表示するViewデータ一覧(List・配列など)を設定し、レイアウトとアイテム配置を作り直す </summary>
        public void SetItems(IList viewDataList)
        {
            this.viewDataList = viewDataList;

            ApplyDirection();
            EnsureContentLayout();
            RebuildContent();
            ClearItems();
            UpdateVisibleItems();
        }

        /// <summary> 表示中アイテムのViewデータを再反映する。件数が変わらない更新に使う </summary>
        public void RefreshAllItems()
        {
            if (viewDataList == null)
            {
                return;
            }

            foreach (var pair in activeItems)
            {
                pair.Value.SetViewData(pair.Key, viewDataList[pair.Key]);
            }
        }

        /// <summary> 指定indexのアイテムだけ再反映する。画面外なら何もしない </summary>
        public void RefreshItem(int index)
        {
            if (viewDataList == null || !activeItems.TryGetValue(index, out var item))
            {
                return;
            }

            item.SetViewData(index, viewDataList[index]);
        }

        /// <summary> 指定indexが可視範囲の先頭に来る位置へスクロールする </summary>
        public void ScrollToIndex(int index)
        {
            if (content == null || ItemCount == 0 || LineStride <= 0f)
            {
                return;
            }

            index = Mathf.Clamp(index, 0, ItemCount - 1);
            float offset = PaddingMainStart + (index / crossAxisCount) * LineStride;
            float contentMainSize = IsVertical ? content.sizeDelta.y : content.sizeDelta.x;
            offset = Mathf.Clamp(offset, 0f, Mathf.Max(0f, contentMainSize - ViewportMainSize));

            var position = content.anchoredPosition;
            if (IsVertical)
            {
                position.y = offset;
            }
            else
            {
                position.x = -offset;
            }
            content.anchoredPosition = position;

            // 慣性が残っていると直後に位置が動くため止める
            velocity = Vector2.zero;
            lastContentPosition = position;
            UpdateVisibleItems();
        }

        /// <summary> 表示中アイテムをすべて回収して空にする </summary>
        public void ClearItems()
        {
            foreach (var item in activeItems.Values)
            {
                ReturnItem(item);
            }
            activeItems.Clear();
        }

        /// <summary> 指定indexが表示中ならその実体を返す。非表示ならnull </summary>
        public ScrollGridItem GetActiveItem(int index)
        {
            activeItems.TryGetValue(index, out var item);
            return item;
        }

        /// <summary> directionからScrollRectのhorizontal/verticalを揃える。両方有効だと交差軸にも弾性が掛かり配置が崩れるため </summary>
        private void ApplyDirection()
        {
            vertical = IsVertical;
            horizontal = !IsVertical;
        }

        /// <summary> content左上からの距離だけで座標計算できるよう、anchor/pivotを左上に固定する </summary>
        private void EnsureContentLayout()
        {
            if (content == null)
            {
                return;
            }

            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 1f);
        }

        /// <summary> セルサイズと交差軸数からcontentのサイズを算出して適用し、表示アイテムを作り直す </summary>
        private void RebuildContent()
        {
            if (content == null || itemPrefab == null)
            {
                return;
            }

            cellSize = itemPrefab.RectTransform.rect.size;
            crossAxisCount = CalculateCrossAxisCount();

            float cellMainSize = IsVertical ? cellSize.y : cellSize.x;
            float cellCrossSize = IsVertical ? cellSize.x : cellSize.y;
            float spacingMainSize = LineStride - cellMainSize;
            float spacingCrossSize = CrossStride - cellCrossSize;

            int lineCount = (ItemCount + crossAxisCount - 1) / crossAxisCount;
            float mainSize = PaddingMainStart + PaddingMainEnd + lineCount * cellMainSize + Mathf.Max(0, lineCount - 1) * spacingMainSize;
            float crossSize = PaddingCrossStart + PaddingCrossEnd + crossAxisCount * cellCrossSize + (crossAxisCount - 1) * spacingCrossSize;

            // アイテムが少ないときに交差軸側がviewportより小さくならないようにする
            crossSize = Mathf.Max(crossSize, ViewportCrossSize);

            content.sizeDelta = IsVertical ? new Vector2(crossSize, mainSize) : new Vector2(mainSize, crossSize);
        }

        /// <summary> viewportの交差軸方向に並べられるアイテム数を返す </summary>
        private int CalculateCrossAxisCount()
        {
            if (CrossStride <= 0f)
            {
                return 1;
            }

            float available = ViewportCrossSize - PaddingCrossStart - PaddingCrossEnd + (IsVertical ? spacing.x : spacing.y);
            return Mathf.Max(1, Mathf.FloorToInt(available / CrossStride));
        }

        /// <summary> 現在のスクロール位置から可視index範囲を求め、範囲外を回収して範囲内を割り当てる </summary>
        private void UpdateVisibleItems()
        {
            if (content == null || itemPrefab == null || viewDataList == null)
            {
                return;
            }

            if (!CalculateVisibleRange(out int firstIndex, out int lastIndex))
            {
                ClearItems();
                return;
            }

            recycleIndices.Clear();
            foreach (int index in activeItems.Keys)
            {
                if (index < firstIndex || index > lastIndex || index >= ItemCount)
                {
                    recycleIndices.Add(index);
                }
            }
            foreach (int index in recycleIndices)
            {
                ReturnItem(activeItems[index]);
                activeItems.Remove(index);
            }

            for (int index = firstIndex; index <= lastIndex; index++)
            {
                // 割り当て済みのアイテムは位置もデータも変わらないため触らない。内容の更新はRefreshItem/RefreshAllItemsで行う
                if (activeItems.ContainsKey(index))
                {
                    continue;
                }

                var item = RentItem();
                activeItems.Add(index, item);
                ApplyItemLayout(item, index);
                item.SetViewData(index, viewDataList[index]);
            }
        }

        /// <summary> バッファを含めた可視index範囲を返す。表示対象が無い場合はfalse </summary>
        private bool CalculateVisibleRange(out int firstIndex, out int lastIndex)
        {
            firstIndex = 0;
            lastIndex = -1;

            if (ItemCount == 0 || LineStride <= 0f)
            {
                return false;
            }

            // pivot左上基準なので、Verticalは+y方向、Horizontalは-x方向が進行方向になる
            float scrollOffset = IsVertical ? content.anchoredPosition.y : -content.anchoredPosition.x;
            int firstLine = Mathf.FloorToInt((scrollOffset - PaddingMainStart) / LineStride) - bufferLineCount;
            int lastLine = Mathf.FloorToInt((scrollOffset + ViewportMainSize - PaddingMainStart) / LineStride) + bufferLineCount;

            firstIndex = Mathf.Clamp(firstLine * crossAxisCount, 0, ItemCount - 1);
            lastIndex = Mathf.Clamp((lastLine + 1) * crossAxisCount - 1, 0, ItemCount - 1);
            return true;
        }

        /// <summary> indexに対応するcontent上の位置とサイズを適用する </summary>
        private void ApplyItemLayout(ScrollGridItem item, int index)
        {
            int line = index / crossAxisCount;
            int cross = index % crossAxisCount;

            var rectTransform = item.RectTransform;
            rectTransform.sizeDelta = cellSize;
            rectTransform.anchoredPosition = IsVertical
                ? new Vector2(padding.left + cross * CrossStride, -(padding.top + line * LineStride))
                : new Vector2(padding.left + line * LineStride, -(padding.top + cross * CrossStride));
        }

        /// <summary> プールからアイテムを取り出す。空なら新規生成する </summary>
        private ScrollGridItem RentItem()
        {
            var item = pool.Count > 0 ? pool.Pop() : CreateItem();
            item.gameObject.SetActive(true);
            return item;
        }

        /// <summary> アイテムのPrefabを生成する </summary>
        private ScrollGridItem CreateItem()
        {
            var item = Instantiate(itemPrefab, content);
            var rectTransform = item.RectTransform;
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(0f, 1f);
            rectTransform.pivot = new Vector2(0f, 1f);
            return item;
        }

        /// <summary> アイテムを非表示にしてプールへ返却する </summary>
        private void ReturnItem(ScrollGridItem item)
        {
            item.gameObject.SetActive(false);
            pool.Push(item);
        }

        /// <summary> viewportのサイズを返す。未設定時、ScrollRectは自身をviewportとして扱うためそれに合わせる </summary>
        private Vector2 GetViewportSize()
        {
            return viewport != null ? viewport.rect.size : ((RectTransform)transform).rect.size;
        }
    }
}
