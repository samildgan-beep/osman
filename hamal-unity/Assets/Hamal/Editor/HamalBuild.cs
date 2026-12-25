#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Proje ilk açıldığında renk uzayını ayarlar ve boş ana sahneyi oluşturur. Menü: Hamal.
[InitializeOnLoad]
public static class HamalBuild
{
    const string Scene = "Assets/Scenes/Main.unity";
    static HamalBuild() { EditorApplication.delayCall += Setup; }

    static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
        if (PlayerSettings.productName != "Hamal") { PlayerSettings.productName = "Hamal"; PlayerSettings.companyName = "Hamal"; PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; }
        if (!EnsureScene(false)) return;
        if (EditorBuildSettings.scenes.Length == 0) EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
    }

    /// Boş ana sahne yoksa oluşturur. Kaydedilmemiş adsız sahne açıkken Unity yanına sahne eklemeye izin vermez;
    /// o durumda adsız sahnenin yerine geçer, ama içinde kaydedilmemiş değişiklik varsa (replace değilse) dokunmaz.
    static bool EnsureScene(bool replace)
    {
        if (File.Exists(Scene)) return true;
        bool untitled = false, dirty = false;
        for (int i = 0; i < EditorSceneManager.sceneCount; i++) { var o = EditorSceneManager.GetSceneAt(i); untitled |= string.IsNullOrEmpty(o.path); dirty |= o.isDirty; }
        if (untitled && dirty && !replace) return false;
        Directory.CreateDirectory("Assets/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, untitled ? NewSceneMode.Single : NewSceneMode.Additive);
        bool ok = EditorSceneManager.SaveScene(s, Scene); if (!untitled) EditorSceneManager.CloseScene(s, true); return ok;
    }

    [MenuItem("Hamal/Oynat")] static void Play() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() && EnsureScene(true)) { EditorSceneManager.OpenScene(Scene); EditorApplication.isPlaying = true; } }
    [MenuItem("Hamal/Windows sürümü al")] static void Win() { Build(BuildTarget.StandaloneWindows64, "Build/Windows/Hamal.exe"); }
    [MenuItem("Hamal/Android APK al")] static void Apk() { PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.hamal.oyun"); Build(BuildTarget.Android, "Build/Android/Hamal.apk"); }
    [MenuItem("Hamal/Kaydı sil")] static void Wipe() { if (EditorUtility.DisplayDialog("Hamal", "Oyun kaydı silinsin mi?", "Sil", "Vazgeç")) foreach (var e in new[] { "", ".bak" }) File.Delete(Path.Combine(Application.persistentDataPath, "hamal.json" + e)); }

    static void Build(BuildTarget t, string path)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() || !EnsureScene(true)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)); var r = BuildPipeline.BuildPlayer(new[] { Scene }, path, t, BuildOptions.None);
        if (r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path); else Debug.LogError("Sürüm alınamadı: " + r.summary.totalErrors + " hata");
    }
}
#endif
