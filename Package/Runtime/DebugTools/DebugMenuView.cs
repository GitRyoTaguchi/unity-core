#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// 実機用デバッグメニュー。画面左上のダブルタップで開閉する。
    /// プレハブ・アセット参照を持たず全UIをコードで構築するため、リリースビルドへの混入物がない。
    /// 表示内容はDebugOptionRegistry.Allから生成するので、オプション追加時にこのクラスの修正は不要。
    /// </summary>
    public class DebugMenuView : MonoBehaviour
    {
        // ダブルタップと判定する間隔(秒)
        private const float DoubleTapInterval = 0.5f;

        // 左上タップ領域の画面比
        private const float TapAreaScreenRate = 0.15f;

        // ゲームUIより確実に手前へ出すための描画順
        private const int CanvasSortingOrder = 32000;

        // UIレイアウトの基準解像度
        private static readonly Vector2 ReferenceResolution = new Vector2(1280f, 720f);

        // 日本語をOSフォントフォールバックで表示するためLegacy Textを使う
        private Font font = null;

        // メニュー本体の表示ルート
        private GameObject menuRoot = null;

        // オプション行の表示更新用(行indexはDebugOptionRegistry.Allと対応)
        private Text[] optionRowTexts = null;

        // 前回コーナーをタップした時刻(realtime)
        private float lastTapTime = float.MinValue;

        /// <summary> デバッグメニューのUIを構築する </summary>
        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvas = CreateCanvas();
            CreateCornerTapArea(canvas.transform);
            menuRoot = CreateMenu(canvas.transform);
            menuRoot.SetActive(false);
        }

        /// <summary> メニュー専用のCanvasを生成する </summary>
        private GameObject CreateCanvas()
        {
            var canvasObject = CreateUIObject("Canvas", transform);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            // 実機の解像度差を吸収するため基準解像度でスケールする
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();
            return canvasObject;
        }

        /// <summary> 左上の透明タップ領域を生成する </summary>
        private void CreateCornerTapArea(Transform canvasTransform)
        {
            var tapArea = CreateUIObject("CornerTapArea", canvasTransform);
            var rect = (RectTransform)tapArea.transform;
            rect.anchorMin = new Vector2(0f, 1f - TapAreaScreenRate);
            rect.anchorMax = new Vector2(TapAreaScreenRate, 1f);
            rect.sizeDelta = Vector2.zero;

            // 透明だがタップは受け取る
            var image = tapArea.AddComponent<Image>();
            image.color = Color.clear;

            var button = tapArea.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OnTapCorner);
        }

        /// <summary> コーナータップ。短時間に2回でメニューを開閉する </summary>
        private void OnTapCorner()
        {
            float now = Time.realtimeSinceStartup;
            if (now - lastTapTime <= DoubleTapInterval)
            {
                // 3回目の連打で再度開閉しないように計測をリセットする
                lastTapTime = float.MinValue;
                ToggleMenu();
                return;
            }
            lastTapTime = now;
        }

        /// <summary> メニューの表示/非表示を切り替える </summary>
        private void ToggleMenu()
        {
            bool isOpen = !menuRoot.activeSelf;
            if (isOpen)
            {
                RefreshOptionRows();
            }
            menuRoot.SetActive(isOpen);
        }

        /// <summary> メニュー本体(ブロッカー+ウィンドウ+オプション行)を生成する </summary>
        private GameObject CreateMenu(Transform canvasTransform)
        {
            var root = CreateUIObject("MenuRoot", canvasTransform);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.sizeDelta = Vector2.zero;

            // 背面UIへのタップを遮断する半透明ブロッカー
            var blocker = CreateUIObject("Blocker", root.transform);
            var blockerRect = (RectTransform)blocker.transform;
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.sizeDelta = Vector2.zero;
            blocker.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

            var window = CreateUIObject("Window", blocker.transform);
            var windowRect = (RectTransform)window.transform;
            windowRect.sizeDelta = new Vector2(640f, 520f);
            window.AddComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 0.95f);

            var title = CreateText("Title", window.transform, "デバッグオプション", 28, TextAnchor.MiddleCenter);
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(0f, 56f);
            titleRect.anchoredPosition = new Vector2(0f, -8f);

            CreateOptionRows(window.transform);
            CreateCloseButton(window.transform);

            return root;
        }

        /// <summary> DebugOptionRegistry.Allからオプション行を生成する </summary>
        private void CreateOptionRows(Transform windowTransform)
        {
            var rowRoot = CreateUIObject("OptionRows", windowTransform);
            var rowRootRect = (RectTransform)rowRoot.transform;
            rowRootRect.anchorMin = new Vector2(0.5f, 1f);
            rowRootRect.anchorMax = new Vector2(0.5f, 1f);
            rowRootRect.pivot = new Vector2(0.5f, 1f);
            rowRootRect.sizeDelta = new Vector2(580f, 360f);
            rowRootRect.anchoredPosition = new Vector2(0f, -72f);

            var layout = rowRoot.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var options = DebugOptionRegistry.All;
            optionRowTexts = new Text[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                optionRowTexts[i] = CreateOptionRow(rowRoot.transform, i);
            }
        }

        /// <summary> オプション1件分の行(Button+Text)を生成する </summary>
        private Text CreateOptionRow(Transform parent, int optionIndex)
        {
            var option = DebugOptionRegistry.All[optionIndex];

            var row = CreateUIObject("OptionRow_" + option.Label, parent);
            ((RectTransform)row.transform).sizeDelta = new Vector2(0f, 72f);
            row.AddComponent<LayoutElement>().preferredHeight = 72f;

            var rowImage = row.AddComponent<Image>();
            rowImage.color = new Color(0.28f, 0.28f, 0.36f, 1f);

            var button = row.AddComponent<Button>();
            button.targetGraphic = rowImage;

            var text = CreateText("Label", row.transform, BuildRowLabel(option), 22, TextAnchor.MiddleLeft);
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 4f);
            textRect.offsetMax = new Vector2(-16f, -4f);

            button.onClick.AddListener(() =>
            {
                option.Enabled = !option.Enabled;
                text.text = BuildRowLabel(option);
            });

            return text;
        }

        /// <summary> チェック状態+名前+説明の行表示テキストを組み立てる </summary>
        private string BuildRowLabel(DebugBoolOption option)
        {
            string check = option.Enabled ? "[✓]" : "[　]";
            return $"{check} {option.Label}\n<size=16><color=#aaaaaa>{option.Description}</color></size>";
        }

        /// <summary> EditorWindow側での変更を反映するため、開くたびに全行の表示を更新する </summary>
        private void RefreshOptionRows()
        {
            for (int i = 0; i < optionRowTexts.Length; i++)
            {
                optionRowTexts[i].text = BuildRowLabel(DebugOptionRegistry.All[i]);
            }
        }

        /// <summary> ウィンドウを閉じるボタンを生成する </summary>
        private void CreateCloseButton(Transform windowTransform)
        {
            var close = CreateUIObject("CloseButton", windowTransform);
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = new Vector2(0.5f, 0f);
            closeRect.anchorMax = new Vector2(0.5f, 0f);
            closeRect.pivot = new Vector2(0.5f, 0f);
            closeRect.sizeDelta = new Vector2(220f, 56f);
            closeRect.anchoredPosition = new Vector2(0f, 16f);

            var closeImage = close.AddComponent<Image>();
            closeImage.color = new Color(0.5f, 0.48f, 0.42f, 1f);

            var button = close.AddComponent<Button>();
            button.targetGraphic = closeImage;
            button.onClick.AddListener(() => menuRoot.SetActive(false));

            var text = CreateText("Label", close.transform, "閉じる", 22, TextAnchor.MiddleCenter);
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
        }

        /// <summary> RectTransform付きのUIオブジェクトを生成する </summary>
        private GameObject CreateUIObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = LayerMask.NameToLayer("UI");
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        /// <summary> Legacy Textを生成する </summary>
        private Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment)
        {
            var textObject = CreateUIObject(name, parent);
            var text = textObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }
    }
}
#endif
