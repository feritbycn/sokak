using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreetKings.EditorTools
{
    /// <summary>Menü: Street Kings > Projeyi Kur. FBX'leri Humanoid yapar, klipleri/olayları ayarlar, controller, malzeme, prefab ve sahneleri üretir.</summary>
    public static class StreetKingsBuilder
    {
        const string C = "Assets/Characters/", RES = "Assets/Resources/StreetKings/", REF = C + "Rigs/SK_Reference.fbx";
        static Shader lit; static bool urp;

        [MenuItem("Street Kings/Projeyi Kur (hepsi)", priority = 0)]
        public static void BuildAll()
        {
            try { DetectPipeline(); Textures(); Avatar reference = Humanoid(REF); if (!reference) { Debug.LogError("Referans avatar oluşturulamadı"); return; } Clips(reference); AnimatorController field = Controller("SK_Field", false), keeper = Controller("SK_Keeper", true); StreetKingsAssets assets = Assets_(); Characters(assets, field, keeper); Ball(assets); EditorUtility.SetDirty(assets); AssetDatabase.SaveAssets(); Scenes(); Player(); StreetKingsValidator.Run(); }
            finally { EditorUtility.ClearProgressBar(); }
        }
        static void Bar(string t, float f) { EditorUtility.DisplayProgressBar("Street Kings", t, f); }
        static void Dir(string p) { if (!Directory.Exists(p)) { Directory.CreateDirectory(p); AssetDatabase.Refresh(); } }
        static void DetectPipeline() { urp = GraphicsSettings.currentRenderPipeline != null; lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"); if (!lit) { urp = false; lit = Shader.Find("Standard"); } }

        // ---------------------------------------------------------------- DOKU
        static void Textures()
        {
            string[] all = AssetDatabase.FindAssets("t:Texture2D", new[] { C + "Textures" }).Select(AssetDatabase.GUIDToAssetPath).ToArray(); int k = 0;
            foreach (string p in all)
            {
                Bar("Dokular: " + Path.GetFileName(p), (float)k++ / all.Length); TextureImporter i = AssetImporter.GetAtPath(p) as TextureImporter; if (i == null) continue; bool pal = p.Contains("Palettes"), nrm = p.Contains("_Normal"), lin = nrm || p.Contains("Smoothness") || p.Contains("_AO") || p.Contains("Roughness") || p.Contains("Mask"); i.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = !lin; i.mipmapEnabled = !pal; i.filterMode = pal ? FilterMode.Point : FilterMode.Trilinear; i.anisoLevel = pal ? 0 : 4; i.wrapMode = pal ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; i.maxTextureSize = 4096; if (pal) i.textureCompression = TextureImporterCompression.Uncompressed;
                if (!pal) { TextureImporterPlatformSettings a = i.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = p.Contains("_4K") ? 2048 : 1024; a.format = TextureImporterFormat.ASTC_6x6; i.SetPlatformTextureSettings(a); } i.SaveAndReimport();
            }
        }

        // ---------------------------------------------------------------- HUMANOID
        static readonly string[] map = { "Hips:Hips", "Spine:Spine", "Chest:Chest", "Neck:Neck", "Head:Head" }, side = { "Shoulder", "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Toes" };
        static Transform Find(Transform r, string n) { if (r.name == n) return r; foreach (Transform c in r) { Transform f = Find(c, n); if (f) return f; } return null; }
        static Avatar Humanoid(string path)
        {
            ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter; if (mi == null) { Debug.LogError("Model yok: " + path); return null; }
            mi.globalScale = 1; mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false; mi.importAnimation = false; mi.isReadable = false; mi.meshCompression = ModelImporterMeshCompression.Low; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.optimizeGameObjects = false; mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar; mi.SaveAndReimport();
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path), g = Object.Instantiate(asset); g.name = asset.name; g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
            List<HumanBone> hb = new List<HumanBone>(); HumanLimit lim = new HumanLimit(); lim.useDefaultValues = true; System.Action<string, string> add = delegate (string human, string bone) { if (!Find(g.transform, bone)) { Debug.LogError(path + ": kemik yok " + bone); return; } HumanBone b = new HumanBone(); b.humanName = human; b.boneName = bone; b.limit = lim; hb.Add(b); };
            foreach (string s in map) { string[] q = s.Split(':'); add(q[1], q[0]); } foreach (string s in new[] { "Left", "Right" }) { foreach (string b in side) add(s + b, s + b); add(s + " Middle Proximal", s + "Fingers"); add(s + " Thumb Proximal", s + "Thumb"); }
            // A-poz -> T-poz: yalnızca avatar tanımı için; bağlama pozu ve görünüm değişmez
            foreach (string s in new[] { "Left", "Right" }) { Transform u = Find(g.transform, s + "UpperArm"), l = Find(g.transform, s + "LowerArm"), h = Find(g.transform, s + "Hand"), f = Find(g.transform, s + "Fingers"); Vector3 d = Vector3.right * Mathf.Sign(u.position.x - Find(g.transform, "Chest").position.x); Align(u, l, d); Align(l, h, d); if (f) Align(h, f, d); foreach (string q in new[] { "UpperLeg>LowerLeg", "LowerLeg>Foot" }) { string[] z = q.Split('>'); Align(Find(g.transform, s + z[0]), Find(g.transform, s + z[1]), Vector3.down); } Transform foot = Find(g.transform, s + "Foot"), toe = Find(g.transform, s + "Toes"); Vector3 fd = toe.position - foot.position; Vector3 want = new Vector3(0, fd.y, Mathf.Sqrt(Mathf.Max(1e-6f, fd.x * fd.x + fd.z * fd.z))); foot.rotation = Quaternion.FromToRotation(fd, want) * foot.rotation; }
            List<SkeletonBone> sk = new List<SkeletonBone>(); foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) { SkeletonBone b = new SkeletonBone(); b.name = t.name; b.position = t.localPosition; b.rotation = t.localRotation; b.scale = t.localScale; sk.Add(b); } Object.DestroyImmediate(g);
            HumanDescription hd = new HumanDescription(); hd.human = hb.ToArray(); hd.skeleton = sk.ToArray(); hd.upperArmTwist = .5f; hd.lowerArmTwist = .5f; hd.upperLegTwist = .5f; hd.lowerLegTwist = .5f; hd.armStretch = .05f; hd.legStretch = .05f; hd.feetSpacing = 0; hd.hasTranslationDoF = false;
            mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.humanDescription = hd; mi.SaveAndReimport(); Avatar a = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault(); if (!a || !a.isValid || !a.isHuman) { Debug.LogError("Geçersiz Humanoid avatar: " + path); return null; } return a;
        }
        static void Align(Transform a, Transform b, Vector3 d) { a.rotation = Quaternion.FromToRotation(b.position - a.position, d) * a.rotation; }

        // ---------------------------------------------------------------- KLIPLER
        static void Clips(Avatar src)
        {
            List<ClipMeta> all = ClipLibrary.All.ToList(); int k = 0; AssetDatabase.StartAssetEditing();
            try
            {
                foreach (ClipMeta c in all)
                {
                    string p = "Assets/Animations/" + c.category + "/" + c.name + ".fbx"; Bar("Animasyon: " + c.title, (float)k++ / all.Count); ModelImporter mi = AssetImporter.GetAtPath(p) as ModelImporter; if (mi == null) { Debug.LogError("Klip dosyası yok: " + p); continue; }
                    mi.globalScale = 1; mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = src; mi.importAnimation = true; mi.animationCompression = ModelImporterAnimationCompression.Optimal; mi.animationRotationError = .15f; mi.animationPositionError = .15f;
                    ModelImporterClipAnimation[] d = mi.defaultClipAnimations; if (d.Length == 0) { Debug.LogError("Klip boş: " + p); continue; } ModelImporterClipAnimation a = d[0]; a.name = c.name; a.firstFrame = 0; a.lastFrame = c.frames - 1; a.loopTime = c.loop; a.loopPose = false; a.lockRootRotation = true; a.keepOriginalOrientation = true; a.lockRootHeightY = true; a.keepOriginalPositionY = true; a.heightFromFeet = false; a.lockRootPositionXZ = true; a.keepOriginalPositionXZ = true; a.events = Events(c); mi.clipAnimations = new[] { a }; EditorUtility.SetDirty(mi); AssetDatabase.WriteImportSettingsIfDirty(p); AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                }
            }
            finally { AssetDatabase.StopAssetEditing(); AssetDatabase.Refresh(); }
        }
        static AnimationEvent[] Events(ClipMeta c)
        {
            List<AnimationEvent> e = new List<AnimationEvent>(); System.Action<float, string, string, int> add = delegate (float t, string f, string s, int i) { AnimationEvent a = new AnimationEvent(); a.time = Mathf.Clamp01(t / c.duration) * .998f; a.functionName = f; a.stringParameter = s; a.intParameter = i; a.messageOptions = SendMessageOptions.DontRequireReceiver; e.Add(a); };
            if (c.contacts != null) for (int i = 0; i < c.contacts.Length; i++) add(c.contacts[i].t, "OnBallContact", c.name, i); if (c.hitTime > 0) add(c.hitTime, "OnHit", c.name, 0);
            if (!c.loop) { float ct = c.HasContact ? c.contacts[c.contacts.Length - 1].t : c.duration * .5f; add(0, "OnPhase", "start", 0); add(ct, "OnPhase", "contact", 0); add(Mathf.Lerp(ct, c.duration, .5f), "OnPhase", "recover", 0); add(c.duration, "OnPhase", "end", 0); }
            for (int i = 0; c.plantR != null && i < c.plantR.Length; i += 2) if (c.plantR[i] > .02f) add(c.plantR[i], "OnFootPlant", "R", 1); for (int i = 0; c.plantL != null && i < c.plantL.Length; i += 2) if (c.plantL[i] > .02f) add(c.plantL[i], "OnFootPlant", "L", 0); return e.OrderBy(x => x.time).ToArray();
        }
        public static AnimationClip Clip(string n) { ClipMeta c = ClipLibrary.Get(n); if (c == null) { Debug.LogError("Tanımsız klip: " + n); return null; } AnimationClip a = AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/" + c.category + "/" + n + ".fbx").OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview")); if (!a) Debug.LogError("Klip yüklenemedi: " + n); return a; }

        // ---------------------------------------------------------------- ANIMATOR CONTROLLER
        static AnimatorController Controller(string name, bool keeper)
        {
            Dir("Assets/Controllers"); string p = "Assets/Controllers/" + name + ".controller"; AssetDatabase.DeleteAsset(p); AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(p); foreach (string f in new[] { "MoveX", "MoveY", "Fatigue", "DribbleStyle" }) ac.AddParameter(f, AnimatorControllerParameterType.Float); AnimatorControllerParameter sp = new AnimatorControllerParameter(); sp.name = "CycleSpeed"; sp.type = AnimatorControllerParameterType.Float; sp.defaultFloat = 1; ac.AddParameter(sp); AnimatorStateMachine sm = ac.layers[0].stateMachine; AnimatorState first = null;
            if (keeper) first = Loco(ac, "Locomotion_Keeper", "GKReady", "Walk", "Jog", "Run", "Sprint", "SprintMax", "GKShuffleRight", "GKShuffleLeft"); else { first = Loco(ac, "Locomotion_Normal", "Idle", "Walk", "Jog", "Run", "Sprint", "SprintMax", "StrafeRight", "StrafeLeft"); Loco(ac, "Locomotion_Heavy", "Idle", "Walk", "Jog", "Run_Heavy", "Sprint_Heavy", "SprintMax", "StrafeRight", "StrafeLeft"); Loco(ac, "Locomotion_Agile", "Idle", "Walk", "Jog", "Run_Agile", "Sprint_Agile", "SprintMax", "StrafeRight", "StrafeLeft"); DribbleTree(ac); }
            sm.defaultState = first; HashSet<string> tree = new HashSet<string> { "WalkSlow", "Walk", "Jog", "Run", "Sprint", "SprintMax", "Run_Heavy", "Sprint_Heavy", "Run_Agile", "Sprint_Agile", "Run_Tired", "WalkBack", "RunBack", "StrafeRight", "StrafeLeft", "GKShuffleRight", "GKShuffleLeft", "DribbleRight", "DribbleLeft", "DribbleInside", "DribbleOutside", "DribbleSlow", "DribbleRun", "DribbleSprint" }; int k = 0;
            foreach (ClipMeta c in ClipLibrary.All) { if (tree.Contains(c.name)) continue; AnimationClip m = Clip(c.name); if (!m) continue; AnimatorState s = sm.AddState(c.name, new Vector3(520 + k % 6 * 230, k / 6 * 55, 0)); k++; s.motion = m; s.tag = c.category; s.writeDefaultValues = true; if (!c.loop) { AnimatorStateTransition t = s.AddTransition(first); t.hasExitTime = true; t.exitTime = .985f; t.duration = .15f; t.hasFixedDuration = true; } }
            // üst gövde katmanı: koşarken işaret etme, pas isteme, seslenme
            Dir("Assets/Animations/Masks"); string mp = "Assets/Animations/Masks/UpperBody.mask"; AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(mp); if (!mask) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, mp); } for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) { AvatarMaskBodyPart b = (AvatarMaskBodyPart)i; mask.SetHumanoidBodyPartActive(b, b == AvatarMaskBodyPart.Body || b == AvatarMaskBodyPart.Head || b == AvatarMaskBodyPart.LeftArm || b == AvatarMaskBodyPart.RightArm || b == AvatarMaskBodyPart.LeftFingers || b == AvatarMaskBodyPart.RightFingers); } EditorUtility.SetDirty(mask);
            AnimatorStateMachine um = new AnimatorStateMachine(); um.name = "UstGovde"; um.hideFlags = HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(um, ac); AnimatorControllerLayer up = new AnimatorControllerLayer(); up.name = "UstGovde"; up.defaultWeight = 1; up.avatarMask = mask; up.blendingMode = AnimatorLayerBlendingMode.Override; up.stateMachine = um; ac.AddLayer(up); AnimatorState em = um.AddState("Empty"); um.defaultState = em; em.writeDefaultValues = true;
            foreach (string n in new[] { "ShiftWeight", "TrackBall", "CallForPass", "PointSpace", "Shout", "PointMark", "FixJersey", "LookRight", "LookLeft", "Breathe", "TiredKnees", "TiredBreathe" }) { AnimatorState s = um.AddState(n); s.motion = Clip(n); AnimatorStateTransition t = s.AddTransition(em); t.hasExitTime = true; t.exitTime = .9f; t.duration = .25f; t.hasFixedDuration = true; } EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets(); return ac;
        }
        static void Vel(BlendTree t, string n) { ClipMeta c = ClipLibrary.Get(n); t.AddChild(Clip(n), new Vector2(c.velX, c.velZ)); }
        static AnimatorState Loco(AnimatorController ac, string name, string idle, string walk, string jog, string run, string sprint, string max, string right, string left)
        {
            BlendTree root; AnimatorState s = ac.CreateBlendTreeInController(name, out root, 0); root.blendType = BlendTreeType.Simple1D; root.blendParameter = "Fatigue"; root.useAutomaticThresholds = false; s.speedParameterActive = true; s.speedParameter = "CycleSpeed"; s.tag = "Locomotion";
            BlendTree a = root.CreateBlendTreeChild(.55f), b = root.CreateBlendTreeChild(.95f); a.name = "Dinc"; b.name = "Yorgun"; foreach (BlendTree t in new[] { a, b }) { bool tired = t == b; t.blendType = BlendTreeType.FreeformDirectional2D; t.blendParameter = "MoveX"; t.blendParameterY = "MoveY"; t.AddChild(Clip(tired && idle == "Idle" ? "TiredBreathe" : idle), Vector2.zero); Vel(t, "WalkSlow"); Vel(t, walk); Vel(t, jog); Vel(t, tired ? "Run_Tired" : run); if (tired) Vel(t, run); Vel(t, sprint); Vel(t, max); Vel(t, "WalkBack"); Vel(t, "RunBack"); Vel(t, right); Vel(t, left); } return s;
        }
        static void DribbleTree(AnimatorController ac)
        {
            BlendTree t; AnimatorState s = ac.CreateBlendTreeInController("Locomotion_Dribble", out t, 0); s.speedParameterActive = true; s.speedParameter = "CycleSpeed"; s.tag = "Locomotion"; t.blendType = BlendTreeType.FreeformDirectional2D; t.blendParameter = "MoveX"; t.blendParameterY = "MoveY"; t.AddChild(Clip("Idle"), Vector2.zero); Vel(t, "DribbleSlow"); Vel(t, "DribbleRun"); Vel(t, "DribbleSprint"); Vel(t, "WalkBack"); Vel(t, "StrafeRight"); Vel(t, "StrafeLeft");
            BlendTree j = t.CreateBlendTreeChild(new Vector2(0, 3)); j.name = "AyakSecimi"; j.blendType = BlendTreeType.Simple1D; j.blendParameter = "DribbleStyle"; j.useAutomaticThresholds = false; string[] n = { "DribbleInside", "DribbleRight", "DribbleLeft", "DribbleOutside" }; for (int i = 0; i < 4; i++) j.AddChild(Clip(n[i]), i);
        }

        // ---------------------------------------------------------------- MALZEME + PREFAB
        static Texture2D Tex(string n) { return AssetDatabase.LoadAssetAtPath<Texture2D>(C + "Textures/" + n); }
        static Material Mat(string path, System.Action<Material> f) { Material m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); } else m.shader = lit; m.enableInstancing = true; f(m); EditorUtility.SetDirty(m); return m; }
        static void Set(Material m, Texture2D b, Color c, Texture2D n, float ns, Texture2D ms, float smooth, Texture2D ao, float tile)
        {
            string bt = urp ? "_BaseMap" : "_MainTex"; m.SetTexture(bt, b); m.SetTextureScale(bt, Vector2.one * tile); m.SetColor(urp ? "_BaseColor" : "_Color", c); if (n) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", ns); m.EnableKeyword("_NORMALMAP"); } if (ms) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP"); m.SetFloat(urp ? "_Smoothness" : "_GlossMapScale", smooth); } else m.SetFloat(urp ? "_Smoothness" : "_Glossiness", smooth); m.SetFloat("_Metallic", 0); if (ao) { m.SetTexture("_OcclusionMap", ao); m.SetFloat("_OcclusionStrength", .8f); if (urp) m.EnableKeyword("_OCCLUSIONMAP"); }
        }
        static Material Shared(string key)
        {
            Dir(C + "Materials"); string cat = key.Split('_')[0], hex = key.Split('_')[1]; Color col; ColorUtility.TryParseHtmlString("#" + hex, out col); float tile = cat == "Fabric" ? 3 : cat == "Skin" ? 8 : cat == "Hair" ? 6 : cat == "Shoe" ? 7 : 4; return Mat(C + "Materials/" + key + ".mat", delegate (Material m) { Set(m, Tex(cat + "_BaseColor_4K.jpg"), col, Tex(cat + "_Normal_4K.jpg"), cat == "Skin" ? .5f : .8f, Tex(cat + "_MetallicSmoothnessAO_2K.png"), cat == "Plain" && hex == "ffbf45" ? 1.15f : 1, Tex(cat + "_AO_2K.jpg"), tile); if (hex == "ffbf45") { m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_METALLICGLOSSMAP"); m.SetFloat("_Metallic", .85f); m.SetFloat(urp ? "_Smoothness" : "_Glossiness", .75f); } });
        }
        static void Characters(StreetKingsAssets assets, AnimatorController field, AnimatorController keeper)
        {
            Dir(C + "Prefabs"); assets.playerPrefabs.Clear(); int k = 0;
            foreach (PlayerInfo i in Roster.All)
            {
                Bar("Karakter: " + i.team + " / " + i.player, k++ / 48f); string fbx = C + "Models/" + i.teamFolder + "/" + i.id + ".fbx"; Avatar av = Humanoid(fbx); if (!av) continue; GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); g.name = i.id;
                Material pal = Mat(C + "Materials/" + i.id + "_Palette.mat", delegate (Material m) { Set(m, Tex("Palettes/" + i.id + "_Palette.png"), Color.white, null, 1, Tex("Palettes/" + i.id + "_PaletteMask.png"), 1, null, 1); });
                LOD[] l = new LOD[4]; float[] h = { .55f, .16f, .06f, .012f }; for (int q = 0; q < 4; q++) { Transform t = Find(g.transform, i.id + "_LOD" + q); SkinnedMeshRenderer r = t ? t.GetComponent<SkinnedMeshRenderer>() : null; if (!r) { Debug.LogError(i.id + ": LOD" + q + " yok"); l[q] = new LOD(h[q], new Renderer[0]); continue; } r.sharedMaterials = q == 0 ? r.sharedMaterials.Select(m => Shared(m.name.Replace(" (Instance)", ""))).ToArray() : new[] { pal }; r.quality = q == 0 ? SkinQuality.Bone4 : q == 1 ? SkinQuality.Bone2 : SkinQuality.Bone1; r.updateWhenOffscreen = false; Bounds b = r.localBounds; b.Expand(1.6f); r.localBounds = b; r.shadowCastingMode = q == 3 ? ShadowCastingMode.Off : ShadowCastingMode.On; l[q] = new LOD(h[q], new Renderer[] { r }); }
                LODGroup lg = g.GetComponent<LODGroup>(); if (!lg) lg = g.AddComponent<LODGroup>(); lg.SetLODs(l); lg.RecalculateBounds(); Animator an = g.GetComponent<Animator>(); if (!an) an = g.AddComponent<Animator>(); an.avatar = av; an.runtimeAnimatorController = i.Role == Position.Goalkeeper ? keeper : field; an.applyRootMotion = false;
                Rigidbody rb = g.AddComponent<Rigidbody>(); rb.constraints = RigidbodyConstraints.FreezeRotation; rb.mass = i.mass; CapsuleCollider cc = g.AddComponent<CapsuleCollider>(); cc.height = i.height; cc.center = new Vector3(0, i.height * .5f, 0); cc.radius = .27f * i.legHeight / ClipLibrary.ReferenceLegHeight; cc.sharedMaterial = Slip(); g.AddComponent<CharacterMotor>(); g.AddComponent<CharacterAnimationController>(); g.AddComponent<AnimationEventReceiver>(); g.AddComponent<FootballPlayer>().playerId = i.id;
                string dir = C + "Prefabs/" + i.teamFolder; Dir(dir); GameObject pf = PrefabUtility.SaveAsPrefabAsset(g, dir + "/" + i.id + ".prefab"); Object.DestroyImmediate(g); assets.playerPrefabs.Add(pf);
            }
        }
#if UNITY_6000_0_OR_NEWER
        static PhysicsMaterial Slip() { string p = C + "Materials/Kaygan.physicMaterial"; PhysicsMaterial m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(p); if (!m) { m = new PhysicsMaterial("Kaygan"); AssetDatabase.CreateAsset(m, p); } m.dynamicFriction = m.staticFriction = 0; m.bounciness = 0; m.frictionCombine = PhysicsMaterialCombine.Minimum; return m; }
        static PhysicsMaterial Bounce() { string p = C + "Materials/Top.physicMaterial"; PhysicsMaterial m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(p); if (!m) { m = new PhysicsMaterial("Top"); AssetDatabase.CreateAsset(m, p); } m.dynamicFriction = m.staticFriction = .25f; m.bounciness = .62f; m.bounceCombine = PhysicsMaterialCombine.Maximum; return m; }
#else
        static PhysicMaterial Slip() { string p = C + "Materials/Kaygan.physicMaterial"; PhysicMaterial m = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(p); if (!m) { m = new PhysicMaterial("Kaygan"); AssetDatabase.CreateAsset(m, p); } m.dynamicFriction = m.staticFriction = 0; m.bounciness = 0; m.frictionCombine = PhysicMaterialCombine.Minimum; return m; }
        static PhysicMaterial Bounce() { string p = C + "Materials/Top.physicMaterial"; PhysicMaterial m = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(p); if (!m) { m = new PhysicMaterial("Top"); AssetDatabase.CreateAsset(m, p); } m.dynamicFriction = m.staticFriction = .25f; m.bounciness = .62f; m.bounceCombine = PhysicMaterialCombine.Maximum; return m; }
#endif
        static StreetKingsAssets Assets_()
        {
            Dir(RES); Dir("Assets/VFX"); string p = RES + "StreetKingsAssets.asset"; StreetKingsAssets a = AssetDatabase.LoadAssetAtPath<StreetKingsAssets>(p); if (!a) { a = ScriptableObject.CreateInstance<StreetKingsAssets>(); AssetDatabase.CreateAsset(a, p); } Shader ps = Shader.Find(urp ? "Universal Render Pipeline/Particles/Unlit" : "Legacy Shaders/Particles/Additive"); if (!ps) ps = Shader.Find("Sprites/Default");
            Texture2D soft = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VFX/SoftParticle.png"); System.Func<string, Material> fx = delegate (string n) { string q = "Assets/VFX/" + n + ".mat"; Material m = AssetDatabase.LoadAssetAtPath<Material>(q); if (!m) { m = new Material(ps); AssetDatabase.CreateAsset(m, q); } m.shader = ps; m.SetTexture(urp ? "_BaseMap" : "_MainTex", soft); if (urp) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.One); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; } EditorUtility.SetDirty(m); return m; }; a.particleMaterial = fx("PowerParticle"); a.trailMaterial = fx("PowerTrail");
            System.Func<string, Color, float, Material> flat = delegate (string n, Color c, float s) { return Mat("Assets/VFX/" + n + ".mat", delegate (Material m) { Set(m, null, c, null, 1, null, s, null, 1); }); }; a.groundMaterial = flat("Zemin", new Color(.20f, .22f, .25f), .25f); a.wallMaterial = flat("Duvar", new Color(.34f, .20f, .17f), .1f); a.lineMaterial = flat("Cizgi", new Color(.92f, .92f, .88f), .2f); a.netMaterial = flat("Ag", new Color(.75f, .78f, .8f), .1f);
            a.kick = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Kick.wav"); a.save = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Save.wav"); a.whistle = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Whistle.wav"); a.crowd = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Crowd.wav"); return a;
        }
        static void Ball(StreetKingsAssets a)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = "Top"; g.transform.localScale = Vector3.one * SK.BallRadius * 2; Material m = Mat("Assets/VFX/Top.mat", delegate (Material x) { Set(x, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/VFX/Ball.png"), Color.white, null, 1, null, .55f, null, 1); }); g.GetComponent<Renderer>().sharedMaterial = m; g.GetComponent<SphereCollider>().sharedMaterial = Bounce(); g.AddComponent<Rigidbody>(); GameObject tr = new GameObject("Iz"); tr.transform.SetParent(g.transform, false); TrailRenderer t = tr.AddComponent<TrailRenderer>(); t.widthCurve = AnimationCurve.Linear(0, .22f, 1, 0); t.emitting = false; t.sharedMaterial = a.trailMaterial; BallController b = g.AddComponent<BallController>(); b.Trail = t; Dir("Assets/Characters/Prefabs"); a.ballPrefab = PrefabUtility.SaveAsPrefabAsset(g, "Assets/Characters/Prefabs/Top.prefab"); Object.DestroyImmediate(g);
        }

        // ---------------------------------------------------------------- SAHNE
        static Camera Light(Vector3 cam) { GameObject l = new GameObject("Gunes"); Light s = l.AddComponent<Light>(); s.type = LightType.Directional; s.intensity = 1.15f; s.color = new Color(1, .95f, .86f); s.shadows = LightShadows.Soft; l.transform.rotation = Quaternion.Euler(48, -35, 0); RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.55f, .62f, .75f); RenderSettings.ambientEquatorColor = new Color(.42f, .42f, .45f); RenderSettings.ambientGroundColor = new Color(.22f, .2f, .2f); GameObject c = new GameObject("Main Camera"); c.tag = "MainCamera"; c.transform.position = cam; c.AddComponent<AudioListener>(); return c.AddComponent<Camera>(); }
        static void Scenes()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; Dir("Assets/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Light(new Vector3(0, 1.2f, -4)); new GameObject("KarakterSecimi").AddComponent<CharacterSelect>(); EditorSceneManager.SaveScene(s, "Assets/Scenes/CharacterSelect.unity"); var m = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Camera c = Light(new Vector3(0, 7, -10)); c.gameObject.AddComponent<MatchCamera>(); Dir("Assets/Cameras"); PrefabUtility.SaveAsPrefabAsset(c.gameObject, "Assets/Cameras/MatchCamera.prefab"); GameObject g = new GameObject("Mac"); g.AddComponent<MatchManager>(); g.AddComponent<MatchProbe>(); EditorSceneManager.SaveScene(m, "Assets/Scenes/Match.unity");
            List<EditorBuildSettingsScene> l = EditorBuildSettings.scenes.ToList(); foreach (string p in new[] { "Assets/Scenes/CharacterSelect.unity", "Assets/Scenes/Match.unity" }) if (!l.Any(x => x.path == p)) l.Add(new EditorBuildSettingsScene(p, true)); EditorBuildSettings.scenes = l.ToArray();
        }
        static void Player() { PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; QualitySettings.lodBias = 1.2f; QualitySettings.shadowDistance = 45; }
        [MenuItem("Street Kings/Kendi kendine oynayan test maçı", priority = 20)]
        static void Auto() { EditorSceneManager.OpenScene("Assets/Scenes/Match.unity"); SKFind.Match().autoPlay = true; EditorApplication.isPlaying = true; }
    }

    [InitializeOnLoad] static class FirstRun
    {
        static FirstRun() { EditorApplication.delayCall += delegate { if (Application.isBatchMode || SessionState.GetBool("SK_Asked", false)) return; SessionState.SetBool("SK_Asked", true); if (Resources.Load<StreetKingsAssets>("StreetKings/StreetKingsAssets")) return; if (EditorUtility.DisplayDialog("Street Kings", "48 karakter, 181 animasyon ve sahneler kurulacak. Birkaç dakika sürebilir.", "Şimdi kur", "Sonra")) StreetKingsBuilder.BuildAll(); }; }
    }
}
