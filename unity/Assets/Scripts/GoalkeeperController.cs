using System.Collections.Generic;
using UnityEngine;

namespace StreetKings
{
    /// <summary>Topun kaleyi geçeceği noktayı hesaplar, elinin o noktaya o anda ulaşacağı klibi seçer. Yetişemezse kurtarış olmaz.</summary>
    public class GoalkeeperController : MonoBehaviour
    {
        static readonly string[] saves = { "DiveRight", "DiveLeft", "DiveTopRight", "DiveTopLeft", "DiveLowRight", "DiveLowLeft", "SaveOneHandRight", "SaveOneHandLeft", "SaveTwoHands", "SaveFoot", "SaveFootLeft", "Punch", "PickUp", "Smother" };
        FootballPlayer me; Vector3 goal; float facing, holdUntil, nextTry; bool diveEnded; public int Saves { get; private set; }
        public void Setup(FootballPlayer p, Vector3 goalCenter, float faceYaw) { me = p; goal = goalCenter; facing = faceYaw; me.Contacts.Made += delegate (ClipMeta c, int i) { if (c.category != "Goalkeeper") return; if (c.saveReach > 0 || c.name == "PickUp" || c.name == "Smother") { Saves++; GameAudio.Save(transform.position); } if (c.contacts[i].hold) holdUntil = Time.time + 1.6f; }; }
        Vector3 Fwd { get { return Quaternion.Euler(0, facing, 0) * Vector3.forward; } }

        void Update()
        {
            if (!me || !me.enabled || !me.CanPlay || me.Match == null || !me.Match.Playing) return; BallController b = BallController.Instance; me.Anim.LookTarget = b.transform;
            if (b.Held && b.Owner == me) { Distribute(b); return; } if (b.Held) return; if (me.Anim.Busy) { SecondEffort(b); return; }
            Vector3 p = b.Body.position, v = b.Velocity; float toward = -Vector3.Dot(v, Fwd); float ahead = Vector3.Dot(p - transform.position, Fwd);
            if (toward > 5 && ahead > .2f && Time.time > nextTry) { if (TrySave(b)) return; }
            float db = SK.FlatDistance(p, transform.position); FootballPlayer o = b.Owner;
            if (o && o.Team != me.Team && db < 5.5f && db > 1.6f && SK.FlatDistance(o.transform.position, p) < .9f && Random.value < Time.deltaTime * 1.2f) { me.StartAction("CloseAngle", Yaw(p - transform.position), false, null); return; }
            if (db < 1.6f && v.magnitude < 6 && (o == null || o.Team != me.Team)) { bool risky = o != null; if (me.StartAction(risky ? "Smother" : "PickUp", Yaw(p - transform.position), true, null)) { b.SetOwner(null); return; } }
            // açı kapatma: kale merkezi-top doğrusu üzerinde dur
            Vector3 dir = SK.Flat(p - goal); float far = dir.magnitude, step = Mathf.Lerp(.7f, 2.2f, Mathf.InverseLerp(20, 5, far)); Vector3 want = goal + dir.normalized * step; if (db < 4 && o == null && v.magnitude < 7) want = p;
            Vector3 d = SK.Flat(want - transform.position); me.Motor.DesiredVelocity = d.magnitude < .12f ? Vector3.zero : Vector3.ClampMagnitude(d * 3.2f, d.magnitude > 2 ? 5.5f : 2.4f); me.Motor.FaceDirection = SK.Flat(p - transform.position);
        }
        static float Yaw(Vector3 v) { return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }
        bool TrySave(BallController b)
        {
            float s = me.Motor.Scale, best = 99; string pick = null; float speed = 1; Quaternion inv = Quaternion.Inverse(Quaternion.Euler(0, facing, 0)); float maxWarp = Mathf.Lerp(.28f, .55f, me.Info.keeping); bool wait = false;
            foreach (string n in saves)
            {
                ClipMeta c = ClipLibrary.Get(n); if (c == null) continue; ContactMeta k = c.contacts[0]; foreach (float q in new[] { 1f, 1.25f, 1.5f, .85f })
                {
                    float t = k.t / q; Vector3 rel = inv * (b.Predict(t) - transform.position); Vector3 e = rel - k.Position * s; float flat = new Vector2(e.x, e.z).magnitude, high = Mathf.Abs(e.y); if (flat > maxWarp + .7f || high > .30f + (k.part == "hands" ? .1f : 0)) continue; float cost = flat + high * 1.4f + Mathf.Abs(q - 1) * .25f + (k.hold ? -.12f : 0) + (Mathf.Abs(rel.x) < .5f && c.saveReach > 1 ? .5f : 0); if (flat > maxWarp) { wait = true; continue; }
                    if (cost < best) { best = cost; pick = n; speed = q; }
                }
            }
            if (pick == null) { if (!wait) nextTry = Time.time + .04f; return false; } float reaction = Mathf.Lerp(.14f, .02f, me.Info.keeping); nextTry = Time.time + reaction; if (best > .35f && Random.value > me.Info.keeping) return false;
            diveEnded = false; return me.StartAction(pick, facing, true, delegate { Vector3 side = Quaternion.Euler(0, facing, 0) * new Vector3(ClipLibrary.Get(pick).contacts[0].x >= 0 ? 1 : -1, 0, 0); return side * Random.Range(4f, 7f) + Fwd * Random.Range(1.5f, 4f) + Vector3.up * Random.Range(.5f, 2.5f); }, 0, speed, null, maxWarp);
        }
        void SecondEffort(BallController b)
        {
            ClipMeta c = me.Anim.Current; if (diveEnded || c == null || !c.name.StartsWith("Dive") && !c.name.StartsWith("SaveOne") || me.Anim.ActionTime < .9f || me.Anim.ActionTime > 1.2f) return; Vector3 r = transform.InverseTransformPoint(b.Predict(.42f)); if (r.y > .5f || SK.Flat(r).magnitude > 1.7f || b.Velocity.magnitude > 8) return; diveEnded = true; me.ForceAction("SecondEffort", r.x >= 0 ? facing : facing, null); me.Contacts.Begin(ClipLibrary.Get("SecondEffort"), null, 0);
        }
        void Distribute(BallController b)
        {
            me.Motor.DesiredVelocity = Vector3.zero; me.Motor.FaceDirection = Fwd; if (me.Anim.Busy && me.Anim.Current.name != "HoldChest") return; if (me.Anim.Current == null) { me.ForceAction("HoldChest", facing, null); return; } if (Time.time < holdUntil || me.IsHuman) return; Release(Random.value < .65f);
        }
        public void Release(bool throwIt)
        {
            BallController b = BallController.Instance; if (!b.Held || b.Owner != me) return; List<FootballPlayer> mates = me.Match.Mates(me); FootballPlayer to = me.Passing.BestReceiver(Fwd, mates, me.Match.Opponents(me)); if (!to) return; me.Anim.Stop(.1f); Vector3 d = SK.Flat(to.transform.position - transform.position); float T = throwIt ? Mathf.Clamp(d.magnitude / 12, .5f, 1.3f) : 1.5f;
            me.StartAction(throwIt ? "ThrowPass" : "Punt", Yaw(d), false, delegate { to.Passing.PrepareReceive(T + .6f); b.SetOwner(null); return SK.Ballistic(b.Body.position, to.transform.position + SK.Flat(to.Motor.Velocity) * T + Vector3.up * .3f, T, false); });
        }
    }
}
