using System;
using UnityEngine;

namespace StreetKings
{
    /// <summary>Bağımsız Rigidbody top. Hiçbir zaman oyuncunun alt nesnesi olmaz; yön değişimi yalnızca temasla gelir.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class BallController : MonoBehaviour
    {
        public const float RollDecel = 2.6f;
        public static BallController Instance { get; private set; }
        public Rigidbody Body { get; private set; }
        public FootballPlayer Owner { get; private set; }
        public FootballPlayer LastTouch { get; private set; }
        public float LastTouchTime { get; private set; }
        public bool Held { get { return holder != null; } }
        public Vector3 Velocity { get { return SK.GetVel(Body); } }
        public event Action<FootballPlayer> Touched; public TrailRenderer Trail; public bool ShockOnGround;
        Func<Vector3> holder; Vector3 spin; float curve; FootballPlayer ignored; float ignoreUntil;

        void Awake()
        {
            Instance = this; Body = GetComponent<Rigidbody>(); Body.mass = .43f; Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; Body.interpolation = RigidbodyInterpolation.Interpolate; Body.maxAngularVelocity = 60;
            GetComponent<SphereCollider>().radius = SK.BallRadius / Mathf.Max(.001f, transform.lossyScale.x);
        }
        public bool Grounded { get { return Body.position.y < SK.BallRadius + .05f; } }
        public void SetOwner(FootballPlayer p) { if (Owner == p) return; Owner = p; if (p) IgnoreBriefly(p, 999); else if (ignored) ignoreUntil = Time.time + .3f; }
        /// <summary>Bacak arası / üstten aşırtma gibi hareketlerde topun rakip kapsülüne takılmaması için kısa süreli izin.</summary>
        public void LetThrough(FootballPlayer p, float t) { IgnoreBriefly(p, t); }
        /// <summary>Gerçek temas sonucu hız verir. Çağıran, temas mesafesini BallContactSystem'de doğrulamış olmalıdır.</summary>
        public void Strike(FootballPlayer by, Vector3 velocity, float sideSpin = 0)
        {
            holder = null; Body.useGravity = true; SK.SetVel(Body, velocity); curve = sideSpin; Body.angularVelocity = Vector3.Cross(Vector3.up, velocity) / SK.BallRadius + Vector3.up * sideSpin * 6; LastTouch = by; LastTouchTime = Time.time; IgnoreBriefly(by, .28f);
            if (Touched != null) Touched(by);
        }
        void IgnoreBriefly(FootballPlayer p, float t) { if (!p) return; if (ignored && ignored != p) SetIgnore(ignored, false); ignored = p; ignoreUntil = Time.time + t; SetIgnore(p, true); }
        void SetIgnore(FootballPlayer p, bool v) { if (p && p.Motor && p.Motor.Capsule) Physics.IgnoreCollision(GetComponent<Collider>(), p.Motor.Capsule, v); }
        /// <summary>Kaleci tutuşu: eller arasına hızla sürülür (ışınlama/ebeveynleme yok).</summary>
        public void Hold(FootballPlayer by, Func<Vector3> where) { holder = where; LastTouch = by; LastTouchTime = Time.time; Owner = by; curve = 0; Body.useGravity = false; IgnoreBriefly(by, 999); if (Touched != null) Touched(by); }
        public void Release() { holder = null; Body.useGravity = true; ignoreUntil = Time.time + .4f; }
        public void Place(Vector3 p) { holder = null; Owner = null; curve = 0; Body.useGravity = true; Body.position = p; transform.position = p; SK.SetVel(Body, Vector3.zero); Body.angularVelocity = Vector3.zero; if (Trail) { Trail.Clear(); Trail.emitting = false; } ShockOnGround = false; }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (ignored && Time.time > ignoreUntil && holder == null) { SetIgnore(ignored, false); ignored = null; }
            if (holder != null) { Vector3 d = holder() - Body.position; SK.SetVel(Body, Vector3.ClampMagnitude(d / dt * .6f, 22)); return; }
            Vector3 v = SK.GetVel(Body);
            if (Grounded && Mathf.Abs(v.y) < .7f) { Vector3 f = Vector3.MoveTowards(SK.Flat(v), Vector3.zero, RollDecel * dt); f.y = v.y; v = f; Body.angularVelocity = Vector3.Cross(Vector3.up, SK.Flat(v)) / SK.BallRadius; }
            else if (v.sqrMagnitude > 1) v += Vector3.Cross(Vector3.up, v) * curve * .055f * dt - v * (v.magnitude * .0035f * dt);
            curve = Mathf.MoveTowards(curve, 0, .45f * dt); SK.SetVel(Body, v);
        }
        /// <summary>t saniye sonraki konum (yuvarlanma/yerçekimi dahil).</summary>
        public Vector3 Predict(float t)
        {
            Vector3 p = Body.position, v = Velocity; float dt = .02f;
            for (float a = 0; a < t; a += dt)
            {
                if (p.y <= SK.BallRadius + .02f && Mathf.Abs(v.y) < .7f) { Vector3 f = Vector3.MoveTowards(SK.Flat(v), Vector3.zero, RollDecel * dt); v = f; p.y = SK.BallRadius; } else v += Physics.gravity * dt;
                p += v * dt; if (p.y < SK.BallRadius) { p.y = SK.BallRadius; v.y = -v.y * .6f; }
            }
            return p;
        }
        void OnCollisionEnter(Collision c)
        {
            if (ShockOnGround && c.gameObject.layer == MatchLayers.Ground) { ShockOnGround = false; PowerVfx.Shockwave(Body.position); }
            FootballPlayer p = c.collider.GetComponentInParent<FootballPlayer>(); if (p) { LastTouch = p; LastTouchTime = Time.time; if (Owner && Owner != p) Owner = null; if (Touched != null) Touched(p); }
        }
    }
}
