using UnityEngine;

namespace StreetKings
{
    public enum PowerType { Fireball, Lightning, Dragon, Tornado, Meteor }

    /// <summary>Önce gerçek vücut hareketi; efekt ve kamera onu izler. Top yalnızca temasla çıkar.</summary>
    public class SpecialPowerController : MonoBehaviour
    {
        static readonly string[] clips = { "PowerFireball", "PowerLightning", "PowerDragon", "PowerTornado", "PowerMeteor" };
        public static readonly string[] Titles = { "Alev Topu", "Yıldırım Şutu", "Ejderha Vuruşu", "Kasırga Şutu", "Meteor Şutu" };
        FootballPlayer me; public float Meter { get; private set; } public PowerType Type { get; private set; } ParticleSystem bodyFx; bool running;
        public void Setup(FootballPlayer p) { me = p; Type = (PowerType)p.Info.power; me.Contacts.Made += OnMade; me.Contacts.Missed += delegate { End(); }; }
        public void Charge(float v) { Meter = Mathf.Clamp01(Meter + v); }
        public bool Ready { get { return Meter >= 1 && !running; } }
        public bool Fire(Vector3 goal)
        {
            if (!Ready || !me.CanAct || BallController.Instance.Owner != me) return false; string n = clips[(int)Type]; float yaw = Mathf.Atan2(goal.x - transform.position.x, goal.z - transform.position.z) * Mathf.Rad2Deg; PowerType t = Type;
            bool ok = me.StartAction(n, yaw, true, delegate { Vector3 p = BallController.Instance.Body.position, g = goal + new Vector3(Random.Range(-.4f, .4f), t == PowerType.Meteor ? -.2f : Random.Range(-.2f, .4f), 0); float sp = t == PowerType.Dragon ? 32 : t == PowerType.Meteor ? 27 : 29; if (t == PowerType.Meteor) { Vector3 bounce = Vector3.Lerp(SK.Flat(p), SK.Flat(g), .55f) + Vector3.up * SK.BallRadius; BallController.Instance.ShockOnGround = true; return SK.Ballistic(p, bounce, SK.FlatDistance(p, bounce) / 20, false); } return SK.Ballistic(p, g, SK.FlatDistance(p, g) / sp, false); }, t == PowerType.Tornado ? 3.5f : 0, 1, delegate { End(); });
            if (!ok) return false; Meter = 0; running = true; Animator A = me.Anim.Anim; Transform at = t == PowerType.Lightning ? A.GetBoneTransform(HumanBodyBones.Chest) : A.GetBoneTransform(HumanBodyBones.RightFoot); bodyFx = PowerVfx.Body(t, at); if (MatchCamera.Instance) MatchCamera.Instance.Cinematic(me, ClipLibrary.Get(n), t); return true;
        }
        void OnMade(ClipMeta c, int i) { if (!running || i != c.contacts.Length - 1) return; PowerVfx.Burst(Type, BallController.Instance.Body.position, transform.forward); PowerVfx.BallTrail(Type, BallController.Instance); if (bodyFx) { var e = bodyFx.emission; e.enabled = false; Destroy(bodyFx.gameObject, 1.5f); bodyFx = null; } }
        void End() { running = false; if (bodyFx) { Destroy(bodyFx.gameObject); bodyFx = null; } }
    }

    /// <summary>Tüm efektler çalışma anında parçacık sistemiyle kurulur; harici varlık gerekmez.</summary>
    public static class PowerVfx
    {
        static readonly Color[] a = { new Color(1, .55f, .1f), new Color(.45f, .8f, 1), new Color(.2f, 1, .55f), new Color(.75f, .9f, 1), new Color(1, .3f, .1f) }, b = { new Color(1, .1f, 0), new Color(.7f, .4f, 1), new Color(.1f, .4f, 1), new Color(.3f, .5f, .8f), new Color(.4f, .05f, .05f) };
        static ParticleSystem Make(string n, Color c0, Color c1, float life, float size, float speed, float rate, float grav)
        {
            GameObject g = new GameObject(n); ParticleSystem p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.startLifetime = life; m.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size); m.startSpeed = speed; m.startColor = new ParticleSystem.MinMaxGradient(c0, c1); m.gravityModifier = grav; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 300; var e = p.emission; e.rateOverTime = rate; var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = .08f;
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0)); var col = p.colorOverLifetime; col.enabled = true; Gradient G = new Gradient(); G.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(c1, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = G; StreetKingsAssets A = StreetKingsAssets.Instance; if (A && A.particleMaterial) g.GetComponent<ParticleSystemRenderer>().sharedMaterial = A.particleMaterial; return p;
        }
        public static ParticleSystem Body(PowerType t, Transform at) { int i = (int)t; ParticleSystem p = Make("PowerBody", a[i], b[i], t == PowerType.Lightning ? .18f : .5f, t == PowerType.Lightning ? .12f : .22f, t == PowerType.Lightning ? 3.5f : .5f, 110, t == PowerType.Fireball || t == PowerType.Meteor ? -.35f : 0); p.transform.SetParent(at, false); if (t == PowerType.Tornado) { var v = p.velocityOverLifetime; v.enabled = true; v.orbitalY = 9; v.radial = .6f; } p.Play(); return p; }
        public static void Burst(PowerType t, Vector3 pos, Vector3 dir)
        {
            int i = (int)t; ParticleSystem p = Make("PowerBurst", a[i], b[i], .7f, .35f, 7, 0, 0); p.transform.position = pos; p.transform.rotation = Quaternion.LookRotation(dir); var e = p.emission; e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)90) }); var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 28; p.Play(); Object.Destroy(p.gameObject, 2); if (t == PowerType.Dragon) { GameObject g = new GameObject("EnerjiEjderhasi"); g.AddComponent<DragonRibbon>().Begin(pos, a[i], b[i]); }
        }
        public static void BallTrail(PowerType t, BallController ball) { int i = (int)t; if (ball.Trail) { ball.Trail.startColor = a[i]; Color c = b[i]; c.a = 0; ball.Trail.endColor = c; ball.Trail.time = .55f; ball.Trail.emitting = true; } ParticleSystem p = Make("PowerTrail", a[i], b[i], .6f, .3f, .4f, 90, -.1f); p.transform.SetParent(ball.transform, false); p.Play(); Object.Destroy(p.gameObject, 1.6f); }
        public static void Shockwave(Vector3 pos) { ParticleSystem p = Make("SokDalgasi", a[4], b[4], .6f, .4f, 9, 0, 0); p.transform.position = pos; p.transform.rotation = Quaternion.Euler(-90, 0, 0); var e = p.emission; e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)120) }); var s = p.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = .2f; p.Play(); Object.Destroy(p.gameObject, 2); if (MatchCamera.Instance) MatchCamera.Instance.Shake(.35f); }
    }
}
