using UnityEngine;

namespace StreetKings
{
    /// <summary>Basan ayağı dünyada kilitler, zemine oturtur ve vuruş/top sürmede ayağı topa uzatır.</summary>
    [DefaultExecutionOrder(200)]
    public class FootIKController : MonoBehaviour
    {
        class Foot { public Transform up, low, foot, toe; public bool right, locked; public Vector3 lockPos, lastAnim; public float w, off; public Vector3 reach; public float reachW, reachWant; }
        Foot r, l; CharacterMotor motor; CharacterAnimationController anim; float ankle = .11f; HandIKController hands;
        public float MaxSlideError { get; private set; }

        public void Setup(CharacterMotor m, CharacterAnimationController a)
        {
            motor = m; anim = a; Animator A = a.Anim; hands = GetComponent<HandIKController>();
            r = new Foot { right = true, up = A.GetBoneTransform(HumanBodyBones.RightUpperLeg), low = A.GetBoneTransform(HumanBodyBones.RightLowerLeg), foot = A.GetBoneTransform(HumanBodyBones.RightFoot), toe = A.GetBoneTransform(HumanBodyBones.RightToes) };
            l = new Foot { up = A.GetBoneTransform(HumanBodyBones.LeftUpperLeg), low = A.GetBoneTransform(HumanBodyBones.LeftLowerLeg), foot = A.GetBoneTransform(HumanBodyBones.LeftFoot), toe = A.GetBoneTransform(HumanBodyBones.LeftToes) };
            ankle = .111f * m.Scale;
        }
        public void Reach(bool right, Vector3 ankleTarget, float weight) { Foot f = right ? r : l; if (f == null) return; f.reach = ankleTarget; f.reachWant = weight; }
        public Transform FootBone(bool right) { return right ? r.foot : l.foot; }
        public Transform ToeBone(bool right) { return right ? r.toe : l.toe; }

        void LateUpdate()
        {
            if (r == null || motor.Mode == DriveMode.Ragdoll) return;
            anim.ApplyProcedural(); Solve(r); Solve(l); if (hands) hands.Solve();
        }
        void Solve(Foot f)
        {
            if (!f.foot) return; Vector3 p = f.foot.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f); float ground = Ground(p);
            bool plant; ClipMeta c = anim.Current;
            if (c != null) plant = !c.slide && c.Planted(f.right, anim.ActionTime);
            else { Vector3 tv = (p - f.lastAnim) / dt; plant = p.y - ground < ankle * 1.32f && SK.Flat(tv).magnitude < Mathf.Max(.55f, motor.Velocity.magnitude * .38f); }
            f.lastAnim = p;
            if (plant && !f.locked) { f.locked = true; f.lockPos = p; }
            if (f.locked && (!plant || SK.FlatDistance(f.lockPos, p) > .20f)) f.locked = false;
            f.w = Mathf.MoveTowards(f.w, f.locked ? 1 : 0, dt * (f.locked ? 20 : 9)); f.reachW = Mathf.MoveTowards(f.reachW, f.reachWant, dt * 14); f.reachWant = 0;
            Vector3 t = p; Vector3 lk = f.lockPos; lk.y = p.y; if (f.w > 0) { t = Vector3.Lerp(p, lk, f.w); if (f.locked) MaxSlideError = Mathf.Max(MaxSlideError * .995f, SK.FlatDistance(t, lk)); }
            t.y = Mathf.Max(t.y + (ground - transform.position.y) * f.w, ground + ankle * .8f);           // taban zeminin altına inmez
            if (f.reachW > 0) t = Vector3.Lerp(t, f.reach, f.reachW);
            if ((t - p).sqrMagnitude > 1e-7f) SK.TwoBone(f.up, f.low, f.foot, t, KneePole(f), 1);
        }
        Vector3 KneePole(Foot f) { Vector3 m = f.low.position - (f.up.position + f.foot.position) * .5f; return m.sqrMagnitude > 1e-4f ? m : transform.forward; }
        float Ground(Vector3 p) { RaycastHit h; return Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out h, 1.2f, MatchLayers.GroundMask, QueryTriggerInteraction.Ignore) ? h.point.y : transform.position.y; }
    }
    public static class MatchLayers { public static int GroundMask = 1 << 4; public const int Ground = 4; }   // yerleşik "Water" katmanı zemin olarak kullanılır: proje ayarı gerektirmez
}
