#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// 実機用デバッグメニュー。画面左上のダブルタップで開閉する。
    /// フォルダをタップすると中身の画面へ切り替わる階層型で、上部の検索欄で全フォルダを横断して絞り込める。
    /// プレハブ・アセット参照を持たず全UIをコードで構築するため、リリースビルドへの混入物がない。
    /// 表示内容はDebugOptionRegistry.Rootから生成するので、オプション追加時にこのクラスの修正は不要。
    /// </summary>
    public class DebugMenuView : MonoBehaviour
    {
        // ダブルタップと判定する間隔(秒)
        private const float DoubleTapInterval = 0.5f;

        // 左上タップ領域の画面比
        private const float TapAreaScreenRate = 0.15f;

        // ゲームUIより確実に手前へ出すための描画順
        private const int CanvasSortingOrder = 32000;

        // ヘッダー(戻る・タイトル・閉じる)の高さ
        private const float HeaderHeight = 60f;

        // ヘッダー内の部品の高さ。ヘッダーの下に検索欄との間隔を残す
        private const float HeaderContentHeight = HeaderHeight - WindowPadding * 0.5f;

        // 検索欄の行の高さ
        private const float SearchRowHeight = 52f;

        // ウィンドウ内側の余白
        private const float WindowPadding = 16f;

        // ルートを表示しているときのタイトル
        private const string RootTitle = "デバッグオプション";

        // 基準解像度に対して画面の幅と高さのどちらを優先してスケールするか(0.5で均等)
        private const float CanvasMatchWidthOrHeight = 0.5f;

        // ヘッダーのタイトルの文字サイズ
        private const int TitleFontSize = 26;

        // ヘッダーの戻る・閉じるボタンの幅
        private const float HeaderButtonWidth = 140f;

        // ボタンと隣の部品との間隔
        private const float ButtonGap = 10f;

        // タイトルが戻る・閉じるボタンに重ならないよう、左右に空ける幅
        private const float TitleSideSpace = HeaderButtonWidth + ButtonGap;

        // 検索欄の右に空ける幅(「変更中のみ」ボタンの幅と間隔)
        private const float SearchInputRightSpace = ModifiedOnlyButtonWidth + ButtonGap;

        // 「変更中のみ」ボタンの幅
        private const float ModifiedOnlyButtonWidth = 170f;

        // 検索欄の行と一覧の間隔
        private const float SearchRowBottomMargin = 12f;

        // 一覧の行の外側の余白
        private const int ContentPadding = 8;

        // 一覧の行どうしの間隔
        private const float ContentSpacing = 8f;

        // スクロールの感度
        private const float ScrollSensitivity = 40f;

        // 背面のUIへのタップを遮断するブロッカーの色
        private static readonly Color BlockerColor = new Color(0f, 0f, 0f, 0.6f);

        // メニューウィンドウの色。背面のゲーム画面の文字が透けて読みにくくならないよう不透明にする
        private static readonly Color WindowColor = new Color(0.16f, 0.16f, 0.22f, 1f);

        // 一覧の背景色
        private static readonly Color ScrollAreaColor = new Color(0f, 0f, 0f, 0.2f);

        // UIレイアウトの基準解像度
        private static readonly Vector2 ReferenceResolution = new Vector2(1280f, 720f);

        // メニューウィンドウの大きさ(基準解像度)
        private static readonly Vector2 WindowSize = new Vector2(760f, 660f);

        // メニュー本体の表示ルート
        private GameObject menuRoot = null;

        // ヘッダーのタイトル(今いるフォルダのパス)
        private Text titleText = null;

        // ヘッダーの戻るボタン。戻り先が無いときは隠す
        private GameObject backButton = null;

        // 「変更中のみ」ボタンの背景。ON/OFFを色で示す
        private Image modifiedOnlyImage = null;

        // 行を並べるスクロールの中身
        private RectTransform contentRoot = null;

        // 行の生成
        private DebugMenuRowFactory rowFactory = null;

        // 表示中のツリー。登録内容が変わると作り直されるため、開くたびに最新か確認する
        private DebugOptionFolder shownRoot = null;

        // 今いるフォルダ
        private DebugOptionFolder currentFolder = null;

        // 選択肢画面を表示中のEnumオプション。表示していなければnull
        private IDebugEnumOption selectingEnum = null;

        // 検索欄の入力
        private string query = string.Empty;

        // 初期値から変わっている項目だけに絞るか
        private bool modifiedOnly = false;

        // 前回コーナーをタップした時刻(realtime)
        private float lastTapTime = float.MinValue;

        /// <summary> デバッグメニューのUIを構築する </summary>
        private void Awake()
        {
            var canvas = CreateCanvas();
            CreateCornerTapArea(canvas.transform);
            menuRoot = CreateMenu(canvas.transform);
            rowFactory = new DebugMenuRowFactory(contentRoot, OpenEnumChoices);
            menuRoot.SetActive(false);
        }

        /// <summary> メニュー専用のCanvasを生成する </summary>
        private GameObject CreateCanvas()
        {
            var canvasObject = DebugMenuUI.CreateObject("Canvas", transform);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;

            // 実機の解像度差を吸収するため基準解像度でスケールする
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = CanvasMatchWidthOrHeight;

            canvasObject.AddComponent<GraphicRaycaster>();
            return canvasObject;
        }

        /// <summary> 左上の透明タップ領域を生成する </summary>
        private void CreateCornerTapArea(Transform canvasTransform)
        {
            var tapArea = DebugMenuUI.CreateObject("CornerTapArea", canvasTransform);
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

        /// <summary> メニューの表示/非表示を切り替える。開くときはエディタWindow側での変更も反映して作り直す </summary>
        private void ToggleMenu()
        {
            bool isOpen = !menuRoot.activeSelf;
            if (isOpen)
            {
                var root = DebugOptionRegistry.Root;
                if (shownRoot != root)
                {
                    shownRoot = root;
                    currentFolder = root;
                    selectingEnum = null;
                }
                Rebuild();
            }
            menuRoot.SetActive(isOpen);
        }

        /// <summary> メニュー本体(ブロッカー+ウィンドウ+ヘッダー+検索欄+一覧)を生成する </summary>
        private GameObject CreateMenu(Transform canvasTransform)
        {
            var root = DebugMenuUI.CreateObject("MenuRoot", canvasTransform);
            DebugMenuUI.Stretch((RectTransform)root.transform, Vector2.zero, Vector2.zero);

            // 背面UIへのタップを遮断する半透明ブロッカー
            var blocker = DebugMenuUI.CreateObject("Blocker", root.transform);
            DebugMenuUI.Stretch((RectTransform)blocker.transform, Vector2.zero, Vector2.zero);
            blocker.AddComponent<Image>().color = BlockerColor;

            var window = DebugMenuUI.CreateObject("Window", blocker.transform);
            ((RectTransform)window.transform).sizeDelta = WindowSize;
            window.AddComponent<Image>().color = WindowColor;

            CreateHeader(window.transform);
            CreateSearchRow(window.transform);
            CreateScrollArea(window.transform);
            return root;
        }

        /// <summary> 戻るボタン・タイトル・閉じるボタンのヘッダーを生成する </summary>
        private void CreateHeader(Transform windowTransform)
        {
            var header = DebugMenuUI.CreateObject("Header", windowTransform);
            DebugMenuUI.StretchTop((RectTransform)header.transform, WindowPadding, HeaderContentHeight, WindowPadding, WindowPadding);

            var back = DebugMenuUI.CreateButton("BackButton", header.transform, "＜ 戻る", DebugMenuUI.ButtonColor);
            SetSideRect((RectTransform)back.transform, 0f, HeaderButtonWidth);
            back.onClick.AddListener(GoBack);
            backButton = back.gameObject;

            titleText = DebugMenuUI.CreateText("Title", header.transform, RootTitle, TitleFontSize, TextAnchor.MiddleCenter);
            DebugMenuUI.Stretch(titleText.rectTransform, new Vector2(TitleSideSpace, 0f), new Vector2(-TitleSideSpace, 0f));

            var close = DebugMenuUI.CreateButton("CloseButton", header.transform, "閉じる", DebugMenuUI.ButtonColor);
            SetSideRect((RectTransform)close.transform, 1f, HeaderButtonWidth);
            close.onClick.AddListener(() => menuRoot.SetActive(false));
        }

        /// <summary> 検索欄と「変更中のみ」ボタンの行を生成する </summary>
        private void CreateSearchRow(Transform windowTransform)
        {
            var searchRow = DebugMenuUI.CreateObject("SearchRow", windowTransform);
            DebugMenuUI.StretchTop((RectTransform)searchRow.transform, WindowPadding + HeaderHeight, SearchRowHeight, WindowPadding, WindowPadding);

            var input = DebugMenuUI.CreateInputField("SearchInput", searchRow.transform, "検索(名前・説明・フォルダ)");
            DebugMenuUI.Stretch((RectTransform)input.transform, Vector2.zero, new Vector2(-SearchInputRightSpace, 0f));
            input.onValueChanged.AddListener(value =>
            {
                query = value;
                selectingEnum = null;
                Rebuild();
            });

            var modifiedOnlyButton = DebugMenuUI.CreateButton("ModifiedOnlyButton", searchRow.transform, "変更中のみ", DebugMenuUI.ButtonColor);
            SetSideRect((RectTransform)modifiedOnlyButton.transform, 1f, ModifiedOnlyButtonWidth);
            modifiedOnlyImage = (Image)modifiedOnlyButton.targetGraphic;
            modifiedOnlyButton.onClick.AddListener(() =>
            {
                modifiedOnly = !modifiedOnly;
                selectingEnum = null;
                Rebuild();
            });
        }

        /// <summary> 行を縦に並べるスクロール領域を生成する。行数に上限を設けないためスクロールさせる </summary>
        private void CreateScrollArea(Transform windowTransform)
        {
            var scrollArea = DebugMenuUI.CreateObject("ScrollArea", windowTransform);
            float top = WindowPadding + HeaderHeight + SearchRowHeight + SearchRowBottomMargin;
            DebugMenuUI.Stretch((RectTransform)scrollArea.transform, new Vector2(WindowPadding, WindowPadding), new Vector2(-WindowPadding, -top));
            scrollArea.AddComponent<Image>().color = ScrollAreaColor;

            var viewport = DebugMenuUI.CreateObject("Viewport", scrollArea.transform);
            DebugMenuUI.Stretch((RectTransform)viewport.transform, Vector2.zero, Vector2.zero);
            viewport.AddComponent<RectMask2D>();
            // 行の間の隙間でもドラッグでスクロールできるよう透明な受け皿を置く
            viewport.AddComponent<Image>().color = Color.clear;

            var content = DebugMenuUI.CreateObject("Content", viewport.transform);
            contentRoot = (RectTransform)content.transform;
            contentRoot.anchorMin = new Vector2(0f, 1f);
            contentRoot.anchorMax = new Vector2(1f, 1f);
            contentRoot.pivot = new Vector2(0.5f, 1f);
            contentRoot.sizeDelta = Vector2.zero;

            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(ContentPadding, ContentPadding, ContentPadding, ContentPadding);
            layout.spacing = ContentSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = scrollArea.AddComponent<ScrollRect>();
            scrollRect.viewport = (RectTransform)viewport.transform;
            scrollRect.content = contentRoot;
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = ScrollSensitivity;
        }

        /// <summary> 状態(選択肢画面・絞り込み・フォルダ)に応じてヘッダーと一覧を作り直す </summary>
        private void Rebuild()
        {
            ClearContent();
            modifiedOnlyImage.color = modifiedOnly ? DebugMenuUI.AccentColor : DebugMenuUI.ButtonColor;

            if (selectingEnum != null)
            {
                ShowEnumChoices(selectingEnum);
            }
            else if (DebugOptionSearch.IsFiltering(query, modifiedOnly))
            {
                ShowSearchResults();
            }
            else
            {
                ShowFolder(currentFolder);
            }

            // 画面を切り替えたら先頭から見せる
            contentRoot.anchoredPosition = Vector2.zero;
        }

        /// <summary> フォルダ直下の子フォルダと項目を並べる </summary>
        private void ShowFolder(DebugOptionFolder folder)
        {
            titleText.text = folder.Parent == null ? RootTitle : DebugOptionSearch.ToDisplayPath(folder.Path);
            backButton.SetActive(folder.Parent != null);

            foreach (var child in folder.Folders)
            {
                rowFactory.CreateFolder(child, () => OpenFolder(child));
            }
            foreach (var entry in folder.Options)
            {
                rowFactory.CreateOption(entry.Option);
            }
        }

        /// <summary> 全フォルダを横断した検索結果を、所属フォルダの見出し付きで並べる </summary>
        private void ShowSearchResults()
        {
            var results = DebugOptionSearch.Find(shownRoot, query, modifiedOnly);
            titleText.text = $"検索結果 ({results.Count}件)";
            backButton.SetActive(false);

            if (results.Count == 0)
            {
                rowFactory.CreateMessage("該当する項目はありません");
                return;
            }
            foreach (var entry in results)
            {
                if (entry.FolderPath.Length > 0)
                {
                    rowFactory.CreatePathCaption(entry.FolderPath);
                }
                rowFactory.CreateOption(entry.Option);
            }
        }

        /// <summary> Enumオプションの選択肢を並べる。選ぶと元の画面へ戻る </summary>
        private void ShowEnumChoices(IDebugEnumOption option)
        {
            titleText.text = option.Label;
            backButton.SetActive(true);

            for (int i = 0; i < option.ChoiceNames.Count; i++)
            {
                int index = i;
                rowFactory.CreateEnumChoice(option, index, () =>
                {
                    option.SelectedIndex = index;
                    selectingEnum = null;
                    Rebuild();
                });
            }
        }

        /// <summary> 指定のフォルダの中身へ切り替える </summary>
        private void OpenFolder(DebugOptionFolder folder)
        {
            currentFolder = folder;
            Rebuild();
        }

        /// <summary> Enumオプションの選択肢画面へ切り替える </summary>
        private void OpenEnumChoices(IDebugEnumOption option)
        {
            selectingEnum = option;
            Rebuild();
        }

        /// <summary> 選択肢画面なら元の一覧へ、フォルダなら親フォルダへ戻る </summary>
        private void GoBack()
        {
            if (selectingEnum != null)
            {
                selectingEnum = null;
            }
            else if (currentFolder.Parent != null)
            {
                currentFolder = currentFolder.Parent;
            }
            Rebuild();
        }

        /// <summary> 一覧の行をすべて破棄する </summary>
        private void ClearContent()
        {
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                var child = contentRoot.GetChild(i).gameObject;
                // Destroyはフレーム末まで遅れるため、同フレームのレイアウト計算に残らないよう先に外す
                child.SetActive(false);
                child.transform.SetParent(null, false);
                Destroy(child);
            }
        }

        /// <summary> 親の左端か右端に、縦いっぱい・指定幅で配置する </summary>
        /// <param name="anchorX"> 0なら左端、1なら右端 </param>
        private static void SetSideRect(RectTransform rect, float anchorX, float width)
        {
            rect.anchorMin = new Vector2(anchorX, 0f);
            rect.anchorMax = new Vector2(anchorX, 1f);
            rect.pivot = new Vector2(anchorX, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
#endif
