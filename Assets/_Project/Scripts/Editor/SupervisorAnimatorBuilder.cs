#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SchoolEscape.EditorTools
{
    /// <summary>
    /// Builds the supervisor's Animator Controller from your Mixamo clips in one click.
    /// Menu: School Escape > Setup > Supervisor Animator Builder.
    /// Idle, Walk and Run are required; every other clip is optional (leave the slot empty to skip it).
    /// </summary>
    public sealed class SupervisorAnimatorBuilder : EditorWindow
    {
        private Object _idle, _walk, _run, _lookAround, _notice, _spotted, _gaveUp, _scold;
        private float _walkSpeed = 1.5f;
        private float _runSpeed = 4.2f;
        private string _folder = "Assets/_Project/Animation";
        private string _name = "SupervisorAnimator";

        [MenuItem("School Escape/Setup/Supervisor Animator Builder")]
        public static void Open() => GetWindow<SupervisorAnimatorBuilder>("Supervisor Animator");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Drag your Mixamo clips into the slots. You can drag the FBX file itself or the clip inside it.\n" +
                "Idle, Walk and Run are required. The other slots are optional.", MessageType.Info);

            EditorGUILayout.LabelField("Required", EditorStyles.boldLabel);
            _idle = Field("Idle (loop)", _idle);
            _walk = Field("Walk (loop, in place)", _walk);
            _run = Field("Run (loop, in place)", _run);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Optional", EditorStyles.boldLabel);
            _lookAround = Field("Look around (loop) - pauses", _lookAround);
            _notice = Field("Notice 'huh?' (one-shot)", _notice);
            _spotted = Field("Spotted: point/shout (one-shot)", _spotted);
            _gaveUp = Field("Gave up: shrug (one-shot)", _gaveUp);
            _scold = Field("Caught: scold/talk (loop)", _scold);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Blend tree speeds (metres per second)", EditorStyles.boldLabel);
            _walkSpeed = EditorGUILayout.FloatField("Walk clip speed", _walkSpeed);
            _runSpeed = EditorGUILayout.FloatField("Run clip speed", _runSpeed);

            EditorGUILayout.Space();
            _folder = EditorGUILayout.TextField("Save in folder", _folder);
            _name = EditorGUILayout.TextField("Controller name", _name);

            EditorGUILayout.Space();
            if (GUILayout.Button("Create Animator Controller", GUILayout.Height(34))) Build();
        }

        private static Object Field(string label, Object value)
            => EditorGUILayout.ObjectField(label, value, typeof(Object), false);

        private static AnimationClip Resolve(Object o)
        {
            if (o == null) return null;
            if (o is AnimationClip clip) return clip;
            string path = AssetDatabase.GetAssetPath(o);
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
            return null;
        }

        private void Build()
        {
            AnimationClip idle = Resolve(_idle), walk = Resolve(_walk), run = Resolve(_run);
            if (idle == null || walk == null || run == null)
            {
                EditorUtility.DisplayDialog("Missing clips", "Idle, Walk and Run are required.", "OK");
                return;
            }

            EnsureFolder(_folder);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{_folder}/{_name}.controller");
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Turn", AnimatorControllerParameterType.Float);
            controller.AddParameter("LookingAround", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Chasing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Caught", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Notice", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Spotted", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("GaveUp", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Idle / Walk / Run blended by the real movement speed. At Speed 0 the idle clip plays (the default pose).
            var tree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, _walkSpeed);
            tree.AddChild(run, _runSpeed);

            AnimatorState locomotion = sm.AddState("Locomotion", new Vector3(300f, 0f, 0f));
            locomotion.motion = tree;
            sm.defaultState = locomotion;

            // Look around: while standing still and the script says LookingAround
            AnimationClip look = Resolve(_lookAround);
            if (look != null)
            {
                AnimatorState state = sm.AddState("LookAround", new Vector3(600f, -80f, 0f));
                state.motion = look;

                AnimatorStateTransition into = locomotion.AddTransition(state);
                into.hasExitTime = false;
                into.duration = 0.25f;
                into.AddCondition(AnimatorConditionMode.If, 0f, "LookingAround");
                into.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

                AnimatorStateTransition done = state.AddTransition(locomotion);
                done.hasExitTime = false;
                done.duration = 0.25f;
                done.AddCondition(AnimatorConditionMode.IfNot, 0f, "LookingAround");

                AnimatorStateTransition moving = state.AddTransition(locomotion);
                moving.hasExitTime = false;
                moving.duration = 0.2f;
                moving.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            }

            AddOneShot(sm, locomotion, "Notice", Resolve(_notice), "Notice", new Vector3(600f, 60f, 0f));
            AddOneShot(sm, locomotion, "Spotted", Resolve(_spotted), "Spotted", new Vector3(600f, 140f, 0f));
            AddOneShot(sm, locomotion, "GaveUp", Resolve(_gaveUp), "GaveUp", new Vector3(600f, 220f, 0f));

            // Caught: loops while Caught is true
            AnimationClip scold = Resolve(_scold);
            if (scold != null)
            {
                AnimatorState state = sm.AddState("Caught", new Vector3(600f, 300f, 0f));
                state.motion = scold;

                AnimatorStateTransition into = sm.AddAnyStateTransition(state);
                into.hasExitTime = false;
                into.duration = 0.2f;
                into.canTransitionToSelf = false;
                into.AddCondition(AnimatorConditionMode.If, 0f, "Caught");

                AnimatorStateTransition back = state.AddTransition(locomotion);
                back.hasExitTime = false;
                back.duration = 0.3f;
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Caught");
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Selection.activeObject = controller;
            EditorGUIUtility.PingObject(controller);
            Debug.Log($"Supervisor Animator Controller created: {path}. Assign it to the Animator on your supervisor model.");
        }

        private static void AddOneShot(AnimatorStateMachine sm, AnimatorState back, string stateName, AnimationClip clip, string trigger, Vector3 position)
        {
            if (clip == null) return;
            AnimatorState state = sm.AddState(stateName, position);
            state.motion = clip;

            AnimatorStateTransition into = sm.AddAnyStateTransition(state);
            into.hasExitTime = false;
            into.duration = 0.12f;
            into.canTransitionToSelf = false;
            into.AddCondition(AnimatorConditionMode.If, 0f, trigger);

            AnimatorStateTransition exit = state.AddTransition(back);
            exit.hasExitTime = true;
            exit.exitTime = 0.92f;
            exit.duration = 0.2f;
        }

        private static void EnsureFolder(string folder)
        {
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
