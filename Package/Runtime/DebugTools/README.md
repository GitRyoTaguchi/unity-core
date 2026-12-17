# デバッグ機能

実機で使えるデバッグメニューと、デバッグオプションの仕組み。エディタと Development Build でだけ有効で、リリースビルドには含まれない。
名前空間は `UnityCore.DebugTools`。

[← リポジトリの README](../../../README.md)

## 使い方

パッケージを入れると、起動時にデバッグメニューが自動で生成される。シーンに何も置かなくてよい。

| 場所 | 開き方 |
| --- | --- |
| ゲーム画面 | 画面の左上を 2 回続けてタップする |
| エディタ | `Tools/UnityCore/デバッグオプション` |

項目は「バトル/プレイヤー」のようなフォルダに分けて並ぶ。上部の検索欄では、名前・説明・フォルダ名からすべてのフォルダを横断して探せる。複数の語をスペースで区切ると、すべてを含む項目に絞れる。
「変更中のみ」をONにすると、初期値から変わっている項目だけが並ぶ。フォルダには、配下で変更中の項目の数が出る。

標準の項目は **共通 > タップ可視化**（タップできる UI を枠で囲む）。値は PlayerPrefs に保存される。

### エディタ

フォルダは折りたたみで開閉する。開閉の状態は、エディタを閉じるまで保持される。
変更中の項目は緑の帯で示し、フォルダの名前の横には、配下で変更中の項目の数が出る。

| ツリー | 検索 |
| --- | --- |
| ![エディタのツリー表示](https://github.com/user-attachments/assets/99ce3657-4754-4d19-9568-5ee98f7fb267) | ![エディタの検索](https://github.com/user-attachments/assets/90463d3e-710c-459e-bc8e-d228c524feff) |

### ゲーム画面

フォルダをタップすると、その中身の画面に切り替わる。上部の「戻る」で親のフォルダへ戻る。
Enum の項目をタップすると選択肢の画面が開き、選ぶと元の画面へ戻る。

| ルート | フォルダの中 | 各種の項目 |
| --- | --- | --- |
| ![ルート](https://github.com/user-attachments/assets/ded88014-d9b3-41a0-b596-71ac8ab7e3c9) | ![フォルダの中](https://github.com/user-attachments/assets/24061eba-d139-492a-bd1e-2f9c4de4b7f1) | ![各種の項目](https://github.com/user-attachments/assets/7e906fa6-f216-4eef-9310-ff75a36c40ab) |

| Enum の選択 | 検索 |
| --- | --- |
| ![Enumの選択](https://github.com/user-attachments/assets/6ee34754-4725-4528-a333-18ff78ace167) | ![検索](https://github.com/user-attachments/assets/47165b4c-413d-4514-968b-f54c1ad80178) |

## 項目の種類

| クラス | 表示 | 値 |
| --- | --- | --- |
| `DebugBoolOption` | トグル | `Enabled`（`Value` と同じ） |
| `DebugIntOption` | スライダー（範囲指定） | `Value` |
| `DebugFloatOption` | スライダー（範囲・刻み幅指定） | `Value` |
| `DebugEnumOption<TEnum>` | ドロップダウン（ゲーム画面では選択肢の画面） | `Value` |
| `DebugStringOption` | 文字の入力欄 | `Value` |
| `DebugActionOption` | 実行ボタン | なし（押すと処理を実行する） |

- 値を持つ項目は、値が変わると `Changed` イベントで知らせる。
- Enum は名前で保存するので、enum の並びを変えても保存値はずれない。
- 保存キーはフォルダと関係ないので、項目を別のフォルダへ移しても保存値は引き継がれる。
- `DebugActionOption` を `requiresPlayMode: true` で作ると、エディタで Play していないときは押せない。

## 項目を追加する

実行時とエディタの両方の一覧に出すため、次の 2 つの属性を付けたメソッドから、フォルダのパスを付けて登録する。

```csharp
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityCore.DebugTools;
using UnityEngine;

public static class GameDebugOptions
{
    public static readonly DebugBoolOption PlayerInvincible =
        new DebugBoolOption("PlayerInvincible", "無敵", "プレイヤーがダメージを受けない");

    public static readonly DebugFloatOption EnemyHpRate =
        new DebugFloatOption("EnemyHpRate", "敵HP倍率", "敵の最大HPに掛ける倍率", 1f, 0.1f, 5f, 0.1f);

    public static readonly DebugActionOption WinBattle =
        new DebugActionOption("WinBattle", "即勝利", "今のバトルに勝つ", () => BattleManager.Instance.ForceWin(), requiresPlayMode: true);

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        DebugOptionRegistry.Register("バトル", EnemyHpRate, WinBattle);
        DebugOptionRegistry.Register("バトル/プレイヤー", PlayerInvincible);
    }
}
#endif
```

値は `GameDebugOptions.PlayerInvincible.Enabled` や `GameDebugOptions.EnemyHpRate.Value` で読む。

フォルダのパスを省いた `Register(options)` は、ルートの直下に並べる。

## 並び順

指定しなければ、フォルダも項目も登録した順に並ぶ。同じ階層ではフォルダが先、項目が後になる。
順番を変えたいときは Order を指定する。小さいほど上に並び、指定しないものは 0 になる。

```csharp
// フォルダの並び順
DebugOptionRegistry.SetFolderOrder("共通", -100);

// フォルダの中での項目の並び順
DebugOptionRegistry.Register("バトル", -10, PlayerInvincible);
```

## 注意

デバッグ機能のクラスはリリースビルドに存在しないので、**参照する側も `#if UNITY_EDITOR || DEVELOPMENT_BUILD` で囲む**。
囲まないとリリースビルドでコンパイルエラーになる。
