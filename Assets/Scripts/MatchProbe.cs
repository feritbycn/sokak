using System.IO;
using System.Text;
using UnityEngine;

namespace StreetKings
{
    /// <summary>Oynanan maçı ölçer ve rapor yazar: temassız vuruş, ayak kayması, iç içe geçme, kare hızı. Android'de de çalışır.</summary>
    public class MatchProbe : MonoBehaviour
    {
        public float seconds = 90; MatchManager m; float t, worst = 1, sum; int frames, kicks, bad, overlap, samples; float slide; bool hooked, done; Vector3 lastV; float lastTouch;
        void Update()
        {
            if (done) return; if (!m) { m = FindAny(); return; } BallController b = BallController.Instance; if (!b) return; if (!hooked) { hooked = true; b.Touched += delegate (FootballPlayer p) { kicks++; lastTouch = Time.time; if (p && SK.FlatDistance(p.transform.position, b.Body.position) > 1.6f * p.Motor.Scale + 1.0f) bad++; }; }
            if (!m.Playing) return; t += Time.unscaledDeltaTime; frames++; sum += Time.unscaledDeltaTime; worst = Mathf.Max(worst == 1 ? 0 : worst, Time.unscaledDeltaTime); FootballPlayer[] a = new FootballPlayer[8]; int n = 0; foreach (var q in m.Squads) foreach (var p in q) if (n < 8) a[n++] = p; for (int i = 0; i < n; i++) { if (a[i].Feet) slide = Mathf.Max(slide, a[i].Feet.MaxSlideError); for (int j = i + 1; j < n; j++) { samples++; if (a[i].CanPlay && a[j].CanPlay && SK.FlatDistance(a[i].transform.position, a[j].transform.position) < .3f) overlap++; } } if (t > seconds) Report();
        }
        static MatchManager FindAny() { return SKFind.Match(); }
        void Report()
        {
            done = true; StringBuilder s = new StringBuilder("STREET KINGS ÖLÇÜM RAPORU\n"); s.AppendLine("Cihaz: " + SystemInfo.deviceModel + " / " + SystemInfo.graphicsDeviceName + " / " + Screen.width + "x" + Screen.height); s.AppendLine("Ortalama FPS: " + (frames / Mathf.Max(.01f, sum)).ToString("0.0") + "   En kötü kare: " + (worst * 1000).ToString("0.0") + " ms"); s.AppendLine("Top teması: " + kicks + "   uzak (temassız) temas: " + bad); s.AppendLine("En büyük ayak kilidi hatası: " + (slide * 100).ToString("0.0") + " cm"); s.AppendLine("İç içe geçme oranı: %" + (100f * overlap / Mathf.Max(1, samples)).ToString("0.00")); string p = Path.Combine(Application.persistentDataPath, "StreetKingsRapor.txt"); File.WriteAllText(p, s.ToString()); Debug.Log(s + p);
        }
    }
}
