using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Linq;
#if ODIN_INSPECTOR
using Sirenix.Utilities.Editor;
#endif
using Object = UnityEngine.Object;

namespace Saber.Editor
{
    public static partial class EditorWindowUtil
    {
        // public static IEnumerable<Object> GetAllAssetsAtPath(
        //     string assetFolderPath,
        //     System.Type type,
        //     bool includeSubDirectories = false)
        // {
        //     var ret=new List<Object>();
        //     assetFolderPath = (assetFolderPath ?? "").TrimEnd('/') + "/";
        //     string lower = assetFolderPath.ToLower();
        //     if (!lower.StartsWith("assets/") && !lower.StartsWith("packages/"))
        //         assetFolderPath = "Assets/" + assetFolderPath;
        //     assetFolderPath = assetFolderPath.TrimEnd('/') + "/";
        //     IEnumerable<string> strings = ((IEnumerable<string>) AssetDatabase.GetAllAssetPaths()).Where<string>((Func<string, bool>) (x =>
        //     {
        //         if (includeSubDirectories)
        //             return x.StartsWith(assetFolderPath, StringComparison.InvariantCultureIgnoreCase);
        //         return string.Compare(PathUtilities.GetDirectoryName(x).Trim('/'), assetFolderPath.Trim('/'), true) == 0;
        //     }));
        //
        //     foreach (string str1 in strings)
        //     {
        //         UnityEngine.Object @object = AssetDatabase.LoadAssetAtPath(str1, type);
        //         if (!(@object == (UnityEngine.Object) null))
        //             ret.Add(@object);
        //     }
        //     return ret;
        // }
        //
        public static IEnumerable<Object> GetAllAssetsAtPath(
            string assetFolderPath,
            System.Type type,
            bool includeSubDirectories = false)
        {
            if (string.IsNullOrEmpty(assetFolderPath))
                return Enumerable.Empty<Object>();

            // 确保路径格式正确
            if (!assetFolderPath.StartsWith("Assets"))
            {
                Debug.LogError($"路径必须以 'Assets' 开头: {assetFolderPath}");
                return Enumerable.Empty<Object>();
            }

            // 过滤条件: t:类型名
            string filter = $"t:{type.Name}";

            // 如果需要递归，就只传根目录，否则只搜索当前目录
            string[] searchInFolders;
            if (includeSubDirectories)
            {
                searchInFolders = new[] { assetFolderPath };
            }
            else
            {
                // AssetDatabase.FindAssets 本身会递归，所以这里手动只取顶层目录的 .asset 文件
                // 通过 Directory.EnumerateFiles 控制范围
                var files = System.IO.Directory.EnumerateFiles(assetFolderPath, "*.*", System.IO.SearchOption.TopDirectoryOnly)
                    .Where(f => f.EndsWith(".asset") || f.EndsWith(".prefab") || f.EndsWith(".mat")); // 只过滤常见 asset 类型
                var paths = files.Select(f => f.Replace("\\", "/"));
                return paths
                    .Select(p => AssetDatabase.LoadAssetAtPath(p, type))
                    .Where(o => o != null);
            }

            // 使用 AssetDatabase 搜索
            var guids = AssetDatabase.FindAssets(filter, searchInFolders);
            return guids
                .Select(g => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(g), type))
                .Where(o => o != null);
        }

    }
}
