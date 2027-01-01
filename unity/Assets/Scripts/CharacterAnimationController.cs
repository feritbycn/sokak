using System;
using UnityEngine;

namespace StreetKings
{
    /// <summary>Animator köprüsü: konuşma ağacı koşu hızına bağlıdır, aksiyonlar ada göre çapraz geçişle oynatılır.</summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterAnimationController : MonoBehaviour
    {
        public Animator Anim { get; private set; }
        public ClipMeta Current { get; private set; }
        public float ActionTime { get; private set; }
        public bool Busy { get { return Current != null; } }
        public Transform LookTarget; public float Fatigue;
        static readonly int MX = Animator.StringToHash("MoveX"), MY = Animator.StringToHash("MoveY"), SPD = Animator.StringToHash("CycleSpeed"), TIR = Animator.StringToHash("Fatigue");
        CharacterMotor motor; string locomotion = "Locomotion_Normal", baseLoco; float speed = 1, idleTimer, sx, sy; Action onEnd; bool keeper; Transform spine, chest, neck, head; float lookW; string[] idles;
        static readonly string[] fieldIdles = { "ShiftWeight", "TrackBall", "CallForPass", "PointSpace", "Shout", "PointMark", "FixJersey", "LookRight", "LookLeft", "Breathe" };
        static readonly string[] tiredIdles = { "TiredKnees", "TiredBreathe" };

        public void Setup(PlayerInfo i, CharacterMotor m)
        {
            Anim = GetComponent<Animator>(); Anim.applyRootMotion = false; Anim.updateMode = AnimatorUpdateMode.Normal; Anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms; motor = m; keeper = i.Role == Position.Goalkeeper;
            locomotion = baseLoco = keeper ? "Locomotion_Keeper" : "Locomotion_" + i.style; spine = Anim.GetBoneTransform(HumanBodyBones.Spine); chest = Anim.GetBoneTransform(HumanBodyBones.Chest); neck = Anim.GetBoneTransform(HumanBodyBones.Neck); head = Anim.GetBoneTransform(HumanBodyBones.Head);
            Anim.Play(locomotion, 0, UnityEngine.Random.value); idleTimer = UnityEngine.Random.Range(1.5f, 7f);   // aynı takım aynı anda aynı animasyonu oynatmaz
        }
        public string LocomotionState { get { return locomotion; } }
        public float CyclePhase { get { AnimatorStateInfo s = Anim.IsInTransition(0) ? Anim.GetNextAnimatorStateInfo(0) : Anim.GetCurrentAnimatorStateInfo(0); return Mathf.Repeat(s.normalizedTime, 1); } }
        public float CycleLength { get { float v = motor.Velocity.magnitude; return v < 2 ? 1f : v < 4 ? .74f : v < 6 ? .62f : .52f; } }

        /// <returns>false: klip yok. Boş durum asla oynatılmaz.</returns>
        public bool Play(string n, float fade = .09f, float spd = 1, Action end = null)
        {
            ClipMeta c = ClipLibrary.Get(n); if (c == null || !Anim.HasState(0, Animator.StringToHash(n))) { Debug.LogError("Animasyon durumu yok: " + n, this); return false; }
            StopUpper(); Current = c; ActionTime = 0; speed = spd; onEnd = end; Anim.speed = spd; Anim.CrossFadeInFixedTime(n, fade / spd, 0, 0); return true;
        }
        public void PlayUpper(string n) { int h = Animator.StringToHash(n); if (Anim.layerCount > 1 && Anim.HasState(1, h)) { Anim.SetLayerWeight(1, 1); Anim.CrossFadeInFixedTime(h, .2f, 1, 0); } }
        void StopUpper() { if (Anim.layerCount > 1) Anim.CrossFadeInFixedTime("Empty", .1f, 1, 0); }
        public void Stop(float fade = .16f) { if (Current == null) return; Current = null; onEnd = null; Anim.speed = 1; Anim.CrossFadeInFixedTime(locomotion, fade, 0); motor.EndTrajectory(); idleTimer = UnityEngine.Random.Range(2f, 7f); }

        /// <summary>Top varken top sürme ağacı, yokken kişisel koşu ağacı. foot: -1 sol, +1 sağ.</summary>
        public void SetDribbling(bool on, float foot)
        {
            if (keeper) return; string w = on ? "Locomotion_Dribble" : baseLoco; Anim.SetFloat("DribbleStyle", foot > .14f ? 3 : foot > .03f ? 1 : foot < -.03f ? 2 : 0, .15f, Time.deltaTime); if (w == locomotion) return;
            float ph = CyclePhase; locomotion = w; if (Current == null) Anim.CrossFade(w, .25f, 0, ph);
        }
        void Update()
        {
            if (!Anim || motor.Mode == DriveMode.Ragdoll) return;
            // animasyon adım uzunluğu = gerçek hız: harman parametresi m/sn'dir, oyuncu ölçeğine bölünür
            Vector3 v = motor.LocalVelocity / motor.Scale; float k = 1 - Mathf.Exp(-14 * Time.deltaTime); sx = Mathf.Lerp(sx, v.x, k); sy = Mathf.Lerp(sy, v.z, k);
            Anim.SetFloat(MX, sx); Anim.SetFloat(MY, sy); Anim.SetFloat(TIR, Fatigue);
            float real = new Vector2(v.x, v.z).magnitude; Anim.SetFloat(SPD, real < .4f ? 1 : Mathf.Clamp(real / Mathf.Max(.4f, Mathf.Min(new Vector2(sx, sy).magnitude, 8.4f)), .8f, 1.25f));
            if (Current != null)
            {
                ActionTime += Time.deltaTime * speed;
                if (!Current.loop && ActionTime >= Current.duration - .02f) { Action e = onEnd; Stop(.18f); if (e != null) e(); }
                return;
            }
            idleTimer -= Time.deltaTime; if (idleTimer > 0) return; idleTimer = UnityEngine.Random.Range(3.5f, 9f);
            if (keeper) return; string[] set = Fatigue > .7f ? tiredIdles : fieldIdles; string pick = set[UnityEngine.Random.Range(0, set.Length)];
            PlayUpper(pick);   // bacaklar koşu ağacında kalır; yalnızca üst gövde
        }

        /// <summary>FootIK'ten önce: dönüş yatışı, bakış ve yorgunluk nefesi.</summary>
        public void ApplyProcedural()
        {
            if (!Anim || motor.Mode == DriveMode.Ragdoll) return;
            if (motor.Mode == DriveMode.Locomotion && spine && Mathf.Abs(motor.Lean) > .2f) { Quaternion q = Quaternion.AngleAxis(-motor.Lean, transform.forward); spine.rotation = Quaternion.Slerp(Quaternion.identity, q, .55f) * spine.rotation; }
            if (Fatigue > .35f && chest && !Busy) chest.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * Mathf.Lerp(4, 8, Fatigue)) * 3.5f * Fatigue, transform.right) * chest.rotation;
            bool can = LookTarget && head && !Busy; lookW = Mathf.MoveTowards(lookW, can ? .8f : 0, Time.deltaTime * 4); if (lookW <= .01f || !LookTarget) return;
            Vector3 d = LookTarget.position - head.position; if (d.sqrMagnitude < .04f) return; Vector3 l = transform.InverseTransformDirection(d.normalized);
            float y = Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, -68, 68), p = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(l.y, -1, 1)) * Mathf.Rad2Deg, -28, 32);
            Quaternion q1 = Quaternion.AngleAxis(y * .4f * lookW, Vector3.up), q2 = Quaternion.AngleAxis(y * .6f * lookW, Vector3.up) * Quaternion.AngleAxis(p * .35f * lookW, transform.right); if (neck) neck.rotation = q1 * neck.rotation; head.rotation = q2 * head.rotation;
        }
    }
}
