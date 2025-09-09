using UnityEditor;
using UnityEngine;
using System;
using System.Threading.Tasks;

namespace Saber.Editor
{
    public class InputDialogEditorWindow : EditorWindow
    {
        private string inputText = "";
        private string description = "";
        private System.Action<string> onConfirm;
        private System.Action onCancel;

        // 用于异步等待的TaskCompletionSource
        private TaskCompletionSource<string> tcs;

        public static void ShowDialog(string title, string description, System.Action<string> onConfirm, System.Action onCancel = null, string defaultText = "")
        {
            InputDialogEditorWindow window = GetWindow<InputDialogEditorWindow>(true, title, true);
            window.description = description;
            window.onConfirm = onConfirm;
            window.onCancel = onCancel;
            window.inputText = defaultText;
            window.minSize = new Vector2(400, 150);
            window.maxSize = new Vector2(600, 150);
            window.ShowModal();
        }

        // 异步显示对话框的方法
        public static Task<string> ShowDialogAsync(string title, string description, string defaultText = "")
        {
            InputDialogEditorWindow window = GetWindow<InputDialogEditorWindow>(true, title, true);
            window.description = description;
            window.inputText = defaultText;
            window.minSize = new Vector2(400, 150);
            window.maxSize = new Vector2(600, 150);

            window.tcs = new TaskCompletionSource<string>();
            window.ShowModal();
            return window.tcs.Task;
        }

        // 正确的阻塞式实现 - 使用Unity的模态窗口特性
        public static string ShowDialogBlocking(string title, string description, string defaultText = "")
        {
            string result = null;
            bool canceled = false;

            // 直接创建并显示模态窗口
            InputDialogEditorWindow window = CreateInstance<InputDialogEditorWindow>();
            window.titleContent = new GUIContent(title);
            window.description = description;
            window.inputText = defaultText;
            window.minSize = new Vector2(400, 150);
            window.maxSize = new Vector2(600, 150);

            // 设置回调
            window.onConfirm = (input) => result = input;
            window.onCancel = () => canceled = true;

            // 显示模态窗口 - 这会自动阻塞直到窗口关闭
            window.ShowModal();

            return canceled ? null : result;
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);

            if (!string.IsNullOrEmpty(description))
            {
                EditorGUILayout.LabelField(description, EditorStyles.wordWrappedLabel);
                EditorGUILayout.Space(10);
            }

            GUI.SetNextControlName("InputField");
            inputText = EditorGUILayout.TextField(inputText);

            EditorGUILayout.Space(20);

            EditorGUILayout.BeginHorizontal();
            {
                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Cancel", GUILayout.Width(80)))
                {
                    OnCancel();
                }

                if (GUILayout.Button("OK", GUILayout.Width(80)))
                {
                    OnConfirm();
                }
            }
            EditorGUILayout.EndHorizontal();

            if (Event.current.type == EventType.Layout)
            {
                EditorGUI.FocusTextInControl("InputField");
            }

            HandleKeyboard();
        }

        private void OnConfirm()
        {
            onConfirm?.Invoke(inputText);
            tcs?.TrySetResult(inputText);
            Close();
        }

        private void OnCancel()
        {
            onCancel?.Invoke();
            tcs?.TrySetCanceled();
            Close();
        }

        private void HandleKeyboard()
        {
            if (Event.current.type == EventType.KeyDown)
            {
                switch (Event.current.keyCode)
                {
                    case KeyCode.Return:
                    case KeyCode.KeypadEnter:
                        OnConfirm();
                        Event.current.Use();
                        break;

                    case KeyCode.Escape:
                        OnCancel();
                        Event.current.Use();
                        break;
                }
            }
        }

        private void OnDestroy()
        {
            tcs?.TrySetCanceled();
        }

        private void OnLostFocus()
        {
            Focus();
        }
    }

    // 使用示例
    public static class InputDialogExample
    {
        [MenuItem("Tools/Test Blocking Dialog")]
        public static void TestBlockingDialog()
        {
            Debug.Log("打开对话框前");

            // 这会正确阻塞主线程
            string result = InputDialogEditorWindow.ShowDialogBlocking(
                "输入名称",
                "请输入新的名称:",
                "默认文本"
            );

            Debug.Log("对话框已关闭");

            if (result != null)
            {
                Debug.Log($"用户输入: {result}");
            }
            else
            {
                Debug.Log("用户取消了输入");
            }
        }

        [MenuItem("Tools/Test Multiple Dialogs")]
        public static void TestMultipleDialogs()
        {
            Debug.Log("打开第一个对话框");
            string name = InputDialogEditorWindow.ShowDialogBlocking(
                "第一步",
                "请输入名称:",
                "默认名称"
            );

            if (name == null) return;

            Debug.Log("打开第二个对话框");
            string description = InputDialogEditorWindow.ShowDialogBlocking(
                "第二步",
                "请输入描述:",
                "默认描述"
            );

            Debug.Log($"最终结果 - 名称: {name}, 描述: {description}");
        }

        [MenuItem("Tools/Test Async Dialog")]
        public static async void TestAsyncDialog()
        {
            Debug.Log("开始异步等待");

            try
            {
                string result = await InputDialogEditorWindow.ShowDialogAsync(
                    "异步输入",
                    "请输入内容:",
                    "默认值"
                );

                Debug.Log($"异步结果: {result}");
            }
            catch (TaskCanceledException)
            {
                Debug.Log("异步操作被取消");
            }
        }
    }
}
