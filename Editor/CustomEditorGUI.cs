using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
#if ODIN_INSPECTOR
using Sirenix.Utilities.Editor;
#endif

namespace Saber.Editor
{
    public static partial class CustomEditorGUI
{
    /// <param name="depth">层级深度：0=一级，1=二级，2+=三级及以下</param>
    public static bool MenuButton(float maxWith,int indent, string text, bool isActive, Texture icon, int fontSize = 12, Color? fontColor = null, int depth = 0)
    {
        bool clicked = false;

        GUIContent content = new GUIContent(text, icon);
        Rect rect = GUILayoutUtility.GetRect(content, SirenixGUIStyles.MenuButtonBackground, GUILayout.Height(24f), GUILayout.Width(maxWith));
        bool isHover = rect.Contains(Event.current.mousePosition);

        // 背景颜色随层级变化
        Color bgColor;
        if (isActive)
        {
            bgColor = SirenixGUIStyles.MenuButtonActiveBgColor;
        }
        else
        {
            if (depth == 0)
                bgColor = new Color(0.2f, 0.2f, 0.2f); // 一级按钮更深色
            else if (depth == 1)
                bgColor = new Color(0.25f, 0.25f, 0.25f); // 二级稍浅
            else
                bgColor = SirenixGUIStyles.MenuButtonColor;
            if (isHover) bgColor *= 1.15f;
        }

        SirenixEditorGUI.DrawSolidRect(rect, bgColor);
        SirenixEditorGUI.DrawBorders(rect, 0, 0, 0, 1, SirenixGUIStyles.MenuButtonBorderColor);

        // 点击事件
        if (Event.current.type == EventType.MouseDown && isHover && Event.current.button == 0)
        {
            Event.current.Use();
            clicked = true;
            GUIHelper.RequestRepaint();
        }

        // 文本样式
        GUIStyle labelStyle = new GUIStyle(EditorStyles.label)
        {
            fixedHeight = 20f,
            alignment = TextAnchor.MiddleCenter,
            fontSize = fontSize,
            fontStyle = (depth <= 1 ? FontStyle.Bold : FontStyle.Normal) // 一级二级加粗
        };

        if (isActive)
            labelStyle.normal.textColor = Color.white;
        else if (fontColor.HasValue)
            labelStyle.normal.textColor = fontColor.Value;

        Rect contentRect = rect;
        contentRect.x += indent * 10f;
        GUI.Label(contentRect, content, labelStyle);

        return clicked;
    }

            static readonly Dictionary<string, Texture2D> customIconDict = new Dictionary<string, Texture2D>();

        /// <summary>
        /// 绘制带底色的图标按钮（类似 Unity 播放/暂停按钮）
        /// </summary>
        /// <param name="rect">按钮区域</param>
        /// <param name="content">按钮内容，可以是文字、图标或者两者组合</param>
        /// <param name="tooltip">可选的提示信息</param>
        /// <param name="style">按钮样式，默认 EditorStyles.toolbarButton</param>
        /// <returns>是否点击</returns>
        public static bool DrawToolbarIconButton(Rect rect, GUIContent content, string tooltip = null, GUIStyle style = null)
        {
            if (!string.IsNullOrEmpty(tooltip))
                content.tooltip = tooltip;

            if (style == null)
                style = EditorStyles.toolbarButton;

            return GUI.Button(rect, content, style);
        }

        /// <summary>
        /// 绘制带底板的图标按钮（类似 Unity 播放/暂停键）
        /// </summary>
        /// <param name="rect">按钮区域</param>
        /// <param name="content">图标内容 (EditorGUIUtility.IconContent / 自己的 GUIContent)</param>
        /// <param name="tooltip">提示文字</param>
        /// <param name="padding">图标与按钮边缘的间距</param>
        /// <returns>是否点击</returns>
        public static bool DrawIconButton(Rect rect, GUIContent content, string tooltip = null, float padding = 4f)
        {
            if (!string.IsNullOrEmpty(tooltip))
                content.tooltip = tooltip;

            // 绘制底板（toolbar 风格按钮）
            bool clicked = GUI.Button(rect, GUIContent.none, EditorStyles.toolbarButton);

            // 绘制图标（手动居中 + 缩放）
            if (content != null && content.image != null)
            {
                Rect iconRect = new Rect(
                    rect.x + padding,
                    rect.y + padding,
                    rect.width - padding * 2,
                    rect.height - padding * 2
                );

                GUI.DrawTexture(iconRect, content.image, ScaleMode.ScaleToFit, true);
            }

            return clicked;
        }

        public static bool DrawIconToggle(Rect rect, GUIContent content, bool value, string tooltip = null, float padding = 4f)
        {
            if (!string.IsNullOrEmpty(tooltip))
                content.tooltip = tooltip;

            // 绘制底板（toolbar 风格按钮）
            bool clicked = GUI.Toggle(rect, value, content, EditorStyles.toolbarButton);

            // 绘制图标（手动居中 + 缩放）
            if (content != null && content.image != null)
            {
                Rect iconRect = new Rect(
                    rect.x + padding,
                    rect.y + padding,
                    rect.width - padding * 2,
                    rect.height - padding * 2
                );

                GUI.DrawTexture(iconRect, content.image, ScaleMode.ScaleToFit, true);
            }

            return clicked;
        }

        public static void DrawTitleBar(
            Rect rect,
            string title,
            string subtitle,
            bool safeMode)
        {
            // --- 关键：透明按钮充当事件屏障 ---
            GUI.Box(rect, GUIContent.none, GUIStyle.none);

            // 背景
            EditorGUI.DrawRect(rect, new Color(0.18f, 0.18f, 0.18f, 1f));

            // 标题
            var titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                normal = { textColor = Color.white }
            };

            var subStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                normal = { textColor = safeMode ? Color.green : Color.red }
            };

            Rect titleRect = new Rect(rect.x, rect.y + 2, rect.width, 16);
            GUI.Label(titleRect, title, titleStyle);

            Rect subRect = new Rect(rect.x, rect.y + 18, rect.width, 14);
            GUI.Label(subRect, subtitle, subStyle);
        }

        public static void DrawTitleBarAction(
            Rect rect,
            List<Action<Rect>> LeftButtonDrawers,
            List<Action<Rect>> RightButtonDrawers)
        {


            // 背景
           // EditorGUI.DrawRect(rect, new Color(0.18f, 0.18f, 0.18f, 1f));

            int buttonSize = 20;
            int padding = 4;
            int spacing = 4;

            // 左侧按钮
            float leftX = rect.x + padding;
            if (LeftButtonDrawers != null)
            {
                for(int i=0; i<LeftButtonDrawers.Count; i++)
                {
                    var drawer = LeftButtonDrawers[i];
                    try
                    {
                        Rect btnRect = new Rect(leftX, rect.y + (rect.height - buttonSize) / 2f, buttonSize, buttonSize);
                        drawer?.Invoke(btnRect);
                        leftX += buttonSize + spacing;
                    }
                    catch (Exception ex)
                    {
                        if (ex is not InvalidOperationException)
                            throw ex;
                    }
                }
            }

            // 右侧按钮
            float rightX = rect.xMax - padding - buttonSize;
            if (RightButtonDrawers != null)
            {
                for (int i = 0; i < RightButtonDrawers.Count; i++)
                {
                    try
                    {
                        Rect btnRect = new Rect(rightX, rect.y + (rect.height - buttonSize) / 2f, buttonSize, buttonSize);
                        RightButtonDrawers[i]?.Invoke(btnRect);
                        rightX -= (buttonSize + spacing);
                    }
                    catch (Exception ex)
                    {
                        if (ex is not InvalidOperationException)
                            throw ex;
                    }

                }
            }
        }

        public static Texture LoadCustomIcon(string path)
        {
            if (customIconDict.TryGetValue(path, out var texture2D)) return texture2D;
            //var path = $"Assets/Scripts/Editor/EditorWindows/Menu/Icon/{name}.png";
            var png = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (png == null) return EditorGUIUtility.IconContent("AvatarInspector/DotFrame").image;
            customIconDict[path] = png;
            return png;
        }

        public static void BeginVerticalList(  bool drawBorder = true,
            bool drawDarkBg = true,
            params GUILayoutOption[] options)
        {
#if ODIN_INSPECTOR
            SirenixEditorGUI.BeginVerticalList(drawBorder, drawDarkBg, options);
#endif
        }

        public static void EndVerticalList()
        {
#if ODIN_INSPECTOR
            SirenixEditorGUI.EndVerticalList();
#endif
        }
}
}

