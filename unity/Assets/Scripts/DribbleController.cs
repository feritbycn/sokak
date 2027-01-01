using UnityEngine;

namespace StreetKings
{
    /// <summary>Koşu döngüsünün doğru fazında, doğru ayakla dokunur. Dokunuşlar arasında top serbestçe yuvarlanır.</summary>
    public class DribbleController : MonoBehaviour
    {
        FootballPlayer me; float lastPhase; int cycle; bool wasFast; public float MaxControl { get; private set; }
        public float LastTouchDistance { get; private set; }
        public void Setup(FootballPlayer p) { me = p; MaxControl = Mathf.Lerp(1.7f, 2.5f, p.Info.dribbling); }
        /// <summary>Hıza göre hedef açılma: koşuda 0,30-0,70 m; sprintte 0,80-1,80 m.</summary>
        public float LeadDistance(float v) { float skill = me.Info.dribbling; return v < 5.6f ? Mathf.Lerp(.30f, .70f, v / 5.6f) * Mathf.Lerp(1.05f, .9f, skill) : Mathf.Lerp(.85f, 1.8f, Mathf.InverseLerp(5.6f, 8.4f, v)) * Mathf.Lerp(1f, .8f, skill); }

        void Update()
        {
            BallController b = BallController.Instance; if (!me || !b || b.Held) return; float d = SK.FlatDistance(b.Body.position, transform.position); me.Anim.SetDribbling(b.Owner == me, transform.InverseTransformPoint(b.Body.position).x);
            if (b.Owner == me)
            {
                if (d > MaxControl || b.Body.position.y > 1.5f && !me.Anim.Busy) { b.SetOwner(null); return; }            // fazla açıldı: sahiplik biter
                if (me.Anim.Busy || me.Motor.Mode != DriveMode.Locomotion) { lastPhase = -1; return; } Dribble(b, d); return;
            }
            bool free = b.Owner == null, mine = me.CanPlay && !me.Anim.Busy;
            if (!mine || Time.time - b.LastTouchTime < .22f && b.LastTouch == me) return;
            bool steal = b.Owner && b.Owner.Team != me.Team && !b.Owner.Anim.Busy && d < .42f && SK.FlatDistance(b.Body.position, b.Owner.transform.position) > .75f; // araya girme
            if ((free || steal) && d < .75f && b.Body.position.y < .45f && (b.Velocity - SK.Flat(me.Motor.Velocity)).magnitude < 7.5f) { b.SetOwner(me); cycle = 0; lastPhase = -1; }
        }
        void Dribble(BallController b, float d)
        {
            float v = me.Motor.Velocity.magnitude, ph = me.Anim.CyclePhase; Vector3 fw = v > .6f ? SK.Flat(me.Motor.Velocity).normalized : transform.forward; Vector3 rel = Quaternion.Inverse(Quaternion.LookRotation(fw)) * SK.Flat(b.Body.position - transform.position);
            if (wasFast && v < 1.2f && me.Motor.DesiredVelocity.sqrMagnitude < .1f) { wasFast = false; if (me.StartAction("SoleStop", me.Motor.Yaw, true, null)) return; } if (v > 3.5f) wasFast = true;
            if (v < .6f)
            {   // dururken taban/iç ile yakın tut
                if (Time.time - b.LastTouchTime > .55f && (rel.z < .2f || rel.z > .5f || Mathf.Abs(rel.x) > .25f || b.Velocity.magnitude > .5f)) { Vector3 want = transform.position + transform.forward * .36f + transform.right * .06f; Touch(b, true, SK.Ballistic(b.Body.position, want, .4f, true)); }
                lastPhase = ph; return;
            }
            if (lastPhase < 0) { lastPhase = ph; return; }
            bool r = Crossed(lastPhase, ph, .90f), l = Crossed(lastPhase, ph, .40f); float toR = Mathf.Repeat(.90f - ph, 1), toL = Mathf.Repeat(.40f - ph, 1); bool right = rel.x >= -.02f; float eta = (right ? toR : toL) * me.Anim.CycleLength; lastPhase = ph;
            bool turning = Vector3.Angle(fw, SK.Flat(me.Motor.DesiredVelocity)) > 25;
            if (eta < .12f && d < .85f) { Vector3 n; string part = Mathf.Abs(rel.x) > .12f && v < 4 ? "fin" : "flace"; Vector3 p = me.Contacts.PartPoint((right ? "r" : "l") + part, out n); Vector3 delta = b.Body.position - n * SK.BallRadius - p; if (delta.magnitude < .4f) me.Feet.Reach(right, me.Feet.FootBone(right).position + delta * .85f, 1 - eta / .12f); }
            if (!(r || l)) return; if (r) cycle++; bool foot = r; float reach = .30f + v * .032f; if (rel.z > reach + .32f && !turning) return;                 // top hâlâ önde: dokunma, koş
            float skip = v > 5.6f ? 2 : v < 4 ? .5f : 1, T = Mathf.Max(.25f, me.Anim.CycleLength * skip); Vector3 dir = me.Motor.DesiredVelocity.sqrMagnitude > .3f ? SK.Flat(me.Motor.DesiredVelocity).normalized : fw;
            Vector3 future = transform.position + Vector3.Lerp(fw, dir, .75f) * v * T; float side = (foot ? 1 : -1) * (skip < 1 ? -.08f : .07f); Vector3 tgt = future + dir * (LeadDistance(v) * .62f) + Vector3.Cross(Vector3.up, dir) * side;
            float err = (1 - me.Info.dribbling) * .12f + me.Fatigue * .08f; tgt += new Vector3(Random.Range(-err, err), 0, Random.Range(-err, err)); Touch(b, foot, SK.Ballistic(b.Body.position, tgt, T, true));
        }
        static bool Crossed(float a, float b, float t) { return a <= b ? a < t && b >= t : t > a || t <= b; }
        void Touch(BallController b, bool right, Vector3 vel)
        {
            Vector3 n; float best = 9; foreach (string k in new[] { "flace", "fin", "fout", "fsole" }) best = Mathf.Min(best, Vector3.Distance(me.Contacts.PartPoint((right ? "r" : "l") + k, out n), b.Body.position) - SK.BallRadius);
            LastTouchDistance = best; if (best > .24f) return;                                                                    // ayak ulaşmadı: top yön değiştirmez
            b.Strike(me, Vector3.ClampMagnitude(vel, me.Motor.Velocity.magnitude + 5.5f)); b.SetOwner(null); b.SetOwner(me); GameAudio.Kick(.12f, b.transform.position);
        }
    }
}
