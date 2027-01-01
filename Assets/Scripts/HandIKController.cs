using UnityEngine;

namespace StreetKings
{
    /// <summary>Kaleci ellerini topa uzatır; erişemiyorsa kol boyunda durur ve kurtarış sayılmaz.</summary>
    public class HandIKController : MonoBehaviour
    {
        Transform ru, rl, rh, lu, ll, lh; float rw, lw, rWant, lWant; Vector3 rt, lt; public const float HandLength = .11f;
        public void Setup(Animator A)
        {
            ru = A.GetBoneTransform(HumanBodyBones.RightUpperArm); rl = A.GetBoneTransform(HumanBodyBones.RightLowerArm); rh = A.GetBoneTransform(HumanBodyBones.RightHand);
            lu = A.GetBoneTransform(HumanBodyBones.LeftUpperArm); ll = A.GetBoneTransform(HumanBodyBones.LeftLowerArm); lh = A.GetBoneTransform(HumanBodyBones.LeftHand);
        }
        public Vector3 Palm(bool right) { Transform h = right ? rh : lh, e = right ? rl : ll; return h.position + (h.position - e.position).normalized * HandLength; }
        public Vector3 BetweenPalms { get { return (Palm(true) + Palm(false)) * .5f; } }
        public void Reach(Vector3 ball, float right, float left, float split = .09f)
        {
            Vector3 side = transform.right * split; rt = ball + side; lt = ball - side; rWant = right; lWant = left;
        }
        public void Solve()
        {
            float d = Time.deltaTime * 12; rw = Mathf.MoveTowards(rw, rWant, d); lw = Mathf.MoveTowards(lw, lWant, d); rWant = lWant = 0;
            Arm(ru, rl, rh, rt, rw, transform.right); Arm(lu, ll, lh, lt, lw, -transform.right);
        }
        void Arm(Transform u, Transform e, Transform h, Vector3 t, float w, Vector3 outw)
        {
            if (w <= .001f || !u) return; Vector3 dir = (t - u.position).normalized; Vector3 pole = e.position - (u.position + h.position) * .5f; if (pole.sqrMagnitude < 1e-4f) pole = outw + Vector3.down;
            SK.TwoBone(u, e, h, t - dir * (HandLength + SK.BallRadius * .6f), pole, w);
        }
    }
}
