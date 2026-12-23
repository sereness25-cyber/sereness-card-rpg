// スマホ（iOS・Android）用の設定を、Unity を開いたときに自動で入れる
// ・横画面だけ（左右どちら向きでも回る）・時計などの上の帯を隠す
using UnityEditor;
using UnityEngine;

namespace Sereness.EditorTools
{
    [InitializeOnLoad]
    static class MobileSettings
    {
        static MobileSettings() { EditorApplication.delayCall += () => EditorApplication.delayCall += Apply; }
        static void Apply()
        {
            try { Set(); } catch (System.Exception e) { Debug.Log("スマホ用の設定は手で入れてください：" + e.Message); }
        }
        static void Set()
        {
            if (PlayerSettings.defaultInterfaceOrientation == UIOrientation.AutoRotation && !PlayerSettings.allowedAutorotateToPortrait && PlayerSettings.statusBarHidden) return;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.statusBarHidden = true;
            Debug.Log("Sereness：スマホ用の設定（横画面だけ・上の帯を隠す）を入れました");
        }
    }
}
