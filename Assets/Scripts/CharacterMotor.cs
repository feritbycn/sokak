using UnityEngine;

namespace StreetKings
{
    public enum DriveMode { Locomotion, RootTrajectory, Ragdoll, Frozen }

    /// <summary>
    /// Tek yer değiştirme otoritesi. Koşuda hız, aksiyonda klibin kök yörüngesi kullanılır; ikisi asla aynı anda çalışmaz
    /// (Animator.applyRootMotion kapalıdır). Motion Warping, yörüngeyi temas anına kadar hedefe doğru kaydırır.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class CharacterMotor : MonoBehaviour
    {
        public DriveMode Mode { get; private set; }
        public Vector3 DesiredVelocity; public Vector3 FaceDirection; public bool SprintHeld;
        public Rigidbody Body { get; private set; }
        public CapsuleCollider Capsule { get; private set; }
        public float Yaw { get; private set; }
        public float Lean { get; private set; }
        public float Scale { get { return scale; } }
        public Vector3 Velocity { get { return SK.GetVel(Body); } }
        public Vector3 LocalVelocity { get { return Quaternion.Inverse(Quaternion.Euler(0, Yaw, 0)) * SK.Flat(Velocity); } }
        float scale = 1, accel = 16, turnRate = 420, maxSpeed = 7.4f;
        ClipMeta clip; float clipTime, clipSpeed = 1, warpTime; Vector3 startPos, warp; float startYaw, yawWarp; Vector3 external;

        public void Setup(PlayerInfo i)
        {
            Body = GetComponent<Rigidbody>(); Capsule = GetComponent<CapsuleCollider>();
            scale = i.legHeight / ClipLibrary.ReferenceLegHeight;
            Body.mass = i.mass; Body.constraints = RigidbodyConstraints.FreezeRotation; Body.interpolation = RigidbodyInterpolation.Interpolate; Body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            maxSpeed = Mathf.Lerp(6.4f, 8.4f, i.speed); accel = Mathf.Lerp(11, 20, i.agility); turnRate = Mathf.Lerp(330, 560, i.agility); Yaw = transform.eulerAngles.y;
        }
        public float MaxSpeed { get { return maxSpeed; } }
        public void Teleport(Vector3 p, float yaw) { Body.position = p; transform.position = p; Yaw = yaw; Body.rotation = Quaternion.Euler(0, yaw, 0); transform.rotation = Body.rotation; SK.SetVel(Body, Vector3.zero); SetMode(DriveMode.Locomotion); }
        public void SetMode(DriveMode m) { Mode = m; Body.isKinematic = m == DriveMode.Ragdoll; Capsule.enabled = m != DriveMode.Ragdoll; if (m != DriveMode.RootTrajectory) clip = null; }
        public void AddImpulse(Vector3 dv) { external += SK.Flat(dv); }

        /// <param name="warpDelta">Temas anına kadar eklenecek dünya kayması (üst sınırlı)</param>
        public void BeginTrajectory(ClipMeta c, float speed, float yaw, Vector3 warpDelta, float warpUntil)
        {
            SetMode(DriveMode.RootTrajectory); clip = c; clipTime = 0; clipSpeed = speed; startPos = Body.position; startYaw = Yaw; yawWarp = Mathf.DeltaAngle(Yaw, yaw); warp = SK.Flat(warpDelta); warpTime = Mathf.Max(.08f, warpUntil);
        }
        /// <summary>Klip uzayındaki noktayı dünyaya çevirir (başlangıç kökü + hedef yön + warp).</summary>
        public Vector3 ClipToWorld(Vector3 p) { return startPos + Quaternion.Euler(0, startYaw + yawWarp, 0) * (p * scale) + warp; }
        public void EndTrajectory() { if (Mode == DriveMode.RootTrajectory) SetMode(DriveMode.Locomotion); }

        void FixedUpdate()
        {
            if (!Body) return;
            float dt = Time.fixedDeltaTime; external = Vector3.MoveTowards(external, Vector3.zero, 14 * dt);
            if (Mode == DriveMode.RootTrajectory && clip != null)
            {
                clipTime += dt * clipSpeed; Vector3 r = clip.Root(clipTime); float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(clipTime / warpTime));
                Vector3 tgt = startPos + Quaternion.Euler(0, startYaw + yawWarp, 0) * (new Vector3(r.x, 0, r.y) * scale) + warp * k;
                Vector3 v = SK.Flat(tgt - Body.position) / dt; v = Vector3.ClampMagnitude(v, 13); v.y = SK.GetVel(Body).y; SK.SetVel(Body, v + external);
                Yaw = startYaw + yawWarp * k + r.z; Body.MoveRotation(Quaternion.Euler(0, Yaw, 0)); Lean = 0; return;
            }
            if (Mode != DriveMode.Locomotion) { if (Mode == DriveMode.Frozen) SK.SetVel(Body, new Vector3(0, SK.GetVel(Body).y, 0)); return; }
            Vector3 cur = SK.Flat(SK.GetVel(Body)) - external, want = Vector3.ClampMagnitude(SK.Flat(DesiredVelocity), maxSpeed);
            bool brake = want.sqrMagnitude < cur.sqrMagnitude - .2f; cur = Vector3.MoveTowards(cur, want, accel * (brake ? 1.35f : 1) * dt);
            Vector3 f = FaceDirection.sqrMagnitude > .01f ? FaceDirection : cur; float before = Yaw;
            if (f.sqrMagnitude > .04f) { float sp = cur.magnitude, rate = turnRate * Mathf.Lerp(1.5f, .55f, sp / 8f); Yaw = Mathf.MoveTowardsAngle(Yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, rate * dt); }
            float w = Mathf.DeltaAngle(before, Yaw) / dt; Lean = Mathf.Lerp(Lean, Mathf.Clamp(w * cur.magnitude * .011f, -16, 16), 8 * dt);
            Vector3 nv = cur + external; nv.y = SK.GetVel(Body).y; SK.SetVel(Body, nv); Body.MoveRotation(Quaternion.Euler(0, Yaw, 0));
        }
    }
}
