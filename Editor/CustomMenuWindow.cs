// Assets/Editor/CustomMenuWindow.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Saber.Editor
{
    public abstract class CustomMenuWindow : EditorWindow
{
    public class MenuNode
    {
        public string Name;
        public List<MenuNode> Children = new List<MenuNode>();
        public string itemEditorAssetPath;
        public string technicalName;
        public Type componentType;
        public MenuNode()
        {
        }

        public MenuNode(string name,string technicalName, string itemEditorAssetPath)
        {
            this.itemEditorAssetPath = itemEditorAssetPath;
            this.Name = name;
            this.technicalName = technicalName;
        }

        public MenuNode(string name)
        {
            this.Name = name;
        }
    }



    private MenuNode _root;
    private List<MenuNode> _selectionChain = new List<MenuNode>();
    private List<Vector2> _scrolls = new List<Vector2>();

    // 配置项
    private const int ButtonFontSize = 12;
    private const float ButtonMinWidth = 50f; // 单个按钮最大宽度
    private const float ButtonMaxWidth = 200f; // 单个按钮最大宽度

    private float _rightWidth = 400f;
    private float _leftWidth = 200f; // 初始左侧宽度

    private float _leftMaxWidth = 200f;

    private bool _isResizing = false; // 是否正在拖拽
    private const float SplitterWidth = 4f; // 分割条宽度

    public bool isSafeMode = false;

    readonly List<Action<Rect>> LeftButtonDrawers = new();
    readonly List<Action<Rect>> RightButtonDrawers = new();

    public Object CurrSelected => cacheEditor.obj;

    string search = "";
    bool doSearch => ! string.IsNullOrWhiteSpace(search) && search != "";

    private (string searchName, List<MenuNode> cache) cacheSearch = default;
    #region 常用接口

    public string AddMenuItemAtPath(string path, MenuNode node)
    {
        var pathList = path.Split("/");
        var parent = _root;
        for (int i = 0; i < pathList.Length; i++)
        {
            var temp = parent.Children.FirstOrDefault(u => u.Name == pathList[i]);
            if (temp == null)
            {
                temp = new MenuNode(pathList[i]);
                parent.Children.Add(temp);
            }

            parent = temp;
        }

        //判断重名情况
        int index = 1;
        var originName = node.Name;
        while (index <= parent.Children.Count)
        {
            var namedNode = parent.Children.Find(u => u.Name == node.Name);
            if (namedNode != null)
            {
                node.Name = $"{originName}${index}";
                index++;
            }
            else
            {
                break;
            }
        }


        parent.Children.Add(node);

        return $"{path}/{node.Name}";
    }

    protected int GetChildrenNodeWidth(MenuNode node)
    {
        if (node.Children.Count == 0) return 0;
        return GetNodesMinWidth(node.Children);
    }
    protected int GetNodesMinWidth(List<MenuNode> nodes)
    {
        if (nodes.Count == 0) return 0;
        var style = new GUIStyle(EditorStyles.miniButton);

        int witdh = 0;
        foreach (var child in nodes)
            witdh = (int)Mathf.Max(witdh, style.CalcSize(new GUIContent(child.Name)).x);
        return (int)Mathf.Max(witdh, ButtonMinWidth);
    }
    #endregion

    #region EditorPrefs

    void SaveSelectedPath()
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < _selectionChain.Count; i++)
        {
            sb.Append(_selectionChain[i].Name);
            if (i != _selectionChain.Count - 1)
                sb.Append('/');
        }

        EditorPrefs.SetString($"{this.GetType()}_SelectedPath", sb.ToString());
    }

    void ReadCache()
    {
        isSafeMode = EditorPrefs.GetBool($"{this.GetType()}_SafeMode", true);
        ReadSelectedPath();
    }

    void ReadSelectedPath()
    {
        var path = EditorPrefs.GetString($"{this.GetType()}_SelectedPath", "");
        var nodeNames = path.Split('/');
        int index = 0;
        var node = _root;
        _selectionChain.Clear();
        while (index < nodeNames.Length)
        {
            var child = node.Children.Find(u => u.Name == nodeNames[index]);
            if (child == null) break;
            _selectionChain.Add(child);
            node = child;
            index++;
        }
    }

    #endregion

    // void Awake()
    // {
    //     OnCreateRightInspectorButton();
    // }
    private void OnEnable()
    {
        // 示例数据
        _root = new MenuNode { Name = "Root" };
        _selectionChain = new List<MenuNode>();
        _scrolls = new List<Vector2>();

        OnCreateMenu();
        OnCreateRightInspectorButton();
        ReadCache();
    }
    private void OnDisable()
    {
        if (cacheEditor.editor != null)
            DestroyImmediate(cacheEditor.editor);
        cacheEditor = default;
        //LeftButtonDrawers.Clear();
        //RightButtonDrawers.Clear();
    }
    private void OnGUI()
    {
        // 计算左右区域

        _leftWidth = Mathf.Clamp(_leftWidth, 100f, _leftMaxWidth); // 限制最小最大


        Rect fullRect = new Rect(0, 0, position.width, position.height);

        // 左边区域
        Rect leftRect = new Rect(0, 0, _leftWidth, fullRect.height);

        // 分割条
        Rect splitterRect = new Rect(leftRect.xMax, 0, SplitterWidth, fullRect.height);

        // 右边区域
        Rect rightRect = new Rect(splitterRect.xMax, 0, fullRect.width - splitterRect.xMax, fullRect.height);

        // ---- 绘制左边 ----
        GUILayout.BeginArea(leftRect);
        {
            GUILayout.BeginVertical();
            SearchGUI();
            if (doSearch)
                DrawSearchResult();
            else
            {
                if (cacheSearch != default)
                {
                    //重算宽度
                    CalculateLeftWidth(false);
                    cacheSearch.cache?.Clear();
                    cacheSearch = default;
                }

                int columnCount = _selectionChain.Count == 0 ? 1 :
                    _selectionChain[^1].Children.Count == 0 ? _selectionChain.Count : _selectionChain.Count + 1;
                DrawLeftPanel(columnCount, 0);
            }
            GUILayout.EndVertical();
        }
        GUILayout.EndArea();

        // ---- 绘制分割条 ----
        EditorGUI.DrawRect(splitterRect, new Color(0.25f, 0.25f, 0.25f));
        EditorGUIUtility.AddCursorRect(splitterRect, MouseCursor.ResizeHorizontal);

        HandleResize(splitterRect);

        // ---- 绘制右边 ----
        GUILayout.BeginArea(rightRect);
        {
            DrawRightPanel(_selectionChain.Count > 0 ? _selectionChain[^1] : null);
        }
        try
        {
            GUILayout.EndArea();
        }
        catch (Exception e)
        {

        }
    }

    void RefreshMenuNode()
    {
        OnDisable();
        OnEnable();

        if (newItem != null&&_selectionChain[^1].Children.Count == 0)
        {
            var node=new MenuNode("New Item","New","New");
            _selectionChain[^2].Children.Insert(0, node);
        }
    }
    #region  按钮方法
    private void OnCreateRightInspectorButton()
    {
        if(LeftButtonDrawers.Count != 0||RightButtonDrawers.Count!=0) return;
        LeftButtonDrawers.Clear();
        RightButtonDrawers.Clear();
        LeftButtonDrawers.Add(EnterOrExitSafeMode);
        LeftButtonDrawers.Add(OpenFolder);
        LeftButtonDrawers.Add(CreateNewItem);
        RightButtonDrawers.Add(RemoveItem);
        RightButtonDrawers.Add(SaveItem);
    }
    void EnterOrExitSafeMode(Rect rect)
    {
        //var isSafeMode=EditorPrefs.GetBool($"{this.GetType()}_SafeMode",true);
        var icon = isSafeMode ? EditorGUIUtility.IconContent("winbtn_mac_max") : EditorGUIUtility.IconContent("winbtn_mac_close");
        bool pressed = CustomEditorGUI.DrawIconToggle(rect, icon, isSafeMode, null, 2);
        if (pressed != isSafeMode)
        {
            isSafeMode=pressed;
            EditorPrefs.SetBool($"{this.GetType()}_SafeMode", pressed);
        }
    }
    void OpenFolder(Rect rect)
    {
        if (CustomEditorGUI.DrawIconButton(rect, EditorGUIUtility.IconContent("d_Folder Icon"), null, 2))
        {
            Selection.activeObject = CurrSelected;
            EditorGUIUtility.PingObject(CurrSelected);
            EditorUtility.RevealInFinder(_selectionChain[^1].itemEditorAssetPath);
            Debug.Log("点击了左侧文件夹按钮");
        }
    }
    private Object newItem = null;
    void CreateNewItem(Rect rect)
    {
        if (CurrSelected != null && CurrSelected is not ScriptableObject) return;

        if (CustomEditorGUI.DrawIconButton(rect, new GUIContent(EditorGUIUtility.IconContent("Toolbar Plus")), null, 2))
        {
            if (newItem == null)
            {
                newItem = ScriptableObject.CreateInstance(CurrSelected.GetType());
                newItem.name = "New Item";
                var node=new MenuNode("New Item","New","New");
                _selectionChain[^2].Children.Insert(0, node);
                _selectionChain[^1] = node;
                RefreshMenuNode();
            }
            else
            {
                if ( newItem.GetType() == CurrSelected.GetType())
                {
                    var newItemNode=_selectionChain[^2].Children.Find(u=>u.itemEditorAssetPath == "New");
                    if (newItemNode == null)
                    {
                        Object.DestroyImmediate(newItem);
                        newItem = null;
                    }
                    else
                    {
                        _selectionChain[^1] = newItemNode;
                        Debug.Log("已有新建Item,请先保存");
                    }
                }
                else
                {
                    Object.DestroyImmediate(newItem);
                    newItem = null;
                }
            }
        }
    }

    void RemoveItem(Rect rect)
    {
        var origin = GUI.color;
        GUI.color = Color.red;
        if (CustomEditorGUI.DrawIconButton(rect, new GUIContent(EditorGUIUtility.IconContent("Toolbar Minus")), null, 2))
        {
            if (EditorUtility.DisplayDialog("是否删除当前元素?", "这里删了之后倒也可以Git还原,只是怕你误操作~", "是的", "点错了"))
            {
                if (cacheEditor.assetPath == "New")
                {
                    if(cacheEditor.editor!=null)
                        Object.DestroyImmediate(cacheEditor.editor);

                    Object.DestroyImmediate(newItem);
                    newItem = null;
                    cacheEditor = default;
                    RefreshMenuNode();
                }
                else
                {
                    bool success = AssetDatabase.DeleteAsset(cacheEditor.assetPath);
                    if (success)
                    {
                        UnityEngine.Debug.Log("资产已被放逐。");
                    }
                    else
                    {
                        UnityEngine.Debug.LogWarning("未能找到资产，未能完成放逐。");
                    }
                    RefreshMenuNode();
                }
            }
        }
        GUI.color = origin;
    }

    void SaveItem(Rect rect)
    {
        if (newItem == null) return;
        if (CurrSelected != newItem) return;
        if (CustomEditorGUI.DrawIconButton(rect, new GUIContent(EditorGUIUtility.IconContent("SaveActive")), null, 1))
        {
            var parentPath = "";
            var suffix = "";
            var otherNode=_selectionChain[^2].Children.Find(u=>u!=_selectionChain[^1]);
            if (otherNode != null)
            {
                parentPath =Path.GetDirectoryName( otherNode.itemEditorAssetPath);
                suffix=Path.GetExtension(otherNode.itemEditorAssetPath);
            }

            var path = $"{parentPath}\\{newItem.name}.asset";
            path=path.Replace('\\', '/');
            path=InputDialogEditorWindow.ShowDialogBlocking(
               "选择存储路径",
               "为目标Item选择一个存储的路径:",
               path

           );

           Debug.Log(path);
           //string path = "Assets/MySO.asset";

           if (string.IsNullOrEmpty(path) == false)
           {
               AssetDatabase.CreateAsset(newItem ,path);
               // 刷新资源数据库
               AssetDatabase.SaveAssets();
               AssetDatabase.Refresh();
               // 在 Project 里选中
               newItem = null;
               RefreshMenuNode();
           }

        }
    }
    #endregion

    #region GUI绘制
    void SearchGUI()
    {
        using( new GUILayout.HorizontalScope())
        {
            //if (isWide) GUILayout.Space(10);
            // if (GUILayout.Button(EditorGUIUtility.IconContent("winbtn_mac_close_h"), //SVN_DeletedLocal
            //         EditorStyles.toolbarButton,
            //         GUILayout.Width(22))
            //    )

#if UNITY_2018
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarTextField);
#else
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
#endif
            if (GUILayout.Button(EditorGUIUtility.IconContent("winbtn_mac_close_h"), //SVN_DeletedLocal
                    EditorStyles.toolbarButton,
                    GUILayout.Width(22))
               )
            {
                search = "";
                GUI.FocusControl(null); // 清除当前输入焦点
            }
        }
    }

    private void HandleResize(Rect splitterRect)
    {
        var e = Event.current;

        switch (e.type)
        {
            case EventType.MouseDown:
                if (splitterRect.Contains(e.mousePosition))
                {
                    _isResizing = true;
                    e.Use();
                }

                break;

            case EventType.MouseDrag:
                if (_isResizing)
                {
                    float delta = e.delta.x;

                    if (_leftWidth + delta > 100f && _leftWidth + delta <= _leftMaxWidth)
                    {
                        var pos = position;
                        pos.width += delta;
                        position = pos;
                    }

                    _leftWidth = Mathf.Max(100f, _leftWidth + delta);

                    e.Use();
                    Repaint();
                }

                break;

            case EventType.MouseUp:
                if (_isResizing)
                {
                    _isResizing = false;
                    e.Use();
                }

                break;
        }
    }

    void DrawSearchResult()
    {
        //先检索需要显示的节点
        var showNodes = cacheSearch != default && cacheSearch.searchName == search ? cacheSearch.cache : null;
        if (showNodes == null)
        {
            showNodes = new List<MenuNode>();
            var queue = new Queue<MenuNode>();
            queue.Enqueue(_root);
            while (queue.Count>0)
            {
                var node=queue.Dequeue();
                if (node.Children != null && node.Children.Count > 0)
                {
                    foreach (var child in node.Children)
                        queue.Enqueue(child);
                }
                //对比名称
                if (node.Name == "New") continue;
                if (string.IsNullOrEmpty(node.itemEditorAssetPath)) continue;
                if(node.Name.Contains(search)||node.technicalName.Contains(search))
                    showNodes.Add(node);
            }
            cacheSearch.cache?.Clear();
            cacheSearch = (search, showNodes);
        }
        var minWidth = GetNodesMinWidth(showNodes);
        minWidth = Mathf.Clamp(minWidth, 100, 500);
        _leftMaxWidth = _leftWidth = minWidth;
        var width = _leftWidth;
        using (new EditorGUILayout.VerticalScope(GUILayout.Width(width)))
        {
            //_scrolls[chainIndex] = EditorGUILayout.BeginScrollView(_scrolls[chainIndex]);

            CustomEditorGUI.BeginVerticalList(false);
            foreach (var item in showNodes)
            {
                bool isActive =_selectionChain.Count != 0 && _selectionChain[^1]==item;

                if (CustomEditorGUI.MenuButton(width, 0, item.Name, isActive, null, 12, Color.white, 3))
                {
                    _selectionChain = GetFullPath(item);

                    OnSelectionMenuNodeChange(node: item);

                    Repaint();
                }
            }

            CustomEditorGUI.EndVerticalList();

            //EditorGUILayout.EndScrollView();
        }
    }

    List<MenuNode> GetFullPath(MenuNode node)
    {
        bool FindNode(MenuNode current, Stack<MenuNode> stack)
        {
            stack.Push(current);

            if (current == node)
                return true;

            foreach (var child in current.Children)
            {
                if (FindNode(child, stack))
                    return true;
            }

            stack.Pop();
            return false;
        }

        Stack<MenuNode> stack = new Stack<MenuNode>();
        bool found = FindNode(_root, stack);
        var ret = stack.Reverse().ToList();
        if(ret.Count>=0)ret.RemoveAt(0);
        return ret;
    }
    private void DrawLeftPanel(int columnCount, int startDepth)
    {
        var parent = _root;
        int depth = 0;

        // 跳过被折叠的高层
        for (int i = 0; i < startDepth; i++)
        {
            if (_selectionChain.Count > i && _selectionChain[i] != null)
                parent = _selectionChain[i];
        }

        var widthList = _selectionChain.Select(u => GetChildrenNodeWidth(u)).ToList();
        widthList.Insert(0, GetChildrenNodeWidth(_root));
        var widthScale = _leftWidth / _leftMaxWidth;
        using (new EditorGUILayout.HorizontalScope(GUILayout.Width(_leftWidth)))
        {
            while (depth < columnCount)
            {
                var children = parent.Children;
                if (children == null || children.Count == 0)
                    break; // ✅ 没有子节点，停止展开
                float width = widthList[depth] * widthScale;
                int chainIndex = depth + startDepth;

                while (_scrolls.Count <= chainIndex) _scrolls.Add(Vector2.zero);

                using (new EditorGUILayout.VerticalScope(GUILayout.Width(width)))
                {
                    //_scrolls[chainIndex] = EditorGUILayout.BeginScrollView(_scrolls[chainIndex]);
                    CustomEditorGUI.BeginVerticalList(false);
                    foreach (var item in children)
                    {
                        bool isActive = _selectionChain.Count > chainIndex && _selectionChain[chainIndex] == item;

                        if (CustomEditorGUI.MenuButton(width, 0, item.Name, isActive, null, 12, Color.white, chainIndex))
                        {
                            if (_selectionChain.Count <= chainIndex)
                                _selectionChain.Add(item);
                            else
                                _selectionChain[chainIndex] = item;

                            if (_selectionChain.Count > chainIndex + 1)
                                _selectionChain.RemoveRange(chainIndex + 1, _selectionChain.Count - (chainIndex + 1));

                            CalculateLeftWidth();

                            if(item.itemEditorAssetPath!="New")
                                SaveSelectedPath();

                            OnSelectionMenuNodeChange(node: item);

                            Repaint();
                        }
                    }

                    CustomEditorGUI.EndVerticalList();

                    //EditorGUILayout.EndScrollView();
                }

                // 只在有子节点时才展开下一列
                if (_selectionChain.Count > chainIndex &&
                    _selectionChain[chainIndex] != null &&
                    _selectionChain[chainIndex].Children != null &&
                    _selectionChain[chainIndex].Children.Count > 0)
                {
                    parent = _selectionChain[chainIndex];
                    depth++;
                    continue;
                }

                break; // ✅ 到达叶子节点，没有子节点，停止展开
            }
        }
    }

    void CalculateLeftWidth(bool setPosition = true)
    {
        var widthList2 = _selectionChain.Select(u => GetChildrenNodeWidth(u)).ToList();
        widthList2.Insert(0, GetChildrenNodeWidth(_root));
        _leftMaxWidth = widthList2.Sum();
        var changed = _leftMaxWidth - _leftWidth;
        _leftWidth = _leftMaxWidth;
        if (setPosition)
        {
            var pos = position;
            pos.width += changed;
            position = pos;
        }

    }
    private (string assetPath, Object obj,UnityEditor.Editor editor, string technicalName) cacheEditor;
    Vector2 rightZoneScroll;

    private void DrawRightPanel(MenuNode node)
    {
        Object obj = null;
        if (node == null) return;
        if (string.IsNullOrEmpty(node.itemEditorAssetPath) == false)
        {
            if (cacheEditor.Equals(default) || cacheEditor.assetPath != node.itemEditorAssetPath)
            {
                if (cacheEditor.editor != null)
                {
                    Object.DestroyImmediate(cacheEditor.editor);
                }

                cacheEditor = default;
                if (node.itemEditorAssetPath == "New")
                {
                    if (newItem == null)
                        throw new Exception("为什么节点在,却被销毁");
                    obj = newItem;
                }else
                    obj = AssetDatabase.LoadAssetAtPath(node.itemEditorAssetPath, typeof(Object));
                if (obj == null) return;
                UnityEditor.Editor editor = null;
                if (obj is GameObject && node.componentType != null)
                    editor = UnityEditor.Editor.CreateEditor(((GameObject)obj).GetComponent(node.componentType));
                else
                    editor=UnityEditor.Editor.CreateEditor(obj);

                var tName = node.technicalName;
                cacheEditor = (node.itemEditorAssetPath, obj, editor, string.IsNullOrEmpty(tName) ? obj.name : tName);
            }
            else
                obj = cacheEditor.obj;
        }
        else
        {
            if (cacheEditor.editor != null)
            {
                Object.DestroyImmediate(cacheEditor.editor);
            }

            cacheEditor = default;
        }


        if (obj == null)
        {
            GUILayout.Label("右侧内容展示区为空", EditorStyles.boldLabel);
            return;
        }

        OnFocusMenuNode(obj);
        // 缓存 Editor，避免重复创建

        var odinEditor = cacheEditor.editor;
        if (odinEditor != null)
        {
            // 先计算标题栏区域
            Rect titleRect = GUILayoutUtility.GetRect(0, 15, GUILayout.ExpandWidth(true));
            bool safeMode = Selection.activeObject == obj;
            safeMode &= isSafeMode;
            titleRect.height += 20;
            //GUI.Button(titleRect, "");


            CustomEditorGUI.DrawTitleBarAction(
                titleRect,
                LeftButtonDrawers,
                RightButtonDrawers
            );

            // Inspector 区域
            rightZoneScroll = EditorGUILayout.BeginScrollView(rightZoneScroll);
            EditorGUI.BeginDisabledGroup(!safeMode);
            odinEditor?.OnInspectorGUI();
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndScrollView();
            EditorGUI.BeginDisabledGroup(false);
            //GUI.Button(titleRect, "");
           CustomEditorGUI.DrawTitleBar(
                titleRect,
                string.IsNullOrEmpty(cacheEditor.technicalName)?$"{cacheEditor.obj?.name}": EditorPreview(cacheEditor.technicalName),
                safeMode ? "(安全模式:放心写入)" : "(危险模式:请勿写入)",
                safeMode
            );
            CustomEditorGUI.DrawTitleBarAction(
                titleRect,
                LeftButtonDrawers,
                RightButtonDrawers
            );
            EditorGUI.EndDisabledGroup();
        }
    }

    protected virtual string EditorPreview(string str) => str;

    void OnFocusMenuNode(Object obj)
    {
        if (!isSafeMode) return;
        if (obj == null) return;
        if (Selection.activeObject == obj) return;
        Selection.activeObject = obj;
        EditorGUIUtility.PingObject(obj);
        if (obj is MonoBehaviour mob)
        {
            var go = mob.gameObject;
            AssetDatabase.OpenAsset(go);
        }
    }

    private void ShowCollapsedMenu(int startDepth)
    {
        GenericMenu menu = new GenericMenu();

        var parent = _root;
        for (int i = 0; i < startDepth; i++)
        {
            if (parent == null) break;
            var node = (i < _selectionChain.Count) ? _selectionChain[i] : null;

            string label = node != null ? node.Name : "(空)";
            int depthIndex = i;

            menu.AddItem(new GUIContent(label), false, () =>
            {
                if (_selectionChain.Count > depthIndex)
                    _selectionChain = _selectionChain.GetRange(0, depthIndex + 1);
                else
                    _selectionChain.Add(parent);

                Repaint();
            });

            if (node != null)
                parent = node;
        }

        menu.ShowAsContext();
    }
    #endregion

    #region  留给子类的接口

    protected abstract void OnCreateMenu();

    protected virtual void OnSelectionMenuNodeChange(MenuNode node)
    {
    }


    #endregion
}
}

