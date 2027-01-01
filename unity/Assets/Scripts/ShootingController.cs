using UnityEngine;

namespace StreetKings
{
    public class ShootingController : MonoBehaviour
    {
        FootballPlayer me; public string LastClip { get; private set; }
        public void Setup(FootballPlayer p) { me = p; }

        /// <summary>Topun yerini, yüksekliğini ve gövde açısını okuyup uygun vuruşu seçer.</summary>
        public string Choose(Vector3 goal, float charge, bool curve, bool chip)
        {
            BallController b = BallController.Instance; Vector3 to = SK.Flat(goal - transform.position); float ang = Mathf.Abs(Vector3.Angle(transform.forward, to)), dist = to.magnitude; Vector3 rel = transform.InverseTransformPoint(b.Body.position); float h = b.Predict(.36f).y; bool right = rel.x > -.06f;
            if (ang > 115) { if (h > 1.15f) return "ShotBicycle"; if (h > .7f) return "ShotScorpion"; return dist < 6 ? "ShotHeel" : "ShotTurning"; }
            if (h > 1.0f) return rel.z > .8f ? "ShotDivingHeader" : ang > 45 ? "ShotScissorAir" : "ShotVolley";
            if (h > .32f) return "ShotVolley"; if (h > .18f) return "ShotHalfVolley";
            if (chip) return "ShotChip"; if (curve) return "ShotCurve"; if (b.Velocity.magnitude > 5 && b.Owner != me) return "ShotFirstTime";
            if (dist > 15) return "ShotLong"; if (me.Motor.Velocity.magnitude > 5) return "ShotRunning"; if (charge > .8f) return "ShotPower"; if (!right) return "ShotLeft";
            if (rel.x < -.3f) return "ShotRabona"; if (charge < .3f) return dist < 8 ? "ShotPlaced" : "ShotGround"; return rel.x > .28f ? "ShotOutside" : "ShotRight";
        }
        public bool Shoot(Vector3 goal, float charge, bool curve = false, bool chip = false, string forced = null)
        {
            if (!me.CanAct) return false; string n = forced ?? Choose(goal, charge, curve, chip); ClipMeta c = ClipLibrary.Get(n); if (c == null) return false; float to = Yaw(goal - transform.position);
            float yaw = n == "ShotTurning" || n == "ShotBicycle" || n == "ShotScorpion" && Mathf.Abs(Mathf.DeltaAngle(me.Motor.Yaw, to)) > 90 || n == "ShotHeel" ? to + 180 : to;
            if (n == "ShotScorpion") yaw = to;                                                           // akrep: yüz kaleye, topuk öne savurur
            float off = Mathf.Abs(Mathf.DeltaAngle(me.Motor.Yaw, yaw)); float quality = Mathf.Clamp01(1 - off / 110f);       // vücut açısı isabeti belirler
            bool ok = me.StartAction(n, yaw, true, delegate { return Velocity(goal, charge, c.power, quality, n); }, n == "ShotCurve" ? (goal.x > transform.position.x ? -1 : 1) * 2.2f : 0);
            if (ok) { LastClip = n; me.SpendStamina(.03f + charge * .04f); } return ok;
        }
        static float Yaw(Vector3 v) { return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }
        Vector3 Velocity(Vector3 goal, float charge, float power, float quality, string n)
        {
            Vector3 p = BallController.Instance.Body.position; float acc = me.Info.shooting * Mathf.Lerp(.45f, 1, quality) * Mathf.Lerp(1, .75f, me.Fatigue), e = (1 - acc) * (1.1f + charge); Vector3 t = goal + new Vector3(Random.Range(-e, e), Random.Range(-e * .4f, e * .6f), 0); t.y = Mathf.Max(.12f, t.y);
            float sp = Mathf.Lerp(13, 24, charge) * Mathf.Lerp(.82f, 1.12f, me.Info.shooting) * Mathf.Clamp(power, .55f, 1.35f) * Mathf.Lerp(.7f, 1, quality); float d = SK.FlatDistance(p, t);
            if (n == "ShotChip") { t.y = 1.5f; return SK.Ballistic(p, t, Mathf.Clamp(d / 8.5f, .7f, 1.7f), false); } if (n == "ShotGround") t.y = .12f; return SK.Ballistic(p, t, d / sp, false);
        }
    }
}
