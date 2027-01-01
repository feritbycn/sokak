using System.Collections.Generic;
using UnityEngine;

namespace StreetKings
{
    /// <summary>Kurulum aracının doldurduğu prefab/malzeme/ses listesi.</summary>
    public class StreetKingsAssets : ScriptableObject
    {
        public List<GameObject> playerPrefabs = new List<GameObject>();
        public GameObject ballPrefab;
        public Material particleMaterial, trailMaterial, groundMaterial, wallMaterial, lineMaterial, netMaterial;
        public AudioClip kick, whistle, crowd, save;
        static StreetKingsAssets inst;
        public static StreetKingsAssets Instance { get { if (!inst) inst = Resources.Load<StreetKingsAssets>("StreetKings/StreetKingsAssets"); return inst; } }
        public GameObject Prefab(string id) { foreach (var p in playerPrefabs) if (p && p.name == id) return p; return null; }
    }
}
