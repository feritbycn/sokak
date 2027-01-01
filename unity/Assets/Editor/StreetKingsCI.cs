using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StreetKings.EditorTools
{
    /// <summary>GitHub Actions girişi: projeyi kurar, doğrular, APK ve AAB üretir. Hata varsa derleme başarısız olur.</summary>
    public static class StreetKingsCI
    {
        const string Settings = "ci_ayar.txt";   // iş akışı yazar ve siler; repoya girmez
        static string Env(string n)
        {
            if (File.Exists(Settings)) foreach (string l in File.ReadAllLines(Settings)) if (l.StartsWith(n + "=")) return l.Substring(n.Length + 1);
            return Environment.GetEnvironmentVariable(n) ?? "";
        }
        public static void Build()
        {
            try
            {
                StreetKingsBuilder.BuildAll(); int e = StreetKingsValidator.Check(); if (e > 0) throw new Exception("Doğrulama " + e + " hata buldu; ayrıntı StreetKingsDogrulama.txt");
                int run; int.TryParse(Env("SK_BUILD_NUMBER"), out run); run = Mathf.Max(1, run);
                PlayerSettings.companyName = "feritbycn"; PlayerSettings.productName = "Street Kings"; PlayerSettings.bundleVersion = "1.0." + run; PlayerSettings.Android.bundleVersionCode = run;
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.feritbycn.streetkings"); PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7; PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                string ks = Env("SK_KEYSTORE_PATH"); bool signed = ks != "" && File.Exists(ks); PlayerSettings.Android.useCustomKeystore = signed;
                if (signed) { PlayerSettings.Android.keystoreName = Path.GetFullPath(ks); PlayerSettings.Android.keystorePass = Env("SK_KEYSTORE_PASS"); PlayerSettings.Android.keyaliasName = Env("SK_KEY_ALIAS"); PlayerSettings.Android.keyaliasPass = Env("SK_KEY_PASS"); }
                Directory.CreateDirectory("build/Android"); Make(false, "build/Android/StreetKings.apk"); Make(true, "build/Android/StreetKings.aab"); Debug.Log("Derleme tamam. İmza: " + (signed ? "kendi anahtarınız" : "test anahtarı (Play Store kabul etmez)"));
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception x) { Debug.LogException(x); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
        }
        static void Make(bool aab, string path)
        {
            EditorUserBuildSettings.buildAppBundle = aab; BuildPlayerOptions o = new BuildPlayerOptions(); o.scenes = new[] { "Assets/Scenes/CharacterSelect.unity", "Assets/Scenes/Match.unity" }; o.locationPathName = path; o.target = BuildTarget.Android; o.targetGroup = BuildTargetGroup.Android; o.options = BuildOptions.None;
            BuildReport r = BuildPipeline.BuildPlayer(o); if (r.summary.result != BuildResult.Succeeded) throw new Exception(path + " üretilemedi: " + r.summary.result + ", hata " + r.summary.totalErrors);
        }
    }
}
