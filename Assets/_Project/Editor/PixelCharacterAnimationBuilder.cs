#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace PixelAdventure2D.Editor
{
    /// <summary>
    /// Cắt Sprite Sheet của 4 nhân vật thành các khung hình chuẩn (Multiple) và tự động tạo
    /// đầy đủ 40 file AnimationClip (.anim) (7 động tác cơ bản + Appearing/Desappearing + 1 Kỹ năng riêng mỗi nhân vật)
    /// cùng 4 AnimatorController (.controller) trong Assets/_Project/Animations/.
    /// </summary>
    [InitializeOnLoad]
    public static class PixelCharacterAnimationBuilder
    {
        private const string AnimationsRoot = "Assets/_Project/Animations";

        private struct CharacterAnimConfig
        {
            public string FolderName;
            public string SkillStateName;
            public Color SkillTint;
        }

        private static readonly CharacterAnimConfig[] Characters =
        {
            new CharacterAnimConfig { FolderName = "Ninja Frog",  SkillStateName = "Skill_NinjaDoubleJump", SkillTint = new Color(0.42f, 1f, 0.55f, 1f) },
            new CharacterAnimConfig { FolderName = "Mask Dude",   SkillStateName = "Skill_ShieldBlock",     SkillTint = new Color(0.55f, 0.95f, 1f, 1f) },
            new CharacterAnimConfig { FolderName = "Virtual Guy", SkillStateName = "Skill_AirDash",         SkillTint = new Color(0.30f, 0.90f, 1f, 1f) },
            new CharacterAnimConfig { FolderName = "Pink Man",    SkillStateName = "Skill_MagnetBounce",    SkillTint = new Color(1f, 0.52f, 0.84f, 1f) }
        };

        private struct AnimSpec
        {
            public string StateName;
            public string FilePrefix;
            public float Fps;
            public bool Loop;
            public Vector3 GraphPos;
        }

        private static readonly AnimSpec[] CoreAnimSpecs =
        {
            new AnimSpec { StateName = "Idle",       FilePrefix = "Idle (32x32)",        Fps = 18f, Loop = true,  GraphPos = new Vector3(260f, 120f, 0f) },
            new AnimSpec { StateName = "Run",        FilePrefix = "Run (32x32)",         Fps = 20f, Loop = true,  GraphPos = new Vector3(540f, 120f, 0f) },
            new AnimSpec { StateName = "Jump",       FilePrefix = "Jump (32x32)",        Fps = 16f, Loop = true,  GraphPos = new Vector3(260f, 20f,  0f) },
            new AnimSpec { StateName = "DoubleJump", FilePrefix = "Double Jump (32x32)", Fps = 22f, Loop = false, GraphPos = new Vector3(540f, 20f,  0f) },
            new AnimSpec { StateName = "Fall",       FilePrefix = "Fall (32x32)",        Fps = 16f, Loop = true,  GraphPos = new Vector3(260f, 220f, 0f) },
            new AnimSpec { StateName = "WallJump",   FilePrefix = "Wall Jump (32x32)",   Fps = 16f, Loop = true,  GraphPos = new Vector3(540f, 220f, 0f) },
            new AnimSpec { StateName = "Hit",        FilePrefix = "Hit (32x32)",         Fps = 18f, Loop = false, GraphPos = new Vector3(260f, -80f, 0f) }
        };

        static PixelCharacterAnimationBuilder()
        {
            EditorApplication.delayCall += EnsureAnimationsExist;
        }

        private static void EnsureAnimationsExist()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            bool hasControllers = Directory.Exists(AnimationsRoot)
                && Directory.GetFiles(AnimationsRoot, "*.controller", SearchOption.AllDirectories).Length >= Characters.Length;
            bool hasSkillsAndLifecycle = File.Exists(AnimationsRoot + "/NinjaFrog/Appearing.anim")
                && File.Exists(AnimationsRoot + "/NinjaFrog/Skill_NinjaDoubleJump.anim")
                && File.Exists(AnimationsRoot + "/VirtualGuy/Skill_AirDash.anim");

            if (hasControllers && hasSkillsAndLifecycle)
                return;

            BuildAllCharacterAnimations(pingInProject: false);
        }

        [MenuItem("Pixel Adventure 2D/🎞️ 6. TẠO BỘ ANIMATION (.ANIM & CONTROLLER) CHO 4 NHÂN VẬT", false, 6)]
        public static void BuildAllCharacterAnimationsFromMenu()
        {
            BuildAllCharacterAnimations(pingInProject: true);
        }

        public static void BuildAllCharacterAnimations(bool pingInProject)
        {
            EnsureFolder(AnimationsRoot);

            Sprite[] appearingFrames = EnsureSlicedAndLoadSprites("Assets/Resources/PixelAdventure/Main Characters/Appearing (96x96).png", 96, 96);
            Sprite[] desappearingFrames = EnsureSlicedAndLoadSprites("Assets/Resources/PixelAdventure/Main Characters/Desappearing (96x96).png", 96, 96);

            int totalClips = 0;
            int totalControllers = 0;

            foreach (CharacterAnimConfig cfg in Characters)
            {
                string cleanName = cfg.FolderName.Replace(" ", "");
                string charAnimDir = $"{AnimationsRoot}/{cleanName}";
                EnsureFolder(charAnimDir);

                var createdClips = new Dictionary<string, AnimationClip>();
                var loadedFrameSets = new Dictionary<string, Sprite[]>();

                // 1. 7 động tác cơ bản
                foreach (AnimSpec spec in CoreAnimSpecs)
                {
                    string texAssetPath = $"Assets/Resources/PixelAdventure/Main Characters/{cfg.FolderName}/{spec.FilePrefix}.png";
                    Sprite[] frames = EnsureSlicedAndLoadSprites(texAssetPath, 32, 32);
                    if (frames == null || frames.Length == 0)
                        continue;

                    loadedFrameSets[spec.StateName] = frames;
                    string clipPath = $"{charAnimDir}/{spec.StateName}.anim";
                    AnimationClip clip = CreateOrUpdateSpriteClip(clipPath, frames, spec.Fps, spec.Loop);
                    ApplyCoreMotionCurves(clip, spec.StateName);
                    EditorUtility.SetDirty(clip);
                    createdClips[spec.StateName] = clip;
                    totalClips++;
                }

                // 2. Appearing & Desappearing (96x96)
                if (appearingFrames != null && appearingFrames.Length > 0)
                {
                    var appClip = CreateOrUpdateSpriteClip($"{charAnimDir}/Appearing.anim", appearingFrames, 22f, false);
                    EditorUtility.SetDirty(appClip);
                    createdClips["Appearing"] = appClip;
                    totalClips++;
                }

                if (desappearingFrames != null && desappearingFrames.Length > 0)
                {
                    var desClip = CreateOrUpdateSpriteClip($"{charAnimDir}/Desappearing.anim", desappearingFrames, 22f, false);
                    EditorUtility.SetDirty(desClip);
                    createdClips["Desappearing"] = desClip;
                    totalClips++;
                }

                // 3. Kỹ năng đặc trưng riêng của từng nhân vật
                AnimationClip skillClip = BuildCharacterSkillClip(charAnimDir, cfg, loadedFrameSets);
                if (skillClip != null)
                {
                    createdClips[cfg.SkillStateName] = skillClip;
                    totalClips++;
                }

                string controllerPath = $"{charAnimDir}/{cleanName}_Animator.controller";
                BuildAnimatorController(controllerPath, cfg.SkillStateName, createdClips);
                totalControllers++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (pingInProject)
            {
                UnityEngine.Object folderObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(AnimationsRoot);
                if (folderObj != null)
                {
                    EditorGUIUtility.PingObject(folderObj);
                    Selection.activeObject = folderObj;
                }
            }

            Debug.Log($"[PixelCharacterAnimationBuilder] Đã tạo {totalClips} AnimationClip (.anim) và {totalControllers} AnimatorController trong {AnimationsRoot}!");
        }

        private static AnimationClip BuildCharacterSkillClip(string charAnimDir, CharacterAnimConfig cfg, Dictionary<string, Sprite[]> frameSets)
        {
            string clipPath = $"{charAnimDir}/{cfg.SkillStateName}.anim";
            frameSets.TryGetValue("DoubleJump", out Sprite[] djFrames);
            frameSets.TryGetValue("Jump", out Sprite[] jumpFrames);
            frameSets.TryGetValue("Run", out Sprite[] runFrames);
            frameSets.TryGetValue("Idle", out Sprite[] idleFrames);
            frameSets.TryGetValue("Hit", out Sprite[] hitFrames);

            AnimationClip clip;
            switch (cfg.SkillStateName)
            {
                case "Skill_NinjaDoubleJump":
                {
                    Sprite[] frames = (djFrames != null && djFrames.Length > 0) ? djFrames : jumpFrames;
                    if (frames == null || frames.Length == 0) return null;
                    clip = CreateOrUpdateSpriteClip(clipPath, frames, 20f, true);
                    SetBounceCurves(clip, 0.55f, 2.0f, 1.15f);
                    SetColorPulseCurves(clip, 0.55f, cfg.SkillTint);
                    break;
                }
                case "Skill_ShieldBlock":
                {
                    Sprite[] seq = CombineFrames(idleFrames, hitFrames, 4, 4);
                    if (seq == null || seq.Length == 0) seq = idleFrames;
                    if (seq == null || seq.Length == 0) return null;
                    clip = CreateOrUpdateSpriteClip(clipPath, seq, 16f, true);
                    SetScalePulseCurves(clip, 0.5f, 1.16f);
                    SetColorPulseCurves(clip, 0.5f, cfg.SkillTint);
                    break;
                }
                case "Skill_AirDash":
                {
                    Sprite[] seq = CombineFrames(jumpFrames, runFrames, 2, 6);
                    if (seq == null || seq.Length == 0) seq = runFrames;
                    if (seq == null || seq.Length == 0) return null;
                    clip = CreateOrUpdateSpriteClip(clipPath, seq, 22f, true);
                    SetDashCurves(clip, 0.45f, 2.2f);
                    SetColorPulseCurves(clip, 0.45f, cfg.SkillTint);
                    break;
                }
                default: // Skill_MagnetBounce (Pink Man)
                {
                    Sprite[] seq = CombineFrames(jumpFrames, djFrames, 2, 6);
                    if (seq == null || seq.Length == 0) seq = djFrames;
                    if (seq == null || seq.Length == 0) return null;
                    clip = CreateOrUpdateSpriteClip(clipPath, seq, 20f, true);
                    SetBounceCurves(clip, 0.6f, 2.15f, 1.18f);
                    SetColorPulseCurves(clip, 0.6f, cfg.SkillTint);
                    break;
                }
            }

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static Sprite[] CombineFrames(Sprite[] a, Sprite[] b, int takeA, int takeB)
        {
            var list = new List<Sprite>();
            if (a != null && a.Length > 0)
            {
                for (int i = 0; i < Mathf.Min(takeA, a.Length); i++) list.Add(a[i]);
            }
            if (b != null && b.Length > 0)
            {
                for (int i = 0; i < Mathf.Min(takeB, b.Length); i++) list.Add(b[i]);
            }
            return list.ToArray();
        }

        private static void ApplyCoreMotionCurves(AnimationClip clip, string stateName)
        {
            switch (stateName)
            {
                case "Jump":
                    SetBounceCurves(clip, 0.55f, 1.25f, 1.12f);
                    break;
                case "DoubleJump":
                    SetBounceCurves(clip, 0.42f, 0.95f, 1.1f);
                    break;
                case "Fall":
                    SetFallCurves(clip, 0.5f, 1.0f);
                    break;
                case "Hit":
                    SetHitRecoilCurves(clip, 0.35f);
                    break;
            }
        }

        private static void SetBounceCurves(AnimationClip clip, float duration, float peakY, float stretchY)
        {
            AnimationCurve posY = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(duration * 0.5f, peakY),
                new Keyframe(duration, 0f)
            );
            AnimationCurve scaleX = new AnimationCurve(
                new Keyframe(0f, 1.12f),
                new Keyframe(duration * 0.25f, 1f / Mathf.Sqrt(stretchY)),
                new Keyframe(duration * 0.5f, 1f),
                new Keyframe(duration, 1f)
            );
            AnimationCurve scaleY = new AnimationCurve(
                new Keyframe(0f, 0.88f),
                new Keyframe(duration * 0.25f, stretchY),
                new Keyframe(duration * 0.5f, 1f),
                new Keyframe(duration, 1f)
            );

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalPosition.y"), posY);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.x"), scaleX);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.y"), scaleY);
        }

        private static void SetFallCurves(AnimationClip clip, float duration, float startY)
        {
            AnimationCurve posY = new AnimationCurve(
                new Keyframe(0f, startY),
                new Keyframe(duration, 0f)
            );
            AnimationCurve scaleX = new AnimationCurve(
                new Keyframe(0f, 0.92f),
                new Keyframe(duration * 0.85f, 0.94f),
                new Keyframe(duration, 1.1f)
            );
            AnimationCurve scaleY = new AnimationCurve(
                new Keyframe(0f, 1.08f),
                new Keyframe(duration * 0.85f, 1.06f),
                new Keyframe(duration, 0.9f)
            );

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalPosition.y"), posY);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.x"), scaleX);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.y"), scaleY);
        }

        private static void SetDashCurves(AnimationClip clip, float duration, float dashDistance)
        {
            AnimationCurve posX = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(duration * 0.55f, dashDistance),
                new Keyframe(duration, 0f)
            );
            AnimationCurve scaleX = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(duration * 0.3f, 1.26f),
                new Keyframe(duration, 1f)
            );
            AnimationCurve scaleY = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(duration * 0.3f, 0.82f),
                new Keyframe(duration, 1f)
            );

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalPosition.x"), posX);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.x"), scaleX);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.y"), scaleY);
        }

        private static void SetScalePulseCurves(AnimationClip clip, float duration, float pulseScale)
        {
            AnimationCurve scale = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(duration * 0.5f, pulseScale),
                new Keyframe(duration, 1f)
            );
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.x"), scale);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalScale.y"), scale);
        }

        private static void SetHitRecoilCurves(AnimationClip clip, float duration)
        {
            AnimationCurve posX = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(duration * 0.35f, -0.35f),
                new Keyframe(duration, 0f)
            );
            AnimationCurve posY = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(duration * 0.35f, 0.3f),
                new Keyframe(duration, 0f)
            );
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalPosition.x"), posX);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), "m_LocalPosition.y"), posY);
            SetColorPulseCurves(clip, duration, new Color(1f, 0.4f, 0.4f, 0.7f));
        }

        private static void SetColorPulseCurves(AnimationClip clip, float duration, Color tint)
        {
            AnimationCurve r = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(duration * 0.45f, tint.r), new Keyframe(duration, 1f));
            AnimationCurve g = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(duration * 0.45f, tint.g), new Keyframe(duration, 1f));
            AnimationCurve b = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(duration * 0.45f, tint.b), new Keyframe(duration, 1f));
            AnimationCurve a = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(duration * 0.45f, tint.a), new Keyframe(duration, 1f));

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Color.r"), r);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Color.g"), g);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Color.b"), b);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(SpriteRenderer), "m_Color.a"), a);
        }

        private static Sprite[] EnsureSlicedAndLoadSprites(string assetPath, int frameW, int frameH)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return Array.Empty<Sprite>();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
                return Array.Empty<Sprite>();

            dataProvider.InitSpriteEditorDataProvider();

            var texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            if (texProvider == null)
                return Array.Empty<Sprite>();

            texProvider.GetTextureActualWidthAndHeight(out int actualW, out int actualH);
            int cols = Mathf.Max(1, actualW / frameW);
            int rows = Mathf.Max(1, actualH / frameH);

            if (cols * rows <= 1)
            {
                Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                return single != null ? new[] { single } : Array.Empty<Sprite>();
            }

            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 32f;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();

                dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
                dataProvider.InitSpriteEditorDataProvider();
            }

            var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
            if (editCapability == null || !editCapability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite))
            {
                Debug.LogWarning($"[PixelCharacterAnimationBuilder] Importer không hỗ trợ CreateAndDeleteSprite tại: {assetPath}");
                return AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
            }

            SpriteRect[] existing = dataProvider.GetSpriteRects();
            if (existing == null || existing.Length != cols * rows)
            {
                string baseName = Path.GetFileNameWithoutExtension(assetPath);
                var rects = new List<SpriteRect>(cols * rows);
                var nameIdPairs = new List<SpriteNameFileIdPair>(cols * rows);

                for (int r = rows - 1; r >= 0; r--)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        string spName = $"{baseName}_{rects.Count}";
                        GUID guid = GUID.Generate();
                        rects.Add(new SpriteRect
                        {
                            name = spName,
                            spriteID = guid,
                            rect = new Rect(c * frameW, r * frameH, frameW, frameH),
                            alignment = SpriteAlignment.Center,
                            pivot = new Vector2(0.5f, 0.5f)
                        });
                        nameIdPairs.Add(new SpriteNameFileIdPair(spName, guid));
                    }
                }

                dataProvider.SetSpriteRects(rects.ToArray());
                var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                nameFileIdProvider?.SetNameFileIdPairs(nameIdPairs);

                dataProvider.Apply();
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderByDescending(s => s.rect.y)
                .ThenBy(s => s.rect.x)
                .ToArray();
        }

        private static AnimationClip CreateOrUpdateSpriteClip(string clipPath, Sprite[] frames, float fps, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                clip.ClearCurves();
            }

            clip.frameRate = fps;

            int keyCount = frames.Length > 1 ? frames.Length + 1 : 1;
            var keyframes = new ObjectReferenceKeyframe[keyCount];
            for (int i = 0; i < frames.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = frames[i]
                };
            }

            if (frames.Length > 1)
            {
                keyframes[frames.Length] = new ObjectReferenceKeyframe
                {
                    time = frames.Length / fps,
                    value = loop ? frames[0] : frames[frames.Length - 1]
                };
            }

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            return clip;
        }

        private static void BuildAnimatorController(string controllerPath, string skillStateName, Dictionary<string, AnimationClip> clips)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            }
            else
            {
                AnimatorStateMachine oldSm = controller.layers[0].stateMachine;
                foreach (var t in oldSm.anyStateTransitions)
                    oldSm.RemoveAnyStateTransition(t);
                foreach (var st in oldSm.states)
                    oldSm.RemoveState(st.state);
                while (controller.parameters.Length > 0)
                    controller.RemoveParameter(0);
            }
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsWallSliding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("DoubleJump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("UseSkill", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Respawn", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("GameOver", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();

            foreach (AnimSpec spec in CoreAnimSpecs)
            {
                if (!clips.TryGetValue(spec.StateName, out AnimationClip clip) || clip == null)
                    continue;

                AnimatorState st = sm.AddState(spec.StateName, spec.GraphPos);
                st.motion = clip;
                states[spec.StateName] = st;
            }

            if (clips.TryGetValue("Appearing", out AnimationClip appClip) && appClip != null)
            {
                AnimatorState st = sm.AddState("Appearing", new Vector3(540f, -80f, 0f));
                st.motion = appClip;
                states["Appearing"] = st;
            }

            if (clips.TryGetValue("Desappearing", out AnimationClip desClip) && desClip != null)
            {
                AnimatorState st = sm.AddState("Desappearing", new Vector3(540f, -160f, 0f));
                st.motion = desClip;
                states["Desappearing"] = st;
            }

            if (clips.TryGetValue(skillStateName, out AnimationClip skillClip) && skillClip != null)
            {
                AnimatorState st = sm.AddState(skillStateName, new Vector3(260f, -160f, 0f));
                st.motion = skillClip;
                states[skillStateName] = st;
            }

            if (states.TryGetValue("Idle", out AnimatorState idle))
            {
                sm.defaultState = idle;

                if (states.TryGetValue("Run", out AnimatorState run))
                {
                    var toRun = idle.AddTransition(run);
                    toRun.hasExitTime = false;
                    toRun.duration = 0f;
                    toRun.AddCondition(AnimatorConditionMode.Greater, 0.08f, "Speed");

                    var toIdle = run.AddTransition(idle);
                    toIdle.hasExitTime = false;
                    toIdle.duration = 0f;
                    toIdle.AddCondition(AnimatorConditionMode.Less, 0.08f, "Speed");
                }

                if (states.TryGetValue("Jump", out AnimatorState jump))
                {
                    var anyToJump = sm.AddAnyStateTransition(jump);
                    anyToJump.hasExitTime = false;
                    anyToJump.duration = 0f;
                    anyToJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
                    anyToJump.AddCondition(AnimatorConditionMode.Greater, 0.15f, "VelocityY");

                    var jumpToIdle = jump.AddTransition(idle);
                    jumpToIdle.hasExitTime = false;
                    jumpToIdle.duration = 0f;
                    jumpToIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
                }

                if (states.TryGetValue("Fall", out AnimatorState fall))
                {
                    var anyToFall = sm.AddAnyStateTransition(fall);
                    anyToFall.hasExitTime = false;
                    anyToFall.duration = 0f;
                    anyToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
                    anyToFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

                    var fallToIdle = fall.AddTransition(idle);
                    fallToIdle.hasExitTime = false;
                    fallToIdle.duration = 0f;
                    fallToIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
                }

                if (states.TryGetValue("DoubleJump", out AnimatorState doubleJump))
                {
                    var toDj = sm.AddAnyStateTransition(doubleJump);
                    toDj.hasExitTime = false;
                    toDj.duration = 0f;
                    toDj.AddCondition(AnimatorConditionMode.If, 0f, "DoubleJump");

                    var djToIdle = doubleJump.AddTransition(idle);
                    djToIdle.hasExitTime = true;
                    djToIdle.exitTime = 1f;
                    djToIdle.duration = 0f;
                }

                if (states.TryGetValue("WallJump", out AnimatorState wallJump))
                {
                    var toWj = sm.AddAnyStateTransition(wallJump);
                    toWj.hasExitTime = false;
                    toWj.duration = 0f;
                    toWj.AddCondition(AnimatorConditionMode.If, 0f, "IsWallSliding");

                    var wjToIdle = wallJump.AddTransition(idle);
                    wjToIdle.hasExitTime = false;
                    wjToIdle.duration = 0f;
                    wjToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWallSliding");
                }

                if (states.TryGetValue("Hit", out AnimatorState hit))
                {
                    var toHit = sm.AddAnyStateTransition(hit);
                    toHit.hasExitTime = false;
                    toHit.duration = 0f;
                    toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");

                    var hitToIdle = hit.AddTransition(idle);
                    hitToIdle.hasExitTime = true;
                    hitToIdle.exitTime = 1f;
                    hitToIdle.duration = 0f;
                }

                if (states.TryGetValue(skillStateName, out AnimatorState skillSt))
                {
                    var toSkill = sm.AddAnyStateTransition(skillSt);
                    toSkill.hasExitTime = false;
                    toSkill.duration = 0f;
                    toSkill.AddCondition(AnimatorConditionMode.If, 0f, "UseSkill");

                    var skillToIdle = skillSt.AddTransition(idle);
                    skillToIdle.hasExitTime = true;
                    skillToIdle.exitTime = 1f;
                    skillToIdle.duration = 0f;
                }

                if (states.TryGetValue("Appearing", out AnimatorState appSt))
                {
                    var toApp = sm.AddAnyStateTransition(appSt);
                    toApp.hasExitTime = false;
                    toApp.duration = 0f;
                    toApp.AddCondition(AnimatorConditionMode.If, 0f, "Respawn");

                    var appToIdle = appSt.AddTransition(idle);
                    appToIdle.hasExitTime = true;
                    appToIdle.exitTime = 1f;
                    appToIdle.duration = 0f;
                }

                if (states.TryGetValue("Desappearing", out AnimatorState desSt))
                {
                    var toDes = sm.AddAnyStateTransition(desSt);
                    toDes.hasExitTime = false;
                    toDes.duration = 0f;
                    toDes.AddCondition(AnimatorConditionMode.If, 0f, "GameOver");
                }
            }

            EditorUtility.SetDirty(controller);
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
                return;

            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
