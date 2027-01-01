using UnityEngine;

namespace StreetKings
{
    /// <summary>Oyun kamerası, gol takibi ve özel güç için sinematik yörünge (referanstaki yakın plan dönüş).</summary>
    [DefaultExecutionOrder(300)]
    public class MatchCamera : MonoBehaviour
    {
        public static MatchCamera Instance { get; private set; }
        public Vector3 offset = new Vector3(0, 7.2f, -9.6f);
        FootballPlayer hero; float until, began, dur, contact, shake, followUntil; PowerType type; Vector3 vel; bool cine; Camera cam;
        void Awake() { Instance = this; cam = GetComponent<Camera>(); }
        void OnDisable() { Time.timeScale = 1; }
        public void Shake(float v) { shake = Mathf.Max(shake, v); }
        public void Follow(FootballPlayer p, float t) { hero = p; followUntil = Time.time + t; cine = false; Time.timeScale = 1; }
        public void Cinematic(FootballPlayer p, ClipMeta c, PowerType t) { hero = p; cine = true; began = 0; dur = c.duration; contact = c.contacts[c.contacts.Length - 1].t; type = t; }
        public Vector3 Orient(Vector3 m) { Vector3 f = SK.Flat(transform.forward).normalized; if (cine || Time.time < followUntil) f = Vector3.forward; return f * m.z + Vector3.Cross(Vector3.up, f) * m.x; }
        void LateUpdate()
        {
            BallController b = BallController.Instance; if (!b) return; Vector3 pos, look; float smooth = .16f;
            if (cine && hero)
            {
                began = hero.Anim.Current != null ? hero.Anim.ActionTime : dur; float k = began / contact; if (k > 1.25f || hero.Anim.Current == null) { cine = false; Time.timeScale = 1; return; } Time.timeScale = k > .78f && k < 1.06f ? .32f : 1; float a = type == PowerType.Dragon ? Mathf.Lerp(150, 60, k) : type == PowerType.Tornado ? Mathf.Lerp(200, 20, k) : type == PowerType.Meteor ? Mathf.Lerp(160, 110, k) : Mathf.Lerp(-150, -40, k);
                float r = Mathf.Lerp(3.4f, 2.5f, k), h = type == PowerType.Meteor ? Mathf.Lerp(1, .35f, k) : type == PowerType.Dragon ? .6f : Mathf.Lerp(1.5f, .7f, k); pos = hero.transform.position + Quaternion.Euler(0, hero.ActionYaw + a, 0) * Vector3.forward * r + Vector3.up * h; look = hero.transform.position + Vector3.up * (type == PowerType.Dragon || type == PowerType.Meteor ? 1.3f : .95f); smooth = .05f; pos.x = Mathf.Clamp(pos.x, -8.4f, 8.4f); pos.z = Mathf.Clamp(pos.z, -14.4f, 14.4f);
            }
            else if (hero && Time.time < followUntil) { float a = Time.time * 22; pos = hero.transform.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 4.2f + Vector3.up * 1.7f; pos.x = Mathf.Clamp(pos.x, -8.4f, 8.4f); pos.z = Mathf.Clamp(pos.z, -14.4f, 14.4f); look = hero.transform.position + Vector3.up * .95f; smooth = .25f; }
            else { Vector3 f = b.transform.position; f.y = 0; f.x *= .75f; pos = f + offset; pos.z = Mathf.Max(pos.z, -22); look = f + Vector3.up * .5f + Vector3.forward * 1.5f; }
            transform.position = Vector3.SmoothDamp(transform.position, pos, ref vel, smooth, 200, Time.unscaledDeltaTime); Quaternion q = Quaternion.LookRotation(look - transform.position); transform.rotation = Quaternion.Slerp(transform.rotation, q, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime)); if (shake > .001f) { transform.position += Random.insideUnitSphere * shake * .3f; shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * .8f); } if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, cine ? 46 : 52, .1f);
        }
    }
}
