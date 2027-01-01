using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StreetKings
{
    public class CelebrationController : MonoBehaviour
    {
        static readonly string[] solo = { "CelebKneeSlide", "CelebBackflip", "CelebFrontflip", "CelebBreakdance", "CelebRobot", "CelebHandstand", "CelebTaunt" }, runs = { "CelebRunCrowd", "CelebRunCamera", "CelebAirplane" }, sad = { "SadHandsHead", "SadSlump", "SadFrustrated" };
        FootballPlayer me; public void Setup(FootballPlayer p) { me = p; }
        public static string LastSolo { get; private set; }
        public void Stop() { StopAllCoroutines(); me.Motor.DesiredVelocity = Vector3.zero; }
        IEnumerator Act(string n, float max = 9) { bool done = false; me.ForceAction(n, me.Motor.Yaw, delegate { done = true; }); float t = 0; while (!done && t < max && me.Anim.Current != null) { t += Time.deltaTime; yield return null; } }
        IEnumerator RunTo(Vector3 p, float stop, float max, string style) { float t = 0; while (SK.FlatDistance(transform.position, p) > stop && t < max) { t += Time.deltaTime; Vector3 d = SK.Flat(p - transform.position).normalized; ClipMeta c = style != null ? ClipLibrary.Get(style) : null; me.Motor.DesiredVelocity = d * (c != null ? c.velZ * me.Motor.Scale : 5.5f); if (style != null && me.Anim.Current == null) me.Anim.Play(style, .15f); yield return null; } me.Motor.DesiredVelocity = Vector3.zero; if (style != null) me.Anim.Stop(.15f); yield return new WaitForSeconds(.15f); }

        public void Scorer(Vector3 crowd, Transform cam) { StopAllCoroutines(); StartCoroutine(ScorerRoutine(crowd, cam)); }
        IEnumerator ScorerRoutine(Vector3 crowd, Transform cam)
        {
            string run = runs[Random.Range(0, runs.Length)]; Vector3 goal = run == "CelebRunCamera" && cam ? SK.Flat(cam.position) : crowd; yield return RunTo(goal, 2.2f, 2.3f, run); LastSolo = solo[Random.Range(0, solo.Length)]; yield return Act(LastSolo);
            BallController b = BallController.Instance; if (Random.value < .2f && SK.FlatDistance(b.Body.position, transform.position) < 4 && b.Velocity.magnitude < 1) { yield return RunTo(b.Body.position, .45f, 2, null); me.Motor.Teleport(SK.Flat(b.Body.position) + transform.forward * .3f * me.Motor.Scale + Vector3.up * transform.position.y, me.Motor.Yaw); yield return Act("CelebSitBall"); }
            else yield return Act("CelebTeamDance", 3.2f); me.Anim.Stop();
        }
        public void Mate(FootballPlayer scorer, int slot) { StopAllCoroutines(); StartCoroutine(MateRoutine(scorer, slot)); }
        IEnumerator MateRoutine(FootballPlayer s, int slot)
        {
            yield return new WaitForSeconds(Random.Range(.1f, .5f)); float t = 0; while (t < 5) { t += Time.deltaTime; Vector3 w = s.transform.position + Quaternion.Euler(0, slot * 120, 0) * Vector3.forward * 1.0f; Vector3 d = SK.Flat(w - transform.position); if (d.magnitude < .35f && !s.Anim.Busy || t > 4.6f) break; me.Motor.DesiredVelocity = d.magnitude < .3f ? Vector3.zero : Vector3.ClampMagnitude(d * 3, 6); me.Motor.FaceDirection = SK.Flat(s.transform.position - transform.position); yield return null; }
            me.Motor.DesiredVelocity = Vector3.zero; yield return new WaitForSeconds(.15f); yield return Act(slot == 0 ? "CelebHug" : slot == 1 ? "CelebShoulderBump" : "CelebTeamDance", 3.2f); yield return Act("CelebTeamDance", 3.2f); me.Anim.Stop();
        }
        public void Concede(int slot) { StopAllCoroutines(); StartCoroutine(SadRoutine(slot)); }
        IEnumerator SadRoutine(int slot) { me.Motor.DesiredVelocity = Vector3.zero; yield return new WaitForSeconds(Random.Range(.2f, .9f)); if (me.Info.Role == Position.Goalkeeper) { yield return Act(Random.value < .5f ? "GKSitSad" : "GKComplain"); yield break; } yield return Act(sad[slot % sad.Length]); yield return Act(sad[(slot + 1) % sad.Length]); }
    }
}
