// Sereness for Unity — 自動更新
// Unity を ひらいたとき、GitHub に新しい版が出ていないか しらべる。
// 出ていたら「更新する」を押すだけで、変わったファイルだけ ダウンロードして入れかえる。
// （しらべる元：unity/update-manifest.json。ファイルごとの sha1 が書いてある）
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace Sereness.Tools
{
    [InitializeOnLoad]
    public static class Updater
    {
        const string RAW = "https://raw.githubusercontent.com/sereness25-cyber/sereness-card-rpg/main/unity/";
        const string MANIFEST = RAW + "update-manifest.json";
        // この中だけ 書きかえる・けす（ほかのフォルダには さわらない）
        static readonly string[] Roots = { "Assets/Sereness/", "Assets/Resources/Sereness/" };

        static Updater()
        {
            // ▶ を止めたとき・Unity の画面にもどったときにも しらべる（開いたままでも新しい版が入るように）
            EditorApplication.playModeStateChanged += st => { if (st == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += () => Check(false); };
            bool wasActive = true;
            EditorApplication.update += () =>
            {
                bool act = UnityEditorInternal.InternalEditorUtility.isApplicationActive;
                if (act && !wasActive && !EditorApplication.isPlayingOrWillChangePlaymode) Soon();
                wasActive = act;
            };
            if (SessionState.GetBool("Sereness.checked", false)) return;
            SessionState.SetBool("Sereness.checked", true);
            EditorApplication.delayCall += () => Check(false);
        }
        static double lastCheck;
        static void Soon()
        {
            if (EditorApplication.timeSinceStartup - lastCheck < 60) return;   // 1分に1回まで
            lastCheck = EditorApplication.timeSinceStartup;
            EditorApplication.delayCall += () => Check(false);
        }

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        static string LocalVersionPath => Path.Combine(Application.dataPath, "Sereness", "version.txt");
        public static string LocalVersion => File.Exists(LocalVersionPath) ? File.ReadAllText(LocalVersionPath).Trim() : "?";

        static string Get(string url, out byte[] data)
        {
            data = null;
            using (var r = UnityWebRequest.Get(url + (url.Contains("?") ? "&" : "?") + "t=" + DateTime.UtcNow.Ticks))
            {
                var op = r.SendWebRequest();
                while (!op.isDone) System.Threading.Thread.Sleep(5);
                if (r.result != UnityWebRequest.Result.Success) return r.error;
                data = r.downloadHandler.data;
                return null;
            }
        }

        [MenuItem("Sereness/最新に 更新する")]
        static void CheckMenu() => Check(true);

        [MenuItem("Sereness/いまの版を見る")]
        static void ShowVersion() => EditorUtility.DisplayDialog("Sereness", "いまの版: " + LocalVersion, "OK");

        public static void Check(bool manual)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var err = Get(MANIFEST, out var mb);
            if (err != null)
            {
                if (manual) EditorUtility.DisplayDialog("Sereness", "しらべられませんでした（インターネットを確かめてね）\n" + err, "OK");
                return;
            }
            var m = Json.Parse(System.Text.Encoding.UTF8.GetString(mb));
            string remote = J.S(m, "version"), local = LocalVersion;
            var changed = Diff(m, out var remove);
            if (changed.Count == 0 && remove.Count == 0)
            {
                if (manual) EditorUtility.DisplayDialog("Sereness", $"いちばん新しい版です（{local}）", "OK");
                return;
            }
            if (!manual && SessionState.GetString("Sereness.skip", "") == remote && EditorApplication.timeSinceStartup - SessionState.GetFloat("Sereness.skipT", 0) < 600) return;
            var note = J.S(m, "note");
            if (!EditorUtility.DisplayDialog("Sereness",
                    $"新しい版があります！\nいま: {local}\n新しい: {remote}\n{(note != "" ? "\n" + note + "\n" : "")}\n変わったファイル {changed.Count}個を更新しますか？",
                    "更新する", "あとで"))
            {
                SessionState.SetString("Sereness.skip", remote);
                SessionState.SetFloat("Sereness.skipT", (float)EditorApplication.timeSinceStartup);
                return;
            }
            Install(changed, remove);
        }

        /// <summary>手元と ちがうファイル（ない・中身がちがう）と、もう使わないファイルを さがす</summary>
        static List<string> Diff(object m, out List<string> remove)
        {
            var list = new List<string>();
            var want = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files = J.O(J.G(m, "files")) ?? new Dictionary<string, object>();
            foreach (var kv in files)
            {
                if (!Safe(kv.Key)) continue;
                want.Add(kv.Key);
                var p = Path.Combine(ProjectRoot, kv.Key);
                if (!File.Exists(p) || Sha1(p) != J.Str(kv.Value)) list.Add(kv.Key);
            }
            remove = new List<string>();
            foreach (var root in Roots)
            {
                var dir = Path.Combine(ProjectRoot, root);
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".meta")) continue;
                    var rel = f.Substring(ProjectRoot.Length + 1).Replace('\\', '/');
                    if (!want.Contains(rel)) remove.Add(rel);
                }
            }
            return list;
        }

        static bool Safe(string rel)
        {
            if (rel.Contains("..")) return false;
            foreach (var r in Roots) if (rel.StartsWith(r)) return true;
            return false;
        }

        static string Sha1(string path)
        {
            using (var s = SHA1.Create()) using (var f = File.OpenRead(path))
                return BitConverter.ToString(s.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
        }

        static void Install(List<string> changed, List<string> remove)
        {
            var failed = new List<string>();
            try
            {
                for (int i = 0; i < changed.Count; i++)
                {
                    var rel = changed[i];
                    if (EditorUtility.DisplayCancelableProgressBar("Sereness", $"ダウンロードちゅう… {i + 1}/{changed.Count}\n{rel}", (float)i / changed.Count)) break;
                    var url = RAW + string.Join("/", Array.ConvertAll(rel.Split('/'), Uri.EscapeDataString));
                    var err = Get(url, out var data);
                    if (err != null) { failed.Add(rel); continue; }
                    var dst = Path.Combine(ProjectRoot, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    File.WriteAllBytes(dst, data);
                }
                foreach (var rel in remove)
                {
                    var p = Path.Combine(ProjectRoot, rel);
                    if (File.Exists(p)) File.Delete(p);
                    if (File.Exists(p + ".meta")) File.Delete(p + ".meta");
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Sereness",
                failed.Count == 0 ? $"更新しました！（{LocalVersion}）\nすこし待つと新しい版になります。▶を押して遊んでね。"
                                  : $"一部のファイルをダウンロードできませんでした（{failed.Count}個）。\nメニュー「Sereness → 最新に 更新する」で、もう一度ためしてね。",
                "OK");
        }
    }
}
