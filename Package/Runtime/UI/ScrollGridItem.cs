using UnityEngine;

namespace UnityCore.UI
{
    /// <summary> ScrollGridで使い回されるアイテムの基底。ScrollGridがデータ型を知らずに扱うための層 </summary>
    public abstract class ScrollGridItem : MonoBehaviour
    {
        // 現在担当しているデータのindex。未使用時は-1
        private int index = -1;
        public int Index => index;

        private RectTransform cachedRectTransform = null;
        public RectTransform RectTransform
        {
            get
            {
                if (cachedRectTransform == null)
                {
                    cachedRectTransform = (RectTransform)transform;
                }
                return cachedRectTransform;
            }
        }

        /// <summary> ScrollGridから担当indexとViewデータを割り当てる </summary>
        public void SetViewData(int index, object viewData)
        {
            this.index = index;
            OnSetViewData(viewData);
        }

        /// <summary> 割り当てられたViewデータを表示へ反映する </summary>
        protected abstract void OnSetViewData(object viewData);
    }

    /// <summary> ScrollGridのアイテム。TDataに画面ごとのViewデータクラスを指定して継承する </summary>
    public abstract class ScrollGridItem<TData> : ScrollGridItem
    {
        /// <summary> 型付きのビューデータへ変換して設定する </summary>
        protected sealed override void OnSetViewData(object viewData)
        {
            SetView((TData)viewData);
        }

        /// <summary> Viewデータを表示へ反映する </summary>
        protected abstract void SetView(TData viewData);
    }
}
