using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MathHighLow.Views;

public static class CombatAssetSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [InitializeOnLoadMethod]
    private static void SetupWhenImported()
    {
        const string setupKey = "MathHighLow.CombatAssetSetup.v4";
        if (SessionState.GetBool(setupKey, false))
            return;

        void TrySetup()
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Setup();
            SessionState.SetBool(setupKey, true);
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += TrySetup;
        }

        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.delayCall += TrySetup;
    }

    private struct CharacterAssets
    {
        public string HurtTexture;
        public string Controller;
        public string Clip;

        public CharacterAssets(string hurtTexture, string controller, string clip)
        {
            HurtTexture = hurtTexture;
            Controller = controller;
            Clip = clip;
        }
    }

    [MenuItem("Tools/Math High Low/Setup Combat Assets")]
    public static void Setup()
    {
        var characters = new[]
        {
            new CharacterAssets("Assets/Sprites/Biker_hurt.png", "Assets/Sprites/Biker.controller", "Assets/Animations/BikerHurt.anim"),
            new CharacterAssets("Assets/Sprites/FirstMobHurt.png", "Assets/Animations/Bosses/Boss1.controller", "Assets/Animations/FirstMobHurt.anim"),
            new CharacterAssets("Assets/Sprites/SecondMobHurt.png", "Assets/Animations/Bosses/Boss2.controller", "Assets/Animations/Bosses/Boss2Hurt.anim"),
            new CharacterAssets("Assets/Sprites/ThirdMobHurt.png", "Assets/Animations/Bosses/Boss3.controller", "Assets/Animations/Bosses/Boss3Hurt.anim")
        };

        foreach (CharacterAssets character in characters)
        {
            AnimationClip clip = CreateHurtClip(character.HurtTexture, character.Clip);
            AddHurtState(character.Controller, clip);
        }

        WireSceneAudio();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CombatAssetSetup] Hurt animations and attack SFX setup complete.");
    }

    private static AnimationClip CreateHurtClip(string texturePath, string clipPath)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.name)
            .ToArray();
        if (sprites.Length < 2)
            throw new InvalidOperationException(texturePath + " must contain at least two sliced sprites.");

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(clipPath) };
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.frameRate = 8f;
        var binding = new EditorCurveBinding
        {
            path = string.Empty,
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };
        // normal -> red를 세 번 반복하고 normal로 끝내 원래 색으로 자연스럽게 복귀한다.
        var frames = new ObjectReferenceKeyframe[7];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = new ObjectReferenceKeyframe
            {
                time = i / clip.frameRate,
                value = sprites[i % 2]
            };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        settings.startTime = 0f;
        settings.stopTime = frames.Length / clip.frameRate;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void AddHurtState(string controllerPath, AnimationClip clip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            throw new InvalidOperationException("Animator controller not found: " + controllerPath);

        if (!controller.parameters.Any(parameter => parameter.name == "hurt"))
            controller.AddParameter("hurt", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState state = stateMachine.states.Select(child => child.state)
            .FirstOrDefault(item => item.name == "Hurt");
        if (state == null)
            state = stateMachine.AddState("Hurt");
        state.motion = clip;

        bool transitionExists = stateMachine.anyStateTransitions.Any(transition =>
            transition.destinationState == state && transition.conditions.Any(condition => condition.parameter == "hurt"));
        if (!transitionExists)
        {
            AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(state);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(AnimatorConditionMode.If, 0f, "hurt");
        }

        AnimatorState idleState = stateMachine.defaultState;
        bool returnTransitionExists = state.transitions.Any(transition => transition.destinationState == idleState);
        if (!returnTransitionExists && idleState != null && idleState != state)
        {
            AnimatorStateTransition returnTransition = state.AddTransition(idleState);
            returnTransition.hasExitTime = true;
            returnTransition.exitTime = 1f;
            returnTransition.duration = 0f;
        }
        EditorUtility.SetDirty(controller);
    }

    private static void WireSceneAudio()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameView view = UnityEngine.Object.FindFirstObjectByType<GameView>();
        if (view == null)
            throw new InvalidOperationException("GameView not found in " + ScenePath);

        AudioSource source = view.GetComponent<AudioSource>();
        if (source == null)
            source = view.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;

        SerializedObject serializedView = new SerializedObject(view);
        serializedView.FindProperty("attackAudioSource").objectReferenceValue = source;
        serializedView.FindProperty("playerAttackSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BikerAttack.mp3");

        string[] bossPaths = { "Assets/FirstMobAttack.mp3", "Assets/SecondMobAttack.mp3", "Assets/ThirdMobAttack.mp3" };
        SerializedProperty bossClips = serializedView.FindProperty("bossAttackSfx");
        bossClips.arraySize = bossPaths.Length;
        for (int i = 0; i < bossPaths.Length; i++)
            bossClips.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(bossPaths[i]);
        serializedView.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
