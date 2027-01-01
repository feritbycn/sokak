using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StreetKings
{
    /// <summary>Gerçek 3D modelli seçim ekranı: parmakla 360 derece döndürme, nefes, etrafa bakma ve top sektirme.</summary>
    public class CharacterSelect : MonoBehaviour
    {
        public string matchScene = "Match"; int team, slot; GameObject model; FootballPlayer fp; Text title, stats; float spin; BallController ball; List<string> teams;
        void Start()
        {
            teams = Roster.Teams; if (!StreetKingsAssets.Instance || teams.Count == 0) { Debug.LogError("Önce Street Kings > Projeyi Kur menüsünü çalıştırın"); enabled = false; return; }
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.transform.position = new Vector3(0, -.05f, 0); g.transform.localScale = new Vector3(2.6f, .05f, 2.6f); g.layer = MatchLayers.Ground; Destroy(g.GetComponent<Collider>()); BoxCollider bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(6, 2, 6); if (StreetKingsAssets.Instance.groundMaterial) g.GetComponent<Renderer>().sharedMaterial = StreetKingsAssets.Instance.groundMaterial;
            ball = Instantiate(StreetKingsAssets.Instance.ballPrefab).GetComponent<BallController>(); Transform c = TouchControls.MakeCanvas("SecimArayuzu").transform; title = TouchControls.Txt(c, "", new Vector2(.5f, 1), new Vector2(0, -80), new Vector2(1400, 120), 60); stats = TouchControls.Txt(c, "", new Vector2(1, .5f), new Vector2(-330, 60), new Vector2(560, 520), 36); stats.alignment = TextAnchor.MiddleLeft;
            Btn(c, "< Takım", new Vector2(0, .5f), new Vector2(170, 110), delegate { Change(-1, 0); }); Btn(c, "Takım >", new Vector2(0, .5f), new Vector2(170, -10), delegate { Change(1, 0); }); Btn(c, "< Oyuncu", new Vector2(.5f, 0), new Vector2(-220, 90), delegate { Change(0, -1); }); Btn(c, "Oyuncu >", new Vector2(.5f, 0), new Vector2(220, 90), delegate { Change(0, 1); }); Btn(c, "MAÇA ÇIK", new Vector2(1, 0), new Vector2(-240, 90), delegate { MatchManager.HomeTeam = teams[team]; MatchManager.AwayTeam = teams[(team + 1 + Random.Range(0, teams.Count - 1)) % teams.Count]; SceneManager.LoadScene(matchScene); }); Show();
        }
        void Btn(Transform p, string t, Vector2 a, Vector2 pos, UnityEngine.Events.UnityAction act) { Image i = TouchControls.Img(p, a, pos, new Vector2(300, 90), new Color(.1f, .12f, .2f, .85f), null); Button b = i.gameObject.AddComponent<Button>(); b.onClick.AddListener(act); TouchControls.Txt(i.transform, t, new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 90), 38); }
        void Change(int dt, int ds) { team = (team + dt + teams.Count) % teams.Count; slot = (slot + ds + 4) % 4; Show(); }
        void Show()
        {
            StopAllCoroutines(); if (model) Destroy(model); PlayerInfo i = Roster.Team(teams[team])[slot]; model = Instantiate(StreetKingsAssets.Instance.Prefab(i.id), Vector3.zero, Quaternion.Euler(0, 180, 0)); fp = model.GetComponent<FootballPlayer>(); fp.Setup(0, null); ball.Place(new Vector3(0, SK.BallRadius, -.5f)); string[] r = { "Kaleci", "Defans", "Orta saha", "Forvet" };
            title.text = TouchControls.Name(i.teamFolder) + "  •  " + i.player + "  #" + i.number.ToString("00"); stats.text = r[i.position] + "\n\nHız  " + Bar(i.speed) + "\nGüç  " + Bar(i.strength) + "\nŞut  " + Bar(i.shooting) + "\nPas  " + Bar(i.passing) + "\nÇalım  " + Bar(i.dribbling) + "\nSavunma  " + Bar(i.defending) + "\n\n" + SpecialPowerController.Titles[i.power]; StartCoroutine(Loop());
        }
        static string Bar(float v) { return Mathf.RoundToInt(v * 99).ToString(); }
        IEnumerator Loop()
        {
            string[] seq = { "Breathe", "LookRight", "AirJuggle", "LookLeft", "KneeJuggle" }; int k = 0; yield return null;
            while (true)
            {
                string n = seq[k++ % seq.Length]; ClipMeta c = ClipLibrary.Get(n); float yaw = fp.Motor.Yaw; fp.ForceAction(n, yaw, null, .2f);
                if (c.HasContact)
                {   // döngülü sektirme: her temas topu fizik hızıyla bir sonraki temasa yollar
                    fp.Anim.LookTarget = ball.transform; Vector3 up = fp.Motor.ClipToWorld(c.contacts[0].Position) + Vector3.up * .01f; ball.LetThrough(fp, 99); ball.Place(up); ball.LetThrough(fp, 99);
                    for (int i = 0; i < 6; i++) { ContactMeta b = c.contacts[1 + i % 2]; float T = c.duration * .5f; SK.SetVel(ball.Body, SK.Ballistic(ball.Body.position, fp.Motor.ClipToWorld(b.Position), T, false)); ball.Body.useGravity = true; float e = Time.time + T; while (Time.time < e) yield return null; }
                    fp.Anim.Stop(.25f); ball.Strike(fp, fp.transform.forward * .6f); yield return new WaitForSeconds(.4f);
                }
                else { yield return new WaitForSeconds(c.loop ? Mathf.Min(c.duration, 3) : c.duration); fp.Anim.Stop(.25f); yield return new WaitForSeconds(.3f); }
            }
        }
        void Update()
        {
            if (!fp) return; bool ui = EventSystem.current && (Input.touchCount > 0 ? EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId) : EventSystem.current.IsPointerOverGameObject()); float dx = 0;
            if (!ui) { if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Moved) dx = Input.GetTouch(0).deltaPosition.x; else if (Input.touchCount == 0 && Input.GetMouseButton(0)) dx = Input.GetAxis("Mouse X") * 18; }
            spin = Mathf.Abs(dx) > .01f ? -dx * .35f : Mathf.Lerp(spin, 0, Time.deltaTime * 5); pivot += spin;   // kamera karakterin çevresinde döner: top fiziği bozulmaz
            Camera c = Camera.main; if (c) { Vector3 o = Quaternion.Euler(0, 180 - pivot, 0) * new Vector3(0, 1.15f, 3.9f); c.transform.position = o; c.transform.LookAt(new Vector3(0, .95f, 0)); c.fieldOfView = 36; }
        }
        float pivot;
    }
}
