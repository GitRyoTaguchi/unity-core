using System.Runtime.CompilerServices;

// インポータやビューアだけが使う口を、ゲームコードに公開せずEditorアセンブリから呼べるようにする
[assembly: InternalsVisibleTo("UnityCore.Editor")]
