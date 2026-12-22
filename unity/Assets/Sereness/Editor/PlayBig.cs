// ▶ を押したら、ゲーム画面を Unity の画面いっぱいに広げる（もう一度 ▶ で止めると元に戻る）
// メニュー「Sereness → 遊ぶとき 画面いっぱいにする」で切りかえ
using UnityEditor;
using UnityEngine;

namespace Sereness.EditorTools
{
    [InitializeOnLoad]
    static class PlayBig
    {
        const string Key = "Sereness.PlayBig", Menu = "Sereness/遊ぶとき 画面いっぱいにする";
        static bool On { get => EditorPrefs.GetBool(Key, true); set => EditorPrefs.SetBool(Key, value); }

        static PlayBig()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode || !On) return;
                EditorApplication.delayCall += () =>
                {
                    var t = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                    if (t == null) return;
                    var w = EditorWindow.GetWindow(t, false, null, true);
                    if (w == null) return; w.maximized = true;
                    EditorApplication.delayCall += () => EditorApplication.delayCall += () => Fit(w, t);   // 広がってから合わせる
                };
            };
        }

        /// <summary>縦長の画面がちょうど収まる大きさにする（見つからなければ何もしない）</summary>
        static void Fit(EditorWindow w, System.Type t)
        {
            try
            {
                var m = t.GetMethod("SnapZoom", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var min = t.GetProperty("minScale", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (m != null && min != null) m.Invoke(w, new object[] { min.GetValue(w) });
                w.Repaint();
            }
            catch { }
        }

        [MenuItem(Menu)]
        static void Toggle() => On = !On;
        [MenuItem(Menu, true)]
        static bool ToggleCheck() { UnityEditor.Menu.SetChecked(Menu, On); return true; }
    }
}
