using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreetKings
{
    /// <summary>Kodla kurulan dokunmatik arayüz. Klavye: WASD, J şut, K pas/müdahale, L çalım, I güç, Shift depar, Space savunma, Q değiştir.</summary>
    public class TouchControls : MonoBehaviour
    {
        class Btn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler { public bool held; public int down = -9, up = -9; public void OnPointerDown(PointerEventData e) { held = true; down = Time.frameCount + 1; } public void OnPointerUp(PointerEventData e) { held = false; up = Time.frameCount + 1; } public bool Down { get { return down == Time.frameCount; } } }
        class Stick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler { public Vector2 v; public RectTransform knob; public void OnPointerDown(PointerEventData e) { OnDrag(e); } public void OnDrag(PointerEventData e) { Vector2 p; RectTransform r = (RectTransform)transform; if (RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out p)) { v = Vector2.ClampMagnitude(p / 110, 1); knob.anchoredPosition = v * 90; } } public void OnPointerUp(PointerEventData e) { v = Vector2.zero; knob.anchoredPosition = Vector2.zero; } }
        Btn shoot, pass, skill, power, sprint, defend; Stick stick; Text score, info; Image meter, stamina; MatchManager match; static Sprite disc; static Font font;
        public Vector3 Move { get { Vector3 m = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")); if (stick && stick.v.sqrMagnitude > .01f) m = new Vector3(stick.v.x, 0, stick.v.y); return Vector3.ClampMagnitude(m, 1); } }
        public bool Sprint { get { return sprint.held || Input.GetKey(KeyCode.LeftShift); } } public bool ShootHeld { get { return shoot.held || Input.GetKey(KeyCode.J); } } public bool ShootDown { get { return shoot.Down || Input.GetKeyDown(KeyCode.J); } } public bool ShootTap { get { return true; } } public bool PassDown { get { return pass.Down || Input.GetKeyDown(KeyCode.K); } } public bool SkillDown { get { return skill.Down || Input.GetKeyDown(KeyCode.L); } } public bool PowerDown { get { return power.Down || Input.GetKeyDown(KeyCode.I); } } public bool Defend { get { return defend.held || Input.GetKey(KeyCode.Space); } } public bool Curve { get { return Defend; } } public bool Switch { get { return Input.GetKeyDown(KeyCode.Q); } }

        public static Font UiFont { get { if (!font)
#if UNITY_2022_2_OR_NEWER
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            return font; } }
        static Sprite Disc { get { if (!disc) { int n = 128; Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f)); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(63 - d))); } t.Apply(); disc = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f)); } return disc; } }
        public static Canvas MakeCanvas(string n) { GameObject g = new GameObject(n); Canvas c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; CanvasScaler s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .5f; g.AddComponent<GraphicRaycaster>(); if (!EventSystem.current) { GameObject e = new GameObject("EventSystem"); e.AddComponent<EventSystem>(); e.AddComponent<StandaloneInputModule>(); } return c; }
        public static Image Img(Transform p, Vector2 anchor, Vector2 pos, Vector2 size, Color c, Sprite s) { GameObject g = new GameObject("Img"); g.transform.SetParent(p, false); Image i = g.AddComponent<Image>(); i.sprite = s; i.color = c; RectTransform r = i.rectTransform; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size; return i; }
        public static Text Txt(Transform p, string t, Vector2 anchor, Vector2 pos, Vector2 size, int fs) { GameObject g = new GameObject("Txt"); g.transform.SetParent(p, false); Text x = g.AddComponent<Text>(); x.font = UiFont; x.text = t; x.fontSize = fs; x.alignment = TextAnchor.MiddleCenter; x.color = Color.white; x.raycastTarget = false; RectTransform r = x.rectTransform; r.anchorMin = r.anchorMax = anchor; r.anchoredPosition = pos; r.sizeDelta = size; return x; }
        Btn Button(Transform p, string t, Vector2 pos, float s, Color c) { Image i = Img(p, new Vector2(1, 0), pos, new Vector2(s, s), c, Disc); Txt(i.transform, t, new Vector2(.5f, .5f), Vector2.zero, new Vector2(s, s), 34); return i.gameObject.AddComponent<Btn>(); }
        public void Build(MatchManager m)
        {
            match = m; Transform c = MakeCanvas("MacArayuzu").transform; Image b = Img(c, Vector2.zero, new Vector2(270, 250), new Vector2(330, 330), new Color(1, 1, 1, .16f), Disc); stick = b.gameObject.AddComponent<Stick>(); Image k = Img(b.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(140, 140), new Color(1, 1, 1, .5f), Disc); k.raycastTarget = false; stick.knob = k.rectTransform;
            shoot = Button(c, "ŞUT", new Vector2(-190, 190), 210, new Color(.95f, .3f, .2f, .75f)); pass = Button(c, "PAS", new Vector2(-410, 150), 170, new Color(.2f, .6f, .95f, .75f)); skill = Button(c, "ÇALIM", new Vector2(-370, 335), 160, new Color(.6f, .35f, .9f, .75f)); power = Button(c, "GÜÇ", new Vector2(-170, 400), 160, new Color(1, .7f, .1f, .75f)); sprint = Button(c, "DEPAR", new Vector2(-590, 130), 145, new Color(.2f, .8f, .5f, .7f)); defend = Button(c, "SAVUN", new Vector2(-560, 300), 130, new Color(.5f, .5f, .55f, .7f));
            score = Txt(c, "", new Vector2(.5f, 1), new Vector2(0, -50), new Vector2(900, 70), 46); info = Txt(c, "", new Vector2(.5f, .5f), new Vector2(0, 180), new Vector2(1400, 160), 96); Img(c, new Vector2(.5f, 0), new Vector2(0, 62), new Vector2(360, 16), new Color(0, 0, 0, .5f), null); meter = Img(c, new Vector2(.5f, 0), new Vector2(0, 62), new Vector2(0, 16), new Color(1, .7f, .1f), null); Img(c, new Vector2(.5f, 0), new Vector2(0, 38), new Vector2(360, 12), new Color(0, 0, 0, .5f), null); stamina = Img(c, new Vector2(.5f, 0), new Vector2(0, 38), new Vector2(0, 12), new Color(.3f, .9f, .5f), null);
        }
        void LateUpdate() { if (!match || !score) return; int t = Mathf.Max(0, Mathf.CeilToInt(match.TimeLeft)); score.text = Name(MatchManager.HomeTeam) + "  " + match.Score[0] + " - " + match.Score[1] + "  " + Name(MatchManager.AwayTeam) + "   " + t / 60 + ":" + (t % 60).ToString("00"); info.text = match.Banner; if (match.Controlled) { meter.rectTransform.sizeDelta = new Vector2(360 * match.Controlled.Power.Meter, 16); stamina.rectTransform.sizeDelta = new Vector2(360 * match.Controlled.Stamina, 12); } }
        public static string Name(string f) { int i = f.IndexOf('_'); return (i < 0 ? f : f.Substring(i + 1)).Replace('_', ' '); }
    }
}
