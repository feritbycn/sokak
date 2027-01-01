using UnityEngine;

namespace StreetKings
{
    public class SkillMoveController : MonoBehaviour
    {
        public static readonly string[] Ground = { "StepOver", "DoubleStepOver", "Elastico", "Roulette", "BodyFeint", "FakeShot", "FakePass", "SolePull", "BehindBack", "HocusPocus", "SpinShield", "Nutmeg", "RainbowFlick", "FlickOver", "HeelLift" };
        public static readonly string[] Freestyle = { "AroundTheWorld", "NeckStall", "KneeJuggle", "AirJuggle", "ShoulderJuggle" };
        FootballPlayer me; public string Active { get; private set; }
        float started; int index;
        public void Setup(FootballPlayer p) { me = p; }
        public bool InSkill { get { return Active != null && me.Anim.Current != null && me.Anim.Current.name == Active; } }

        public bool Auto(Vector3 input, FootballPlayer foe)
        {
            if (BallController.Instance.Body.position.y > .5f) { string f = Freestyle[index++ % 2]; return Do(f, foe); }
            if (foe) { Vector3 r = transform.InverseTransformPoint(foe.transform.position); if (r.z > .5f && r.z < 1.9f && Mathf.Abs(r.x) < .6f) { float k = Random.value; return Do(k < .3f ? "Nutmeg" : k < .5f ? "RainbowFlick" : k < .65f ? "FlickOver" : k < .8f ? "Roulette" : "Elastico", foe); } if (r.z < 0 && r.magnitude < 1.6f) return Do(Random.value < .5f ? "SpinShield" : "HeelLift", foe); }
            return Do(Ground[index++ % Ground.Length], foe);
        }
        public bool Do(string n, FootballPlayer foe = null)
        {
            if (!me.CanAct) return false; ClipMeta c = ClipLibrary.Get(n); if (c == null) return false; BallController bl = BallController.Instance; if (c.HasContact && bl.Owner != me && (bl.Owner || SK.FlatDistance(bl.Body.position, transform.position) > 1.2f)) return false;
            if (!me.StartAction(n, me.Motor.Yaw, c.HasContact, null, 0, 1, delegate { Active = null; })) return false; Active = n; started = Time.time; me.SpendStamina(.05f);
            if (foe && (n == "Nutmeg" || n == "RainbowFlick" || n == "FlickOver" || n == "HeelLift")) BallController.Instance.LetThrough(foe, 1.1f);
            return true;
        }
        /// <summary>Duvar yakınsa duvardan, rakip yerdeyse üzerinden atla.</summary>
        public bool Acrobatic(bool wall) { return Do(wall ? "WallTrick" : "LeapOver"); }
        /// <summary>Savunmacı doğru anda girerse çalım bozulur, oyuncu dengesini kaybeder.</summary>
        public bool TryBreak(FootballPlayer tackler, float tackleTime)
        {
            if (!InSkill) return false; float t = (Time.time - started) / me.Anim.Current.duration; bool window = t > .12f && t < .55f; float chance = (window ? .75f : .2f) * tackler.Info.defending / Mathf.Max(.3f, me.Info.dribbling) * .8f; if (Random.value > chance) return false;
            Break(); return true;
        }
        public void Break() { Active = null; me.Contacts.Cancel(); BallController.Instance.SetOwner(null); me.ForceAction("LoseBalance", me.Motor.Yaw, delegate { me.ForceAction("RegainBalance", me.Motor.Yaw, null); }); }
    }
}
