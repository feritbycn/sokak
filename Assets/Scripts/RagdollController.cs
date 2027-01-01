using System.Collections.Generic;
using UnityEngine;

namespace StreetKings
{
    /// <summary>İnsansı kemiklerden çalışma anında ragdoll kurar. Kalkışta ragdoll pozundan kalkma klibine harmanlar; ışınlanma yok.</summary>
    [DefaultExecutionOrder(150)]
    public class RagdollController : MonoBehaviour
    {
        class Part { public Transform t; public Rigidbody rb; public Collider col; public Quaternion snap; public Vector3 pos; }
        readonly List<Part> parts = new List<Part>(); FootballPlayer me; Transform hips, head; float timer, still, blend; public bool Active { get; private set; }
        public void Setup(FootballPlayer p)
        {
            me = p; Animator A = p.Anim.Anim; float s = p.Motor.Scale; hips = A.GetBoneTransform(HumanBodyBones.Hips); head = A.GetBoneTransform(HumanBodyBones.Head); Rigidbody h = Add(hips, null, null, .15f * s, 12, 0), c = Add(A.GetBoneTransform(HumanBodyBones.Chest), h, A.GetBoneTransform(HumanBodyBones.Neck), .15f * s, 16, 25); Add(head, c, null, .15f * s, 5, 35);
            foreach (bool r in new[] { true, false })
            {
                Rigidbody u = Add(A.GetBoneTransform(r ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg), h, A.GetBoneTransform(r ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg), .08f * s, 8, 60); Add(A.GetBoneTransform(r ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg), u, A.GetBoneTransform(r ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot), .065f * s, 5, 55);
                Rigidbody a = Add(A.GetBoneTransform(r ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), c, A.GetBoneTransform(r ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), .06f * s, 3, 75); Add(A.GetBoneTransform(r ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), a, A.GetBoneTransform(r ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand), .05f * s, 2, 60);
            }
            foreach (Part a in parts) foreach (Part b in parts) if (a != b) Physics.IgnoreCollision(a.col, b.col); Toggle(false);
        }
        Rigidbody Add(Transform t, Rigidbody parent, Transform end, float r, float mass, float limit)
        {
            if (!t) return parent; Rigidbody rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = mass; float ls = Mathf.Max(1e-4f, Mathf.Abs(t.lossyScale.x)); Collider col;
            if (end) { Vector3 l = t.InverseTransformPoint(end.position); CapsuleCollider c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = Mathf.Abs(l.x) > Mathf.Abs(l.y) ? (Mathf.Abs(l.x) > Mathf.Abs(l.z) ? 0 : 2) : (Mathf.Abs(l.y) > Mathf.Abs(l.z) ? 1 : 2); c.center = l * .5f; c.height = l.magnitude + r / ls; c.radius = r / ls; col = c; } else { SphereCollider c = t.gameObject.AddComponent<SphereCollider>(); c.radius = r / ls; col = c; if (t == head) c.center = t.InverseTransformVector(Vector3.up * .15f * me.Motor.Scale); }
            if (parent) { CharacterJoint j = t.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = parent; j.enableProjection = true; j.enablePreprocessing = false; SoftJointLimit a = new SoftJointLimit(); a.limit = limit; j.swing1Limit = a; j.swing2Limit = a; j.highTwistLimit = a; a.limit = -limit * .6f; j.lowTwistLimit = a; }
            parts.Add(new Part { t = t, rb = rb, col = col }); return rb;
        }
        void Toggle(bool v) { foreach (Part p in parts) { p.rb.isKinematic = !v; p.col.enabled = v; if (v) { p.rb.interpolation = RigidbodyInterpolation.Interpolate; } } }
        public void Enable(Vector3 push)
        {
            if (Active) return; Active = true; timer = still = 0; Vector3 v = me.Motor.Velocity; me.Anim.Stop(0); me.Motor.SetMode(DriveMode.Ragdoll); me.Anim.Anim.enabled = false; Toggle(true); foreach (Part p in parts) SK.SetVel(p.rb, v * .8f + push * (p.t == hips ? 1 : .8f));
        }
        void FixedUpdate()
        {
            if (!Active) return; timer += Time.fixedDeltaTime; still = SK.GetVel(parts[0].rb).magnitude < .35f ? still + Time.fixedDeltaTime : 0; if (timer > .7f && still > .25f || timer > 2.6f) Recover();
        }
        void Recover()
        {
            Transform chest = me.Anim.Anim.GetBoneTransform(HumanBodyBones.Chest); Transform ru = me.Anim.Anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), lu = me.Anim.Anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg); Vector3 up = (chest.position - hips.position).normalized, right = (ru.position - lu.position).normalized, belly = Vector3.Cross(right, up); bool back = belly.y > 0;   // karın yukarı: sırtüstü
            foreach (Part p in parts) { p.snap = p.t.rotation; p.pos = p.t.position; } Vector3 dir = SK.Flat(back ? -up : up); float yaw = dir.sqrMagnitude > .01f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : me.Motor.Yaw; Vector3 at = hips.position; at.y = me.Match ? me.Match.GroundY : 0;
            Toggle(false); Active = false; me.Anim.Anim.enabled = true; me.Motor.Teleport(at, yaw); foreach (Part p in parts) { p.t.rotation = p.snap; } blend = 1; me.ForceAction(back ? "GetUpBack" : "GetUpFront", yaw, null, 0);
        }
        void LateUpdate()
        {
            if (blend <= 0 || Active) return; blend -= Time.deltaTime / .35f; float w = Mathf.SmoothStep(0, 1, blend); foreach (Part p in parts) { if (p.t == hips) p.t.position = Vector3.Lerp(p.t.position, p.pos, w); p.t.rotation = Quaternion.Slerp(p.t.rotation, p.snap, w); }
        }
    }
}
