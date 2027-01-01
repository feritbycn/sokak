using UnityEngine;

namespace StreetKings
{
    /// <summary>Topun yolunu sarmal izleyen ejderha gövdesi (iki TrailRenderer + baş parçacıkları).</summary>
    public class DragonRibbon : MonoBehaviour
    {
        float t; Transform[] arm = new Transform[2]; Color c0;
        public void Begin(Vector3 p, Color a, Color b) { c0 = a; transform.position = p; for (int i = 0; i < 2; i++) { GameObject g = new GameObject("Govde" + i); g.transform.SetParent(transform, false); TrailRenderer r = g.AddComponent<TrailRenderer>(); r.time = .7f; r.widthCurve = AnimationCurve.Linear(0, .5f, 1, .02f); r.startColor = a; Color c = b; c.a = 0; r.endColor = c; if (StreetKingsAssets.Instance) r.sharedMaterial = StreetKingsAssets.Instance.trailMaterial; arm[i] = g.transform; } Destroy(gameObject, 2.2f); }
        void Update() { t += Time.deltaTime; BallController b = BallController.Instance; if (!b) return; transform.position = b.transform.position; Vector3 v = b.Velocity; if (v.sqrMagnitude > .1f) transform.rotation = Quaternion.LookRotation(v); for (int i = 0; i < 2; i++) { float k = t * 13 + i * Mathf.PI; arm[i].localPosition = new Vector3(Mathf.Cos(k), Mathf.Sin(k), 0) * Mathf.Lerp(.2f, .75f, t * 2); } }
    }
}
