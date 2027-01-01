using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StreetKings
{
    [Serializable] public class ContactMeta
    {
        public float t; public string part; public float x, y, z, ox, oy, oz; public bool hold, air;
        public Vector3 Position { get { return new Vector3(x, y, z); } }   // klip başlangıç uzayı
        public Vector3 OutVelocity { get { return new Vector3(ox, oy, oz); } }
        public bool RightSide { get { return part.StartsWith("r"); } }
    }

    [Serializable] public class ClipMeta
    {
        public string name, title, category; public float duration; public int fps, frames; public bool loop, slide;
        public float velX, velZ; public float[] rootT, rootX, rootZ, rootYaw; public ContactMeta[] contacts;
        public float[] plantR, plantL; public float power, saveReach, saveHeight, hitTime; public float[] touchPhase; public string[] touchPart;

        /// <summary>Kök yörüngesi: xy = (sağ, ileri), z = yaw derece. Tek yer değiştirme kaynağı budur.</summary>
        public Vector3 Root(float t)
        {
            int n = rootT == null ? 0 : rootT.Length;
            if (n == 0) return Vector3.zero;
            if (t <= rootT[0]) return new Vector3(rootX[0], rootZ[0], rootYaw[0]);
            for (int i = 1; i < n; i++)
                if (t <= rootT[i])
                {
                    float k = Mathf.InverseLerp(rootT[i - 1], rootT[i], t);
                    return new Vector3(Mathf.Lerp(rootX[i - 1], rootX[i], k), Mathf.Lerp(rootZ[i - 1], rootZ[i], k), Mathf.Lerp(rootYaw[i - 1], rootYaw[i], k));
                }
            return new Vector3(rootX[n - 1], rootZ[n - 1], rootYaw[n - 1]);
        }
        public bool Planted(bool right, float t)
        {
            float[] w = right ? plantR : plantL;
            if (w == null) return false;
            for (int i = 0; i + 1 < w.Length; i += 2) if (t >= w[i] && t <= w[i + 1]) return true;
            return false;
        }
        public bool HasContact { get { return contacts != null && contacts.Length > 0; } }
    }

    [Serializable] class ClipDb { public float referenceLegHeight = 0; public ClipMeta[] clips = null; }

    public static class ClipLibrary
    {
        static Dictionary<string, ClipMeta> map; static float refLeg = .861f;
        static void Load()
        {
            map = new Dictionary<string, ClipMeta>();
            TextAsset a = Resources.Load<TextAsset>("StreetKings/ClipLibrary");
            if (a == null) { Debug.LogError("ClipLibrary.json bulunamadı"); return; }
            ClipDb db = JsonUtility.FromJson<ClipDb>(a.text); refLeg = db.referenceLegHeight;
            foreach (ClipMeta c in db.clips) map[c.name] = c;
        }
        public static float ReferenceLegHeight { get { if (map == null) Load(); return refLeg; } }
        public static ClipMeta Get(string n) { if (map == null) Load(); ClipMeta c; return map.TryGetValue(n, out c) ? c : null; }
        public static IEnumerable<ClipMeta> All { get { if (map == null) Load(); return map.Values; } }
    }

    public enum Position { Goalkeeper, Defender, Midfielder, Forward }

    [Serializable] public class PlayerInfo
    {
        public string team, teamFolder, player, id; public int position, number, power; public float height, legHeight, mass;
        public float speed, agility, strength, shooting, passing, dribbling, defending, keeping; public string style; public string[] materials;
        public Position Role { get { return (Position)position; } }
    }
    [Serializable] class RosterDb { public PlayerInfo[] players = null; }

    public static class Roster
    {
        static PlayerInfo[] list;
        public static PlayerInfo[] All
        {
            get
            {
                if (list == null) { TextAsset a = Resources.Load<TextAsset>("StreetKings/Roster"); list = a ? JsonUtility.FromJson<RosterDb>(a.text).players : new PlayerInfo[0]; }
                return list;
            }
        }
        public static List<string> Teams { get { var r = new List<string>(); foreach (var p in All) if (!r.Contains(p.teamFolder)) r.Add(p.teamFolder); return r; } }
        public static List<PlayerInfo> Team(string folder) { var r = new List<PlayerInfo>(); foreach (var p in All) if (p.teamFolder == folder) r.Add(p); return r; }
        public static PlayerInfo Find(string id) { foreach (var p in All) if (p.id == id) return p; return null; }
    }

    public static class SK
    {
        public const float BallRadius = .11f;
        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        public static float FlatDistance(Vector3 a, Vector3 b) { return Flat(a - b).magnitude; }
        public static Vector3 GetVel(Rigidbody b)
        {
#if UNITY_6000_0_OR_NEWER
            return b.linearVelocity;
#else
            return b.velocity;
#endif
        }
        public static void SetVel(Rigidbody b, Vector3 v)
        {
            if (b.isKinematic) return;
#if UNITY_6000_0_OR_NEWER
            b.linearVelocity = v;
#else
            b.velocity = v;
#endif
        }
        /// <summary>Topu T saniyede a'dan b'ye götüren ilk hız.</summary>
        public static Vector3 Ballistic(Vector3 a, Vector3 b, float T, bool ground)
        {
            T = Mathf.Max(T, .03f); Vector3 v = (b - a) / T;
            if (ground)
            {
                Vector3 f = Flat(b - a); float s = f.magnitude; v = s < 1e-4f ? Vector3.zero : f / s * ((s + .5f * BallController.RollDecel * T * T) / T);
                if (s < .5f * BallController.RollDecel * T * T * .5f) v = f / T; v.y = 0; return v;
            }
            v.y += -.5f * Physics.gravity.y * T; return v;
        }
        /// <summary>İki kemikli analitik IK. Diz/dirsek yalnızca kutup yönünde bükülür.</summary>
        public static void TwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole, float w)
        {
            if (w <= 0.001f || !a || !b || !c) return;
            Quaternion cr = c.rotation; target = Vector3.Lerp(c.position, target, w);
            float l1 = Vector3.Distance(a.position, b.position), l2 = Vector3.Distance(b.position, c.position);
            Vector3 d = target - a.position; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .001f, (l1 + l2) * .998f); if (d.sqrMagnitude < 1e-8f) return;
            Vector3 n = d.normalized, p = Vector3.ProjectOnPlane(pole, n).normalized; if (p.sqrMagnitude < .1f) return;
            float cs = Mathf.Clamp((l1 * l1 + L * L - l2 * l2) / (2 * l1 * L), -1, 1);
            Vector3 k = a.position + n * (cs * l1) + p * (Mathf.Sqrt(1 - cs * cs) * l1), e = a.position + n * L;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, k - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, e - b.position) * b.rotation;
            c.rotation = cr;
        }
    }

    public static class SKFind
    {
        public static MatchManager Match()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<MatchManager>();
#else
            return Object.FindObjectOfType<MatchManager>();
#endif
        }
    }
}
