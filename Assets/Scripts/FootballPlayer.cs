using System;
using UnityEngine;

namespace StreetKings
{
    /// <summary>Oyuncu merkezi: bileşenleri kurar ve tüm aksiyonları tek kapıdan başlatır.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMotor), typeof(CharacterAnimationController), typeof(AnimationEventReceiver))]
    public class FootballPlayer : MonoBehaviour
    {
        public string playerId;
        public PlayerInfo Info { get; private set; } public CharacterMotor Motor { get; private set; } public CharacterAnimationController Anim { get; private set; } public FootIKController Feet { get; private set; } public HandIKController Hands { get; private set; } public BallContactSystem Contacts { get; private set; } public DribbleController Dribble { get; private set; } public ShootingController Shooting { get; private set; } public PassingController Passing { get; private set; } public SkillMoveController Skills { get; private set; } public TackleController Tackling { get; private set; } public GoalkeeperController Keeper { get; private set; } public RagdollController Ragdoll { get; private set; } public SpecialPowerController Power { get; private set; } public CelebrationController Celebration { get; private set; }
        public int Team { get; private set; } public MatchManager Match { get; private set; } public bool IsHuman; public float Stamina { get; private set; } public float Fatigue { get { return 1 - Stamina; } } public float ActionYaw { get; private set; } public string LastForced { get; private set; }
        public bool CanPlay { get { return Motor && Motor.Mode != DriveMode.Ragdoll && Motor.Mode != DriveMode.Frozen; } }
        public bool CanAct { get { return CanPlay && !Anim.Busy; } }
        T Need<T>() where T : Component { T c = GetComponent<T>(); return c ? c : gameObject.AddComponent<T>(); }

        public void Setup(int team, MatchManager match)
        {
            Info = Roster.Find(playerId); Team = team; Match = match; Stamina = 1; LastForced = ""; Motor = Need<CharacterMotor>(); Motor.Setup(Info); Anim = Need<CharacterAnimationController>(); Anim.Setup(Info, Motor); Hands = Need<HandIKController>(); Hands.Setup(Anim.Anim); Feet = Need<FootIKController>(); Feet.Setup(Motor, Anim); Contacts = Need<BallContactSystem>(); Contacts.Setup(this); Dribble = Need<DribbleController>(); Dribble.Setup(this); Shooting = Need<ShootingController>(); Shooting.Setup(this); Passing = Need<PassingController>(); Passing.Setup(this); Skills = Need<SkillMoveController>(); Skills.Setup(this); Tackling = Need<TackleController>(); Tackling.Setup(this); Ragdoll = Need<RagdollController>(); Ragdoll.Setup(this); Power = Need<SpecialPowerController>(); Power.Setup(this); Celebration = Need<CelebrationController>(); Celebration.Setup(this); if (BallController.Instance) Anim.LookTarget = BallController.Instance.transform;
        }
        public void MakeKeeper(Vector3 goal, float yaw) { Keeper = Need<GoalkeeperController>(); Keeper.Setup(this, goal, yaw); }
        public void SpendStamina(float v) { Stamina = Mathf.Clamp(Stamina - v, .05f, 1); }

        /// <returns>false: top, temas noktasına warp sınırı içinde gelmiyor; hareket başlatılmaz.</returns>
        public bool StartAction(string clip, float yaw, bool useBall, Func<Vector3> finalVelocity, float spin = 0, float speed = 1, Action end = null, float maxWarp = .85f)
        {
            if (!CanAct) return false; ClipMeta c = ClipLibrary.Get(clip); if (c == null) return false; Vector3 warp = Vector3.zero; float tc = .3f;
            if (useBall && c.HasContact) { ContactMeta k = c.contacts[0]; tc = k.t / speed; Vector3 at = BallController.Instance.Predict(tc), want = transform.position + Quaternion.Euler(0, yaw, 0) * (k.Position * Motor.Scale); warp = SK.Flat(at - want); if (warp.magnitude > maxWarp || Mathf.Abs(at.y - Mathf.Max(SK.BallRadius, k.y * Motor.Scale)) > .45f) return false; }
            if (!Anim.Play(clip, .09f, speed, end)) return false; ActionYaw = yaw; Motor.BeginTrajectory(c, speed, yaw, warp, Mathf.Max(.1f, tc * .85f)); if (c.HasContact) Contacts.Begin(c, finalVelocity, spin); return true;
        }
        /// <summary>Darbe, kalkma, sevinç: önceki aksiyonu keserek başlar.</summary>
        public void ForceAction(string clip, float yaw, Action end, float fade = .12f)
        {
            if (Motor.Mode == DriveMode.Ragdoll) return; ClipMeta c = ClipLibrary.Get(clip); if (c == null) { if (end != null) end(); return; } Contacts.Cancel(); LastForced = clip; ActionYaw = yaw; if (Anim.Play(clip, fade, 1, end)) { if (c.loop && c.velZ != 0) Motor.SetMode(DriveMode.Locomotion); else Motor.BeginTrajectory(c, 1, yaw, Vector3.zero, .1f); }
        }
        /// <summary>Topu saklama, geri çekme, dar alan ve savunma duruşu gibi durum hareketleri.</summary>
        public bool Stance(string n) { if (Anim.Current != null && Anim.Current.name == n) return true; return StartAction(n, Motor.Yaw, ClipLibrary.Get(n).HasContact, null); }
        public void EndStance() { if (Anim.Current != null && (Anim.Current.name == "DefendStance" || Anim.Current.name == "Jockey" || Anim.Current.name == "DribbleTight")) Anim.Stop(.15f); }
        void Update()
        {
            if (!Motor || Info == null) return; float v = Motor.Velocity.magnitude; Stamina = Mathf.Clamp(Stamina + Time.deltaTime * (v > 5.8f ? -.030f : v > 3 ? -.004f : .022f), .05f, 1); Anim.Fatigue = Fatigue; if (Power) Power.Charge(Time.deltaTime * (BallController.Instance && BallController.Instance.Owner == this ? .05f : .018f));
            if (Motor.Mode == DriveMode.Locomotion) TryPlantTurn(v);
        }
        /// <summary>Hızlıyken keskin yön değişimi: ayağını basıp dönen klip oynar, gövde bir anda dönmez.</summary>
        void TryPlantTurn(float v)
        {
            if (!CanAct || Info.Role == Position.Goalkeeper || Motor.FaceDirection.sqrMagnitude > .01f) return; Vector3 w = SK.Flat(Motor.DesiredVelocity); bool ball = BallController.Instance && BallController.Instance.Owner == this; if (ball) return;
            if (w.magnitude < .3f) { if (v > 5.2f) StartAction(v > 6.8f ? "SlideStop" : "StopSudden", Motor.Yaw, false, null); return; } float a = Vector3.SignedAngle(transform.forward, w, Vector3.up), m = Mathf.Abs(a);
            if (v < .6f && w.magnitude > 6 && m < 25) { StartAction("Accelerate", Motor.Yaw + a, false, null); return; } if (v < 3.4f || m < 62) return; string n = m > 158 ? "Turn180" : m > 113 ? "Turn135" : "Turn90"; float clip = m > 158 ? 180 : m > 113 ? 135 : 90; StartAction(n + (a > 0 ? "Right" : "Left"), Motor.Yaw + (a - Mathf.Sign(a) * clip), false, null);
        }
    }
}
