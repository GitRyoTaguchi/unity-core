# Logger

エディタでだけ出力するログ。ビルドでは呼び出しごと取り除かれる。名前空間は `UnityCore`。

[← リポジトリの README](../../../README.md)

## 使い方

```csharp
using Logger = UnityCore.Logger; // UnityEngine.Logger と名前が重なる場合

Logger.Log("読み込み開始");
Logger.LogWarning("設定がありません");
Logger.LogError("読み込みに失敗しました");
```

## 注意

- 出力されるのはエディタだけで、**Development Build でも出ない**。実機で確認したいログは `Debug.Log` を使う。
- 呼び出しが取り除かれるとき、引数の式も実行されない。引数の中で値を変える処理を書かない。
