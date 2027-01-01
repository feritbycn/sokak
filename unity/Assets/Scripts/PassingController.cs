using System.Collections.Generic;
using UnityEngine;

namespace StreetKings
{
    public class PassingController : MonoBehaviour
    {
        FootballPlayer me; float receiveUntil; bool controlling;
        public void Setup(FootballPlayer p) { me = p; }
        public FootballPlayer BestReceiver(Vector3 dir, List<FootballPlayer> mates, List<FootballPlayer> foes)
        {
            FootballPlayer best = null; float bs = -99; foreach (FootballPlayer m in mates)
            {
                if (m == me || !m.CanPlay) continue; Vector3 d = SK.Flat(m.transform.position - transform.position); float L = d.magnitude; if (L < 2) continue; float s = dir.sqrMagnitude > .05f ? Vector3.Dot(dir.normalized, d / L) * 3 : 1; s -= L * .05f; if (m.Info.Role == Position.Goalkeeper) s -= 1.5f;
                foreach (FootballPlayer f in foes) { float t = Mathf.Clamp01(Vector3.Dot(SK.Flat(f.transform.position - transform.position), d) / (L * L)); if (SK.FlatDistance(f.transform.position, transform.position + d * t) < 1.1f) s -= 1.6f; }
                if (s > bs) { bs = s; best = m; }
            }
            return best;
        }
        bool Blocked(Vector3 a, Vector3 b, List<FootballPlayer> foes) { Vector3 d = SK.Flat(b - a); foreach (FootballPlayer f in foes) { float t = Mathf.Clamp01(Vector3.Dot(SK.Flat(f.transform.position - a), d) / Mathf.Max(.1f, d.sqrMagnitude)); if (t > .05f && SK.FlatDistance(f.transform.position, a + d * t) < .8f) return true; } return false; }

        public bool Pass(FootballPlayer to, List<FootballPlayer> foes, bool through = false, bool lob = false, string forced = null)
        {
            if (!to || !me.CanAct) return false; BallController b = BallController.Instance; Vector3 rel = SK.Flat(to.transform.position - transform.position); float d = rel.magnitude, ang = Vector3.SignedAngle(transform.forward, rel, Vector3.up), h = b.Predict(.3f).y; string n = forced;
            bool blocked = Blocked(transform.position, to.transform.position, foes);
            if (n == null)
            {
                if (h > 1.45f) n = Mathf.Abs(ang) > 120 ? "PassBicycle" : "PassHead"; else if (h > .95f) n = "PassChest"; else if (h > .3f) n = "PassVolley";
                else if (Mathf.Abs(ang) > 135) n = "PassHeel"; else if (lob || blocked) n = d > 12 ? "PassLong" : "PassLofted"; else if (through) n = "PassThrough"; else if (b.Velocity.magnitude > 4.5f && b.Owner != me) n = "PassOneTouch"; else if (ang > 35 && ang < 80) n = me.Info.passing > .7f ? "PassNoLook" : "PassOutside"; else n = d > 9 ? "PassGround" : "PassShort";
            }
            float yaw = Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg; if (n == "PassHeel" || n == "PassBicycle") yaw += 180; if (n == "PassNoLook" || n == "PassOutside") yaw -= 32; bool air = n == "PassLong" || n == "PassLofted" || n == "PassBicycle"; float T = air ? Mathf.Clamp(d / 11f, .6f, 1.6f) : Mathf.Clamp(d / Mathf.Lerp(10, 14, d / 20), .25f, 1.6f);
            bool ok = me.StartAction(n, yaw, true, delegate
            {
                Vector3 goal = to.transform.position + SK.Flat(to.Motor.Velocity) * T * (through ? 1.35f : .9f) + (through ? to.transform.forward * 1.6f : Vector3.zero); float e = (1 - me.Info.passing) * d * .06f; goal += new Vector3(Random.Range(-e, e), 0, Random.Range(-e, e)); goal.y = air ? .35f : SK.BallRadius;
                to.Passing.PrepareReceive(T + .6f); return SK.Ballistic(b.Body.position, goal, T, !air && h < .3f);
            });
            if (ok) b.SetOwner(null); return ok;
        }
        /// <summary>Duvar pası: topu duvardan sektirir.</summary>
        public bool WallPass(Vector3 wallPoint) { Vector3 r = SK.Flat(wallPoint - transform.position); return me.StartAction("PassWall", Mathf.Atan2(r.x, r.z) * Mathf.Rad2Deg - 40, true, delegate { return SK.Ballistic(BallController.Instance.Body.position, wallPoint + Vector3.up * .3f, r.magnitude / 13, false); }); }
        public void PrepareReceive(float t) { receiveUntil = Time.time + t; controlling = false; }
        public bool Receiving { get { return Time.time < receiveUntil; } }

        /// <summary>Alıcı, top gelmeden önce varış noktasına gider.</summary>
        public Vector3 ReceivePoint()
        {
            BallController b = BallController.Instance; Vector3 best = b.Body.position; float bd = 99; for (float t = .1f; t < 1.5f; t += .1f) { Vector3 p = b.Predict(t); if (p.y > 1.9f) continue; float need = SK.FlatDistance(p, transform.position) / me.Motor.MaxSpeed - t; float s = Mathf.Max(0, need) * 8 + t; if (s < bd) { bd = s; best = p; } } return best;
        }
        void Update()
        {
            if (!Receiving || controlling || !me.CanAct) return; BallController b = BallController.Instance; if (b.Held || b.Owner) { receiveUntil = 0; return; } Vector3 v = b.Velocity; if (v.magnitude < 3) return;
            // gelen topun yüksekliğine göre ilk kontrol
            for (float t = .2f; t <= .36f; t += .04f)
            {
                Vector3 p = b.Predict(t); if (SK.FlatDistance(p, transform.position) > .75f) continue; float h = p.y / me.Motor.Scale; string n = h < .22f ? (v.magnitude > 9 ? "ControlSole" : "ControlFoot") : h < .85f ? "ControlKnee" : h < 1.4f ? "ControlChest" : h < 1.95f ? "ControlHead" : null; if (n == null) return;
                float yaw = Mathf.Atan2(-v.x, -v.z) * Mathf.Rad2Deg; if (me.StartAction(n, yaw, true, null)) { controlling = true; receiveUntil = 0; } return;
            }
        }
    }
}
