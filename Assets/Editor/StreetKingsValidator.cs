using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace StreetKings.EditorTools
{
    public static class StreetKingsValidator
    {
        [MenuItem("Street Kings/Doğrula", priority = 10)]
        public static void Run() { Check(); }
        /// <returns>hata sayısı</returns>
        public static int Check()
        {
            StringBuilder s = new StringBuilder("STREET KINGS DOĞRULAMA\n"); int e = 0; StreetKingsAssets a = Resources.Load<StreetKingsAssets>("StreetKings/StreetKingsAssets"); int pf = a ? a.playerPrefabs.Count(x => x) : 0; Line(s, pf == 48, "Karakter prefabı " + pf + "/48", ref e); int av = 0, lod = 0, mat = 0;
            if (a) foreach (GameObject g in a.playerPrefabs) { if (!g) continue; Animator n = g.GetComponent<Animator>(); if (n && n.avatar && n.avatar.isValid && n.avatar.isHuman && n.runtimeAnimatorController) av++; LODGroup l = g.GetComponent<LODGroup>(); if (l && l.lodCount == 4) lod++; if (g.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterials.All(m => m))) mat++; }
            Line(s, av == 48, "Geçerli Humanoid avatar " + av + "/48", ref e); Line(s, lod == 48, "LOD0-3 " + lod + "/48", ref e); Line(s, mat == 48, "Eksiksiz malzeme " + mat + "/48", ref e);
            foreach (string n in new[] { "SK_Field", "SK_Keeper" }) { AnimatorController c = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Controllers/" + n + ".controller"); int st = 0, bad = 0; if (c) foreach (AnimatorControllerLayer l in c.layers) foreach (ChildAnimatorState q in l.stateMachine.states) { st++; if (q.state.name != "Empty" && !Has(q.state.motion)) { bad++; s.AppendLine("   boş motion: " + q.state.name); } } Line(s, c && bad == 0 && st > 100, n + ": " + st + " durum, boş motion " + bad, ref e); }
            int clips = 0, empty = 0; foreach (ClipMeta m in ClipLibrary.All) { clips++; AnimationClip c = StreetKingsBuilder.Clip(m.name); if (!c || c.length < .1f || !c.isHumanMotion) { empty++; s.AppendLine("   sorunlu klip: " + m.name); } } Line(s, empty == 0, "Klip " + clips + ", sorunlu " + empty, ref e); s.AppendLine(e == 0 ? "SONUÇ: TAMAM" : "SONUÇ: " + e + " HATA"); if (e == 0) Debug.Log(s.ToString()); else Debug.LogError(s.ToString()); System.IO.File.WriteAllText("StreetKingsDogrulama.txt", s.ToString()); return e;
        }
        static void Line(StringBuilder s, bool ok, string t, ref int e) { s.AppendLine((ok ? "[OK]   " : "[HATA] ") + t); if (!ok) e++; }
        static bool Has(Motion m) { if (!m) return false; BlendTree b = m as BlendTree; return !b || b.children.Length > 0 && b.children.All(c => Has(c.motion)); }
    }
}
