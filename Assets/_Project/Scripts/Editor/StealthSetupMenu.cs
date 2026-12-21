#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using SchoolEscape.NPC;
using SchoolEscape.Player;
using SchoolEscape.Stealth;
using SchoolEscape.UI;

namespace SchoolEscape.EditorTools {
    /// <summary>Menus for stealth, supervisor, flashlight and zones.</summary>
    public static class StealthSetupMenu {
        private const string Folder = "Assets/_Project/ScriptableObjects/Stealth";

        // ------------------------------------------------------------------ Scene setup

        [MenuItem("School Escape/Setup/Add Stealth Systems To Scene")]
        public static void AddStealthSystems() {
            PlayerMotor motor = Object.FindFirstObjectByType<PlayerMotor>();
            if (motor == null) {
                EditorUtility.DisplayDialog("School Escape", "No Player (PlayerMotor) found in the scene.", "OK");
                return;
            }
            GameObject player = motor.gameObject;
            var controlLock = player.GetComponent<PlayerControlLock>();
            var look = player.GetComponent<PlayerLook>();

            var target = GetOrAdd<PlayerStealthTarget>(player);
            SetRef(target, "motor", motor);
            Transform pivot = player.transform.Find("CameraPivot");
            if (pivot != null) SetRef(target, "detectionPoint", pivot);

            SuspicionSettings settings = LoadOrCreate<SuspicionSettings>("SuspicionSettings");

            GameObject systems = GameObject.Find("StealthSystems");
            if (systems == null) {
                systems = new GameObject("StealthSystems");
                Undo.RegisterCreatedObjectUndo(systems, "Create StealthSystems");
            }
            var zones = GetOrAdd<ZoneManager>(systems);
            var suspicion = GetOrAdd<SuspicionManager>(systems);
            var meter = GetOrAdd<SuspicionMeterUI>(systems);
            var warning = GetOrAdd<SupervisorWarningUI>(systems);
            var screen = GetOrAdd<CaughtScreenUI>(systems);
            var caught = GetOrAdd<CaughtPlayerHandler>(systems);

            SetRef(suspicion, "settings", settings);
            SetRef(suspicion, "zoneManager", zones);
            SetRef(suspicion, "player", target);
            SetRef(meter, "manager", suspicion);
            SetRef(warning, "zoneManager", zones);
            SetRef(caught, "suspicion", suspicion);
            SetRef(caught, "controlLock", controlLock);
            SetRef(caught, "playerLook", look);
            SetRef(caught, "player", target);
            SetRef(caught, "playerController", player.GetComponent<CharacterController>());
            SetRef(caught, "screen", screen);

            // Respawn point at the player's current position
            GameObject respawn = GameObject.Find("PlayerRespawnPoint");
            if (respawn == null) {
                respawn = new GameObject("PlayerRespawnPoint");
                Undo.RegisterCreatedObjectUndo(respawn, "Create respawn point");
                respawn.transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);
            }
            SetRef(caught, "respawnPoint", respawn.transform);

            EditorSceneManager.MarkSceneDirty(player.scene);
            Selection.activeGameObject = systems;
            Debug.Log("School Escape: stealth, warning banner, meter and caught system added. Move 'PlayerRespawnPoint' to where the player should respawn.");
        }

        // ------------------------------------------------------------------ Supervisor and routes

        [MenuItem("GameObject/School Escape/Stealth/Create Supervisor (Cube)", false, 20)]
        public static void CreateSupervisor() {
            SupervisorSettings settings = LoadOrCreate<SupervisorSettings>("SupervisorSettings");
            SupervisorDialogue dialogue = LoadOrCreate<SupervisorDialogue>("SupervisorDialogue");

            var root = new GameObject("Supervisor");
            Undo.RegisterCreatedObjectUndo(root, "Create Supervisor");
            Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            root.transform.position = pos;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.9f;
            agent.speed = 2f;

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1.9f, 0.8f);
            Object.DestroyImmediate(body.GetComponent<Collider>());

            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Front";
            nose.transform.SetParent(root.transform, false);
            nose.transform.localPosition = new Vector3(0f, 1.6f, 0.5f);
            nose.transform.localScale = new Vector3(0.35f, 0.3f, 0.35f);
            Object.DestroyImmediate(nose.GetComponent<Collider>());

            var eye = new GameObject("Eye");
            eye.transform.SetParent(root.transform, false);
            eye.transform.localPosition = new Vector3(0f, 1.65f, 0.35f);

            var vision = root.AddComponent<SupervisorVision>();
            SetRef(vision, "eye", eye.transform);
            var visionSo = new SerializedObject(vision);
            int playerLayer = Object.FindFirstObjectByType<PlayerMotor>() != null ? Object.FindFirstObjectByType<PlayerMotor>().gameObject.layer : 0;
            visionSo.FindProperty("obstacleMask").intValue = playerLayer == 0 ? ~0 : ~(1 << playerLayer);
            visionSo.ApplyModifiedProperties();

            var brain = root.AddComponent<SupervisorBrain>();
            SetRef(brain, "settings", settings);
            SetRef(brain, "vision", vision);
            PatrolRoute route = Object.FindFirstObjectByType<PatrolRoute>();
            if (route != null) SetRef(brain, "patrolRoute", route);

            root.AddComponent<SupervisorDoorHandler>();
            root.AddComponent<SupervisorAnimator>();
            var barks = root.AddComponent<SupervisorBarks>();
            SetRef(barks, "brain", brain);
            SetRef(barks, "dialogue", dialogue);
            SetRef(barks, "warningUI", Object.FindFirstObjectByType<SupervisorWarningUI>());

            Selection.activeGameObject = root;
            Debug.Log("School Escape: supervisor created. Place it on the baked NavMesh and assign a Patrol Route.");
        }

        [MenuItem("GameObject/School Escape/Stealth/Create Patrol Route (4 points)", false, 21)]
        public static void CreatePatrolRoute() {
            var root = new GameObject("PatrolRoute");
            Undo.RegisterCreatedObjectUndo(root, "Create Patrol Route");
            root.AddComponent<PatrolRoute>();
            Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            root.transform.position = pos;
            Vector3[] offsets = { new Vector3(-4, 0, -4), new Vector3(4, 0, -4), new Vector3(4, 0, 4), new Vector3(-4, 0, 4) };
            for (int i = 0; i < offsets.Length; i++) {
                var wp = new GameObject("Waypoint_" + (i + 1));
                wp.transform.SetParent(root.transform, false);
                wp.transform.localPosition = offsets[i];
            }
            Selection.activeGameObject = root;
        }

        // ------------------------------------------------------------------ Zones

        [MenuItem("GameObject/School Escape/Stealth/Create School Zone (Restricted)", false, 30)]
        public static void CreateRestricted() => CreateZone("Zone_Restricted", ZoneType.Restricted, "Verboden gebied");

        [MenuItem("GameObject/School Escape/Stealth/Create School Zone (High Supervision)", false, 31)]
        public static void CreateHighSupervision() => CreateZone("Zone_HighSupervision", ZoneType.HighSupervision, "Bewaakte gang");

        [MenuItem("GameObject/School Escape/Stealth/Create School Zone (Safe)", false, 32)]
        public static void CreateSafe() => CreateZone("Zone_Safe", ZoneType.Safe, "Veilige plek");

        [MenuItem("GameObject/School Escape/Stealth/Create School Zone (Public)", false, 33)]
        public static void CreatePublic() => CreateZone("Zone_Public", ZoneType.Public, "Aula");

        [MenuItem("GameObject/School Escape/Stealth/Create 4 Test Zones In A Row", false, 40)]
        public static void CreateTestZones() {
            Vector3 origin = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            string[] names = { "Aula", "Bewaakte gang", "Docentenkamer", "Veilige kast" };
            ZoneType[] types = { ZoneType.Public, ZoneType.HighSupervision, ZoneType.Restricted, ZoneType.Safe };
            for (int i = 0; i < 4; i++) {
                GameObject go = BuildZone("TestZone_" + types[i], types[i], names[i], new Vector3(6f, 3f, 6f));
                go.transform.position = origin + new Vector3(i * 6f, 1.5f, 0f);
            }
        }

        // ------------------------------------------------------------------ Helpers

        private static void CreateZone(string name, ZoneType type, string displayName) {
            GameObject go = BuildZone(name, type, displayName, new Vector3(6f, 3f, 6f));
            Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            go.transform.position = pos + Vector3.up * 1.5f;
            Selection.activeGameObject = go;
        }

        private static GameObject BuildZone(string name, ZoneType type, string displayName, Vector3 size) {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create School Zone");
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var zone = go.AddComponent<SchoolZone>();
            var so = new SerializedObject(zone);
            so.FindProperty("zoneId").stringValue = name.ToLowerInvariant();
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("zoneType").enumValueIndex = (int)type;
            so.ApplyModifiedProperties();
            return go;
        }

        private static T LoadOrCreate<T>(string assetName) where T : ScriptableObject {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            if (guids.Length > 0) return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));

            string[] parts = { "Assets", "_Project", "ScriptableObjects", "Stealth" };
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++) {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, $"{Folder}/{assetName}.asset");
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component {
            T c = go.GetComponent<T>();
            return c != null ? c : Undo.AddComponent<T>(go);
        }

        private static void SetRef(Object target, string field, Object value) {
            if (target == null) return;
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"Field '{field}' not found on {target.GetType().Name}."); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
    }
}
#endif