using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StreetKings
{
    /// <summary>4'e 4 sokak maçı: saha, oyuncular, yapay zekâ, skor ve akış.</summary>
    public class MatchManager : MonoBehaviour
    {
        public static string HomeTeam = "01_Asphalt_Crew", AwayTeam = "10_Bosphorus_Crew";
        public float halfLength = 15, halfWidth = 9, goalWidth = 4, goalHeight = 2.2f, matchSeconds = 180;
        public bool autoPlay;
        public readonly List<FootballPlayer>[] Squads = { new List<FootballPlayer>(), new List<FootballPlayer>() };
        public int[] Score = new int[2]; public bool Playing { get; private set; } public float TimeLeft { get; private set; } public float GroundY { get { return 0; } } public FootballPlayer Controlled { get; private set; } public string Banner { get; private set; }
        TouchControls input; BallController ball; float charge; bool charging, sprintWas; readonly Dictionary<FootballPlayer, float> think = new Dictionary<FootballPlayer, float>();

        void Start()
        {
            Banner = ""; BuildPitch(); StreetKingsAssets A = StreetKingsAssets.Instance; if (!A || !A.ballPrefab) { Banner = "Street Kings > Projeyi Kur menüsünü çalıştırın"; Debug.LogError(Banner); enabled = false; return; }
            ball = Instantiate(A.ballPrefab).GetComponent<BallController>(); Spawn(0, HomeTeam); Spawn(1, AwayTeam); input = gameObject.AddComponent<TouchControls>(); input.Build(this); TimeLeft = matchSeconds; GameAudio.Crowd(); StartCoroutine(KickOff(0));
        }
        public List<FootballPlayer> Opponents(FootballPlayer p) { return Squads[1 - p.Team]; }
        public List<FootballPlayer> Mates(FootballPlayer p) { return Squads[p.Team]; }
        public Vector3 GoalCenter(int team) { return new Vector3(0, 0, team == 0 ? -halfLength : halfLength); }
        float Face(int team) { return team == 0 ? 0 : 180; }

        void Spawn(int t, string folder)
        {
            foreach (PlayerInfo i in Roster.Team(folder)) { GameObject pf = StreetKingsAssets.Instance.Prefab(i.id); if (!pf) { Debug.LogError("Prefab yok: " + i.id); continue; } GameObject g = Instantiate(pf, Home(t, i.Role), Quaternion.Euler(0, Face(t), 0)); g.name = i.player; FootballPlayer p = g.GetComponent<FootballPlayer>(); p.Setup(t, this); if (i.Role == Position.Goalkeeper) p.MakeKeeper(GoalCenter(t) + Quaternion.Euler(0, Face(t), 0) * Vector3.forward * .3f, Face(t)); Squads[t].Add(p); think[p] = Random.value; }
        }
        Vector3 Home(int t, Position r) { float s = t == 0 ? -1 : 1; switch (r) { case Position.Goalkeeper: return new Vector3(0, 0, s * (halfLength - .9f)); case Position.Defender: return new Vector3(s * 2f, 0, s * 8.5f); case Position.Midfielder: return new Vector3(-s * 3.6f, 0, s * 5f); default: return new Vector3(s * 1.5f, 0, s * 2.2f); } }

        IEnumerator KickOff(int team)
        {
            Playing = false; ball.Place(new Vector3(0, SK.BallRadius, 0));
            foreach (List<FootballPlayer> q in Squads) foreach (FootballPlayer p in q) { p.Celebration.Stop(); p.Anim.Stop(.1f); p.Contacts.Cancel(); p.Motor.Teleport(Home(p.Team, p.Info.Role), Face(p.Team)); p.Motor.SetMode(DriveMode.Frozen); }
            FootballPlayer k = Squads[team].Find(x => x.Info.Role == Position.Forward); if (k) k.Motor.Teleport(new Vector3(0, 0, team == 0 ? -.45f : .45f), Face(team)); Controlled = team == 0 ? k : Squads[0].Find(x => x.Info.Role == Position.Forward); yield return new WaitForSeconds(1.2f); GameAudio.Whistle(); foreach (List<FootballPlayer> q in Squads) foreach (FootballPlayer p in q) p.Motor.SetMode(DriveMode.Locomotion); ball.SetOwner(k); Playing = true;
        }
        void Update()
        {
            if (!ball) return; if (!Playing) return; TimeLeft -= Time.deltaTime; if (TimeLeft <= 0) { Playing = false; GameAudio.Whistle(); Banner = Score[0] == Score[1] ? "Berabere" : Score[0] > Score[1] ? "Kazandın!" : "Kaybettin"; foreach (List<FootballPlayer> q in Squads) foreach (FootballPlayer p in q) p.Motor.DesiredVelocity = Vector3.zero; return; }
            Vector3 b = ball.Body.position; for (int s = 0; s < 2; s++) if (Mathf.Abs(b.z) > halfLength + SK.BallRadius && (b.z < 0) == (s == 0) && Mathf.Abs(b.x) < goalWidth * .5f && b.y < goalHeight) { StartCoroutine(Goal(1 - s)); return; }
            if (b.y < -1 || Mathf.Abs(b.x) > halfWidth + 2 || Mathf.Abs(b.z) > halfLength + 3) ball.Place(new Vector3(Mathf.Clamp(b.x, -halfWidth + 1, halfWidth - 1), .5f, Mathf.Clamp(b.z, -halfLength + 2, halfLength - 2)));
            SelectControlled(); if (!autoPlay) Human(); foreach (List<FootballPlayer> q in Squads) foreach (FootballPlayer p in q) { p.IsHuman = p == Controlled && !autoPlay; if (!p.IsHuman && p.Info.Role != Position.Goalkeeper) Think(p); }
        }
        IEnumerator Goal(int team)
        {
            Playing = false; Score[team]++; Banner = "GOOOL!"; GameAudio.Crowd(1); FootballPlayer s = ball.LastTouch && ball.LastTouch.Team == team ? ball.LastTouch : Nearest(Squads[team], ball.Body.position, true); ball.SetOwner(null); Vector3 crowd = new Vector3((s.transform.position.x >= 0 ? 1 : -1) * (halfWidth - 1.6f), 0, GoalCenter(1 - team).z * .6f); s.Power.Charge(.35f);
            s.Celebration.Scorer(crowd, Camera.main ? Camera.main.transform : null); int i = 0; foreach (FootballPlayer p in Squads[team]) if (p != s && p.Info.Role != Position.Goalkeeper) p.Celebration.Mate(s, i++); i = 0; foreach (FootballPlayer p in Squads[1 - team]) p.Celebration.Concede(i++); if (MatchCamera.Instance) MatchCamera.Instance.Follow(s, 6.5f); yield return new WaitForSeconds(7.5f); Banner = ""; yield return KickOff(1 - team);
        }
        FootballPlayer Nearest(List<FootballPlayer> l, Vector3 p, bool field) { FootballPlayer b = null; float d = 1e9f; foreach (FootballPlayer f in l) { if (field && f.Info.Role == Position.Goalkeeper || !f.CanPlay) continue; float q = SK.FlatDistance(f.transform.position, p); if (q < d) { d = q; b = f; } } return b ? b : l[0]; }
        void SelectControlled()
        {
            FootballPlayer o = ball.Owner; if (o && o.Team == 0 && o.Info.Role != Position.Goalkeeper) { Controlled = o; return; } FootballPlayer n = Nearest(Squads[0], ball.Predict(.35f), true); if (Controlled == null || !Controlled.CanPlay) { Controlled = n; return; } if (Controlled.Anim.Busy) return; if (input.Switch || SK.FlatDistance(n.transform.position, ball.Body.position) + 2.2f < SK.FlatDistance(Controlled.transform.position, ball.Body.position)) Controlled = n;
        }
        Vector3 Aim(FootballPlayer p, float side) { Vector3 g = GoalCenter(1 - p.Team); FootballPlayer k = Squads[1 - p.Team].Find(x => x.Info.Role == Position.Goalkeeper); float gx = Mathf.Abs(side) > .15f ? Mathf.Sign(side) : k && k.transform.position.x > 0 ? -1 : 1; return g + new Vector3(gx * goalWidth * .38f, Random.value < .5f ? .45f : 1.55f, 0); }

        void Human()
        {
            FootballPlayer p = Controlled; if (!p || !p.CanPlay) return; Vector3 m = input.Move; if (MatchCamera.Instance) m = MatchCamera.Instance.Orient(m); bool own = ball.Owner == p; FootballPlayer foe = Nearest(Opponents(p), p.transform.position, true);
            float sp = m.magnitude < .1f ? 0 : input.Sprint && p.Stamina > .12f ? p.Motor.MaxSpeed : Mathf.Lerp(1.4f, 5f, m.magnitude); p.Motor.DesiredVelocity = m.normalized * sp; p.Motor.FaceDirection = !own && input.Defend ? SK.Flat(ball.Body.position - p.transform.position) : Vector3.zero; if (!own && input.Defend) p.Motor.DesiredVelocity = Vector3.ClampMagnitude(p.Motor.DesiredVelocity, 2.3f);
            bool still = m.magnitude < .1f; float fd = SK.FlatDistance(foe.transform.position, p.transform.position);
            if (!still) p.EndStance(); if (own && p.CanAct) { if (input.Defend && fd < 2.5f && p.Stance("ShieldBall")) return; if (!still && p.Motor.Velocity.magnitude < 1.5f && Vector3.Dot(m.normalized, p.transform.forward) < -.7f && p.Stance("PullBack")) return; if (still && fd < 2 && p.Stance("DribbleTight")) return; if (input.Sprint && !sprintWas && !still && p.Motor.Velocity.magnitude > 1.5f && p.StartAction("KnockAhead", p.Motor.Yaw, true, delegate { return p.transform.forward * (p.Motor.MaxSpeed + 1.2f); })) { sprintWas = true; return; } }
            sprintWas = input.Sprint; if (!own && input.Defend && still && p.CanAct) p.Stance(ball.Owner && ball.Owner.Team != p.Team && SK.FlatDistance(ball.Body.position, p.transform.position) < 3 ? "Jockey" : "DefendStance");
            if (p.Anim.Current != null && (input.PassDown || input.ShootDown || input.ShootHeld || input.SkillDown)) p.EndStance();
            bool near = SK.FlatDistance(ball.Body.position, p.transform.position) < 2.2f && !ball.Held && (ball.Owner == null || own);
            if (near && input.ShootHeld) { charging = true; charge = Mathf.Min(1, charge + Time.deltaTime * 1.25f); }
            if (charging && !input.ShootHeld) { p.Shooting.Shoot(Aim(p, m.x * (p.Team == 0 ? 1 : 1)), Mathf.Max(.35f, charge), input.Curve, input.ShootTap && charge < .12f && Time.timeScale > 0 && input.Defend); charging = false; charge = 0; return; } if (charging) return; charge = 0;
            if (input.PassDown) { if (near) { FootballPlayer t = p.Passing.BestReceiver(m, Mates(p), Opponents(p)); p.Passing.Pass(t, Opponents(p), input.Sprint, input.Curve); } else p.Tackling.Tackle(foe, input.Sprint); }
            if (input.ShootDown && !near) p.Tackling.Tackle(foe, true);
            if (input.SkillDown) { if (own) { bool wall = Mathf.Abs(p.transform.position.x) > halfWidth - 1.3f; if (wall && Mathf.Abs(p.transform.forward.x) > .6f) p.Skills.Acrobatic(true); else p.Skills.Auto(m, foe && SK.FlatDistance(foe.transform.position, p.transform.position) < 2.4f ? foe : null); } else { FootballPlayer down = Opponents(p).Find(x => x.Anim.Current != null && (x.Anim.Current.name.StartsWith("Fall") || x.Anim.Current.name == "SlideTackle") && SK.FlatDistance(x.transform.position, p.transform.position) < 2); if (down) p.Skills.Acrobatic(false); else p.Tackling.StepInFront(); } }
            if (input.PowerDown) p.Power.Fire(Aim(p, m.x));
        }
        void Think(FootballPlayer p)
        {
            if (!p.CanPlay) return; Vector3 pos = p.transform.position, b = ball.Body.position, goal = GoalCenter(1 - p.Team), own = GoalCenter(p.Team); FootballPlayer o = ball.Owner, foe = Nearest(Opponents(p), pos, true); float df = SK.FlatDistance(foe.transform.position, pos); p.Motor.FaceDirection = Vector3.zero; think[p] -= Time.deltaTime; bool decide = think[p] <= 0; if (decide) think[p] = Random.Range(.25f, .6f);
            if (o == p)
            {
                float dg = SK.FlatDistance(pos, goal); Vector3 dir = SK.Flat(goal - pos).normalized; if (df < 3) { Vector3 away = SK.Flat(pos - foe.transform.position); if (Vector3.Dot(-away, dir) > 0) dir = (dir + Vector3.Cross(Vector3.up, dir) * Mathf.Sign(Vector3.Dot(away, Vector3.Cross(Vector3.up, dir))) * .8f).normalized; } p.Motor.DesiredVelocity = dir * (df > 4 ? 6.4f : 4.6f); if (!decide || !p.CanAct) return;
                if (dg < 13 && p.Power.Ready && Random.value < .6f && p.Power.Fire(Aim(p, 0))) return; if (dg < 9.5f && Random.value < .55f || dg < 14 && Random.value < .12f) { p.Shooting.Shoot(Aim(p, 0), Random.Range(.35f, .95f), Random.value < .25f); return; }
                if (df < 2f && Random.value < p.Info.dribbling * .5f) { p.Skills.Auto(dir, foe); return; } if (df < 2.4f || Random.value < .14f) { FootballPlayer t = p.Passing.BestReceiver(Random.value < .7f ? dir : Vector3.zero, Mates(p), Opponents(p)); p.Passing.Pass(t, Opponents(p), Random.value < .3f); } return;
            }
            Vector3 want; float speed = 5;
            if (p.Passing.Receiving) { want = p.Passing.ReceivePoint(); speed = 6.5f; }
            else if (ball.Held) { want = Vector3.Lerp(Home(p.Team, p.Info.Role), new Vector3(b.x * .3f, 0, 0), .35f); speed = 3.5f; }
            else
            {
                FootballPlayer chaser = Nearest(Squads[p.Team], ball.Predict(.4f), true); bool ours = o && o.Team == p.Team;
                if (!ours && (chaser == p || chaser == Controlled && !autoPlay && Nearest(Squads[p.Team].FindAll(x => x != chaser), b, true) == p && SK.FlatDistance(pos, b) < 5))
                {
                    want = ball.Predict(.3f); speed = 7; float d = SK.FlatDistance(pos, want); if (o) { want += SK.Flat(own - b).normalized * .5f; if (d < 2.2f) { speed = 3.2f; p.Motor.FaceDirection = SK.Flat(b - pos); } if (decide && d < 1.75f && Random.value < .35f + p.Info.defending * .4f) { p.Tackling.Tackle(o, d > 1.2f && Random.value < .5f); return; } }
                    else if (decide && ball.Velocity.magnitude > 9 && d < 1.3f) { p.Tackling.Tackle(foe, false); return; }
                }
                else if (ours) { float s = p.Team == 0 ? 1 : -1; Vector3 h = Home(p.Team, p.Info.Role); want = new Vector3(p.Info.Role == Position.Defender ? -b.x * .35f : Mathf.Clamp(-Mathf.Sign(b.x == 0 ? 1 : b.x) * 4.2f + h.x * .3f, -halfWidth + 1.3f, halfWidth - 1.3f), 0, p.Info.Role == Position.Forward ? Mathf.Clamp(b.z + s * 5, -11, 11) : p.Info.Role == Position.Midfielder ? b.z + s * 1.5f : b.z - s * 5); }
                else { FootballPlayer mark = Opponents(p).Find(x => x.Info.position == (p.Info.Role == Position.Defender ? 3 : p.Info.Role == Position.Forward ? 1 : 2)); want = mark ? Vector3.Lerp(mark.transform.position, own, .28f) : Home(p.Team, p.Info.Role); }
            }
            // ayrışma: oyuncular iç içe girmesin
            foreach (List<FootballPlayer> q in Squads) foreach (FootballPlayer x in q) if (x != p) { Vector3 a = SK.Flat(pos - x.transform.position); if (a.magnitude < 1.1f && x != o) want += a.normalized * (1.1f - a.magnitude) * 1.5f; }
            want.x = Mathf.Clamp(want.x, -halfWidth + .5f, halfWidth - .5f); want.z = Mathf.Clamp(want.z, -halfLength + .6f, halfLength - .6f); Vector3 v = SK.Flat(want - pos); p.Motor.DesiredVelocity = v.magnitude < .3f ? Vector3.zero : Vector3.ClampMagnitude(v * 2.2f, speed); if (v.magnitude < .3f) p.Motor.FaceDirection = SK.Flat(b - pos);
        }

        // ---------------------------------------------------------------- SAHA
        void BuildPitch()
        {
            StreetKingsAssets A = StreetKingsAssets.Instance; Material g = A ? A.groundMaterial : null, w = A ? A.wallMaterial : null, l = A ? A.lineMaterial : null, n = A ? A.netMaterial : null; GameObject root = new GameObject("Saha"); PhysicsSetup.Apply();
            Box(root, "Zemin", new Vector3(0, -.25f, 0), new Vector3(halfWidth * 2 + 14, .5f, halfLength * 2 + 16), g, true).layer = MatchLayers.Ground; float H = 3.2f, gw = goalWidth * .5f;
            foreach (int s in new[] { -1, 1 })
            {
                Box(root, "YanDuvar", new Vector3(s * (halfWidth + .15f), H * .5f, 0), new Vector3(.3f, H, halfLength * 2 + .6f), w, true); foreach (int q in new[] { -1, 1 }) Box(root, "ArkaDuvar", new Vector3(q * (gw + (halfWidth - gw) * .5f), H * .5f, s * (halfLength + .15f)), new Vector3(halfWidth - gw, H, .3f), w, true); Box(root, "UstDuvar", new Vector3(0, goalHeight + (H - goalHeight) * .5f, s * (halfLength + .15f)), new Vector3(goalWidth, H - goalHeight, .3f), w, true);
                foreach (int q in new[] { -1, 1 }) { Box(root, "Direk", new Vector3(q * gw, goalHeight * .5f, s * halfLength), new Vector3(.1f, goalHeight, .1f), l, true); Box(root, "YanAg", new Vector3(q * gw, goalHeight * .5f, s * (halfLength + .9f)), new Vector3(.04f, goalHeight, 1.5f), n, true); } Box(root, "UstDirek", new Vector3(0, goalHeight, s * halfLength), new Vector3(goalWidth + .1f, .1f, .1f), l, true); Box(root, "ArkaAg", new Vector3(0, goalHeight * .5f, s * (halfLength + 1.6f)), new Vector3(goalWidth, goalHeight, .04f), n, true); Box(root, "UstAg", new Vector3(0, goalHeight, s * (halfLength + .95f)), new Vector3(goalWidth, .04f, 1.4f), n, true);
                Box(root, "Cizgi", new Vector3(0, .006f, s * halfLength), new Vector3(halfWidth * 2, .012f, .08f), l, false); Box(root, "CezaCizgi", new Vector3(0, .006f, s * (halfLength - 3.5f)), new Vector3(7, .012f, .08f), l, false); foreach (int q in new[] { -1, 1 }) Box(root, "CezaYan", new Vector3(q * 3.5f, .006f, s * (halfLength - 1.75f)), new Vector3(.08f, .012f, 3.5f), l, false);
            }
            Box(root, "OrtaCizgi", new Vector3(0, .006f, 0), new Vector3(halfWidth * 2, .012f, .08f), l, false); for (int i = 0; i < 36; i++) { float a = i * 10 * Mathf.Deg2Rad; GameObject o = Box(root, "Yuvarlak", new Vector3(Mathf.Cos(a) * 2, .006f, Mathf.Sin(a) * 2), new Vector3(.08f, .012f, .36f), l, false); o.transform.rotation = Quaternion.Euler(0, -i * 10, 0); }
        }
        static GameObject Box(GameObject r, string n, Vector3 p, Vector3 s, Material m, bool col) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.transform.SetParent(r.transform); g.transform.position = p; g.transform.localScale = s; if (m) g.GetComponent<Renderer>().sharedMaterial = m; if (!col) Destroy(g.GetComponent<Collider>()); return g; }
    }
    static class PhysicsSetup { public static void Apply() { Time.fixedDeltaTime = 1f / 60; Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; Physics.defaultSolverIterations = 8; } }
}
