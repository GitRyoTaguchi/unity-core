# シングルトン

アプリ全体で 1 つだけ存在するクラスを作るための基底クラス。名前空間は `UnityCore`。

[← リポジトリの README](../../../README.md)

| クラス | 対象 |
| --- | --- |
| `SingletonBase<T>` | 普通の C# クラス |
| `SingletonMonoBehaviour<T>` | シーンに置く `MonoBehaviour` |

## SingletonBase

最初に `Instance` を参照したときに生成される。

```csharp
public class ScoreManager : SingletonBase<ScoreManager>
{
    public int Score { get; private set; }

    public void Add(int value) => Score += value;
}

ScoreManager.Instance.Add(10);
```

Enter Play Mode の Reload Domain を無効にしていても、Play を始めるたびに作り直される。

## SingletonMonoBehaviour

自動では生成されない。シーンに置いたものが `Awake` で登録される。

```csharp
public class AudioPlayer : SingletonMonoBehaviour<AudioPlayer>
{
    protected override void Awake()
    {
        base.Awake(); // 呼ばないと登録されない
    }
}
```

- シーンに無い状態で `Instance` を参照すると、エラーログを出して `null` を返す。
- 2 つ目を置くとエラーログを出す（オブジェクトは破棄しない）。
- `DontDestroyOnLoad` は付けない。必要なら自分で呼ぶ。
