using System;
using System.Linq;
using UnityCore.Master;
using UnityEditor;

namespace UnityCore.Editor.Master
{
    /// <summary> プロジェクト内のマスタ定義(IMasterEntry実装)を収集する </summary>
    public static class MasterEntryTypes
    {
        /// <summary> IMasterEntryを実装する具象クラスを名前順で返す </summary>
        public static Type[] Find()
        {
            return TypeCache.GetTypesDerivedFrom<IMasterEntry>()
                .Where(type => type.IsClass && !type.IsAbstract && !type.IsGenericType)
                .OrderBy(type => type.Name)
                .ToArray();
        }
    }
}
