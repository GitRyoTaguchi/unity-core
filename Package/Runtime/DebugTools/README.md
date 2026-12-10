# デバッグ機能

実機で使えるデバッグメニューと、ON/OFF オプションの仕組み。エディタと Development Build でだけ有効で、リリースビルドには含まれない。
名前空間は `UnityCore.DebugTools`。

[← リポジトリの README](../../../README.md)

## 使い方

パッケージを入れると、起動時にデバッグメニューが自動で生成される。シーンに何も置かなくてよい。

| 場所 | 開き方 |
| --- | --- |
| ゲーム画面 | 画面の左上を 2 回続けてタップする |
| エディタ | `Tools/UnityCore/デバッグオプション` |

標準の項目は **タップ可視化**（タップできる UI を枠で囲む）。ON/OFF は PlayerPrefs に保存される。

## 項目を追加する

実行時とエディタの両方の一覧に出すため、次の 2 つの属性を付けたメソッドから登録する。

```csharp
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityCore.DebugTools;
using UnityEngine;

public static class GameDebugOptions
{
    public static readonly DebugBoolOption PlayerInvincible =
        new DebugBoolOption("PlayerInvincible", "無敵", "プレイヤーがダメージを受けない");

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        DebugOptionRegistry.Register(PlayerInvincible);
    }
}
#endif
```

値は `GameDebugOptions.PlayerInvincible.Enabled` で読む。

## 注意

デバッグ機能のクラスはリリースビルドに存在しないので、**参照する側も `#if UNITY_EDITOR || DEVELOPMENT_BUILD` で囲む**。
囲まないとリリースビルドでコンパイルエラーになる。
