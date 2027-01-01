using System;
using UnityEngine;

namespace StreetKings
{
    /// <summary>
    /// Animation Event temas anında vücut parçası ile top arasındaki GERÇEK mesafeyi ölçer. Mesafe uygun değilse vuruş olmaz (ıska).
    /// Çok temaslı hareketlerde top, bir sonraki temas noktasına fizik hızıyla gönderilir; hiçbir anda ayağa yapışmaz.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class BallContactSystem : MonoBehaviour
    {
        public float tolerance = .17f;
        public event Action<ClipMeta> Missed; public event Action<ClipMeta, int> Made;
        public bool LastHit { get; private set; }
        FootballPlayer me; ClipMeta clip; Func<Vector3> final; float spin; int next; bool live;
        public void Setup(FootballPlayer p) { me = p; AnimationEventReceiver r = GetComponent<AnimationEventReceiver>(); r.BallContact += OnContact; }
        public void Begin(ClipMeta c, Func<Vector3> finalVelocity, float sideSpin) { clip = c; final = finalVelocity; spin = sideSpin; next = 0; live = true; LastHit = false; }
        public void Cancel() { live = false; clip = null; }

        public Vector3 PartPoint(string part, out Vector3 normal)
        {
            Animator A = me.Anim.Anim; float s = me.Motor.Scale; Transform root = transform; bool R = part[0] == 'r'; float sg = R ? 1 : -1;
            if (part == "head" || part == "top") { Transform h = A.GetBoneTransform(HumanBodyBones.Head); Vector3 up = h.up; Transform nk = A.GetBoneTransform(HumanBodyBones.Neck); if (nk) up = (h.position - nk.position).normalized; Vector3 fw = Vector3.ProjectOnPlane(root.forward, up).normalized; normal = part == "top" ? up : (fw + up * .35f).normalized; return h.position + up * (part == "top" ? .33f : .17f) * s + fw * (part == "top" ? .03f : .15f) * s; }
            if (part == "chest" || part == "neck" || part == "hug") { Transform c = A.GetBoneTransform(HumanBodyBones.Chest), n = A.GetBoneTransform(HumanBodyBones.Neck); Vector3 up = (n.position - c.position).normalized, fw = Vector3.ProjectOnPlane(root.forward, up).normalized; if (part == "neck") { normal = (up * .65f - fw * .75f).normalized; return n.position + up * .06f * s - fw * .1f * s; } normal = fw; return c.position + up * .08f * s + fw * .13f * s; }
            if (part == "hands") { Vector3 m = me.Hands.BetweenPalms; normal = root.forward; return m; }
            string k = part.Substring(1);
            if (k == "h") { normal = root.forward; return me.Hands.Palm(R); }
            if (k == "s") { Transform a = A.GetBoneTransform(R ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm); normal = Vector3.up; return a.position + Vector3.up * .07f * s; }
            if (k == "th" || k == "k") { Transform u = A.GetBoneTransform(R ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg), lo = A.GetBoneTransform(R ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg); Vector3 ax = (lo.position - u.position).normalized; normal = Vector3.ProjectOnPlane(root.forward + Vector3.up, ax).normalized; return Vector3.Lerp(u.position, lo.position, .8f) + normal * .095f * s; }
            Transform f = me.Feet.FootBone(R), t = me.Feet.ToeBone(R); Vector3 d = t ? (t.position - f.position) : root.forward; d.y *= .6f; d.Normalize(); Vector3 sd = Vector3.Cross(Vector3.up, d).normalized, upf = Vector3.Cross(d, sd); float a_ = .111f * s;
            switch (k)
            {
                case "fin": normal = -sd * sg; return f.position - sd * sg * .06f * s + d * .05f * s - upf * a_ * .35f;
                case "fout": normal = (sd * sg * .8f + d * .6f).normalized; return f.position + sd * sg * .07f * s + d * .08f * s - upf * a_ * .35f;
                case "fheel": normal = -d; return f.position - d * .09f * s - upf * a_ * .45f;
                case "fsole": normal = -upf; return f.position + d * .11f * s - upf * a_;
                case "ftop": normal = (upf + d * .25f).normalized; return f.position + d * .10f * s - upf * a_ * .25f;
                default: normal = (d * .8f + upf * .6f).normalized; return f.position + d * .15f * s - upf * a_ * .3f;
            }
        }
        void Update()
        {
            if (!live || clip == null || next >= clip.contacts.Length) return; ContactMeta c = clip.contacts[next]; float left = (c.t - me.Anim.ActionTime);
            if (left > .17f || left < -.05f) return; float w = Mathf.Clamp01(1 - Mathf.Max(0, left) / .17f); Vector3 n, p = PartPoint(c.part, out n), ball = BallController.Instance.Body.position;
            Vector3 delta = ball - n * SK.BallRadius - p; if (delta.magnitude > .42f) return;
            if (c.part.Length > 2 && c.part[1] == 'f') me.Feet.Reach(c.RightSide, me.Feet.FootBone(c.RightSide).position + delta * .9f, w);
            else if (c.part == "hands") me.Hands.Reach(ball, w, w); else if (c.part == "rh") me.Hands.Reach(ball, w, 0, 0); else if (c.part == "lh") me.Hands.Reach(ball, 0, w, 0);
        }
        void OnContact(string name, int i)
        {
            if (!live || clip == null || clip.name != name || i >= clip.contacts.Length || i < next) return; ContactMeta c = clip.contacts[i]; next = i + 1; BallController ball = BallController.Instance; if (c.part == "at") return;
            bool mine = ball.Held && ball.Owner == me; if (ball.Held && !mine) return;
            Vector3 n, p = PartPoint(c.part, out n); float d = Vector3.Distance(p, ball.Body.position) - SK.BallRadius;
            if (!mine && d > tolerance) { live = false; LastHit = false; if (Missed != null) Missed(clip); return; }   // ayak/el değmedi: şut, pas, kurtarış yok
            LastHit = true; bool last = i == clip.contacts.Length - 1;
            if (c.hold) { string part = c.part; ball.Hold(me, delegate { Vector3 q; Vector3 w = PartPoint(part, out q); return w + (part == "hands" ? transform.forward * SK.BallRadius : q * SK.BallRadius); }); }
            else if (last) { Vector3 v = final != null ? final() : Quaternion.LookRotation(Quaternion.Euler(0, me.ActionYaw, 0) * Vector3.forward) * c.OutVelocity; ball.Strike(me, v, spin); live = false; }
            else { ContactMeta nx = clip.contacts[i + 1]; bool ground = c.y < .14f && nx.y < .14f && !c.air; ball.Strike(me, SK.Ballistic(ball.Body.position, me.Motor.ClipToWorld(nx.Position), (nx.t - c.t) / Mathf.Max(.2f, me.Anim.Anim.speed), ground)); }
            if (Made != null) Made(clip, i); if (!c.hold) GameAudio.Kick(last && clip.power > 0 ? Mathf.Clamp01(.35f + clip.power * .5f) : .25f, ball.transform.position);
        }
    }
}
