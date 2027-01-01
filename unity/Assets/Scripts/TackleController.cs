using UnityEngine;

namespace StreetKings
{
    /// <summary>Müdahale seçimi ve fiziksel çarpışma çözümü (kuvvet = kütle x bağıl hız x açı / denge).</summary>
    public class TackleController : MonoBehaviour
    {
        FootballPlayer me; float lastBump, cooldown;
        public void Setup(FootballPlayer p) { me = p; me.Contacts.Made += OnMade; GetComponent<AnimationEventReceiver>().Hit += OnHit; }
        public bool Tackle(FootballPlayer foe, bool slide)
        {
            if (!me.CanAct || Time.time < cooldown) return false; BallController b = BallController.Instance; Vector3 rel = transform.InverseTransformPoint(b.Predict(.3f)); float d = SK.Flat(rel).magnitude, yaw = Yaw(b.Predict(.3f) - transform.position); cooldown = Time.time + .5f; string n;
            if (b.Body.position.y > 1.5f) n = "AerialDuel"; else if (slide || d > 1.5f) n = "SlideTackle"; else if (b.Velocity.magnitude > 9 && !b.Owner) n = Mathf.Abs(rel.x) > .4f ? "Intercept" : "BlockShot"; else if (foe && SK.FlatDistance(foe.transform.position, transform.position) < .9f && Mathf.Abs(rel.x) < .3f && Random.value < .3f) n = "ShoulderCharge"; else n = d < .7f ? "StandTackle" : rel.x > 0 ? "TackleRight" : "TackleLeft";
            if (foe && foe.Skills.TryBreak(me, 0)) b.SetOwner(null);
            bool ok = me.StartAction(n, yaw, ClipLibrary.Get(n).HasContact, null); if (!ok && ClipLibrary.Get(n).HasContact) ok = me.StartAction(n, yaw, false, null); if (ok) me.SpendStamina(.05f); return ok;
        }
        public bool StepInFront() { return me.StartAction("StepInFront", me.Motor.Yaw, false, null); }
        static float Yaw(Vector3 v) { return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }
        void OnMade(ClipMeta c, int i) { if (c.category == "Tackling") { BallController.Instance.SetOwner(null); } }
        void OnHit(string n) { if (!me.Match) return; foreach (FootballPlayer f in me.Match.Opponents(me)) if (SK.FlatDistance(f.transform.position, transform.position) < 1.0f) f.Tackling.ReceiveHit(me, 1.25f); }
        void OnCollisionEnter(Collision c)
        {
            FootballPlayer o = c.collider.GetComponentInParent<FootballPlayer>(); if (!o || o == me || Time.time - lastBump < .5f) return; lastBump = Time.time; bool slide = o.Anim.Current != null && o.Anim.Current.name == "SlideTackle"; if (o.Team == me.Team && !slide) return; ReceiveHit(o, slide ? 1.9f : .8f);
        }
        public void ReceiveHit(FootballPlayer by, float gain)
        {
            if (me.Motor.Mode == DriveMode.Ragdoll || me.Anim.Current != null && (me.Anim.Current.category == "Recovery" || me.Anim.Current.name.StartsWith("Fall"))) return;
            Vector3 dir = SK.Flat(transform.position - by.transform.position).normalized; float rel = Mathf.Max(0, Vector3.Dot(by.Motor.Velocity - me.Motor.Velocity, dir)), side = Mathf.Lerp(1, 1.35f, Mathf.Abs(Vector3.Dot(dir, transform.right)));  // yandan darbe dengeyi daha çok bozar
            float force = by.Info.mass * rel * side * gain / Mathf.Max(40, me.Info.mass), balance = Mathf.Lerp(2.6f, 5.2f, me.Info.strength) * Mathf.Lerp(1, .7f, me.Fatigue) * (me.Anim.Busy ? .8f : 1); float r = force / balance; if (r < .55f) { me.Motor.AddImpulse(dir * force * .35f); return; }
            BallController b = BallController.Instance; if (b.Owner == me) b.SetOwner(null); me.Contacts.Cancel(); bool front = Vector3.Dot(dir, transform.forward) > 0;                                                                  // itiş yönü: öne mi arkaya mı
            if (me.Info.Role == Position.Goalkeeper && r >= .95f && r < 1.5f) { me.ForceAction("GKFall", me.Motor.Yaw, delegate { me.ForceAction("GKGetUp", me.Motor.Yaw, null, .03f); }); return; }
            if (r < .95f) me.ForceAction(front ? "LoseBalance" : "StumbleBack", me.Motor.Yaw, null);
            else if (r < 1.5f) me.ForceAction(front ? (me.Motor.Velocity.magnitude > 5 ? "Roll" : "FallFront") : "FallBack", me.Motor.Yaw, delegate { if (me.Anim.Current == null && me.LastForced.StartsWith("Fall")) me.ForceAction(front ? "GetUpFront" : "GetUpBack", me.Motor.Yaw, null, .02f); });
            else me.Ragdoll.Enable(dir * force * .55f + Vector3.up * .9f);
        }
    }
}
