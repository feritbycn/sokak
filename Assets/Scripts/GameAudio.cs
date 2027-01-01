using UnityEngine;

namespace StreetKings
{
    public static class GameAudio
    {
        static AudioSource crowd;
        static void At(AudioClip c, Vector3 p, float v) { if (c) AudioSource.PlayClipAtPoint(c, p, v); }
        public static void Kick(float v, Vector3 p) { if (StreetKingsAssets.Instance) At(StreetKingsAssets.Instance.kick, p, v); }
        public static void Save(Vector3 p) { if (StreetKingsAssets.Instance) At(StreetKingsAssets.Instance.save, p, .8f); }
        public static void Whistle() { if (StreetKingsAssets.Instance && Camera.main) At(StreetKingsAssets.Instance.whistle, Camera.main.transform.position, .6f); }
        public static void Crowd(float v = .25f) { StreetKingsAssets A = StreetKingsAssets.Instance; if (!A || !A.crowd) return; if (!crowd) { crowd = new GameObject("Seyirci").AddComponent<AudioSource>(); crowd.clip = A.crowd; crowd.loop = true; crowd.Play(); } crowd.volume = v; }
    }
}
