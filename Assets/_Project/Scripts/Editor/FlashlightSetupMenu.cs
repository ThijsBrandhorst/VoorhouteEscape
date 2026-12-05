#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SchoolEscape.Player;
using SchoolEscape.World;

namespace SchoolEscape.EditorTools {
    /// <summary>One-click setup for the flashlight and the night atmosphere.</summary>
    public static class FlashlightSetupMenu {
        [MenuItem("School Escape/Setup/Add Flashlight To Player")]
        public static void AddFlashlight() {
            PlayerMotor motor = Object.FindFirstObjectByType<PlayerMotor>();
            Camera cam = motor != null ? motor.GetComponentInChildren<Camera>(true) : null;
            if (cam == null) {
                EditorUtility.DisplayDialog("School Escape", "No Player with a camera found in the scene.", "OK");
                return;
            }

            Transform existing = cam.transform.Find("Flashlight");
            GameObject go = existing != null ? existing.gameObject : new GameObject("Flashlight");
            if (existing == null) {
                Undo.RegisterCreatedObjectUndo(go, "Create Flashlight");
                go.transform.SetParent(cam.transform, false);
                go.transform.localPosition = new Vector3(0.2f, -0.15f, 0.2f);
                go.transform.localRotation = Quaternion.identity;
            }

            var flash = go.GetComponent<Flashlight>();
            if (flash == null) flash = Undo.AddComponent<Flashlight>(go);
            SetRef(flash, "input", motor.GetComponent<PlayerInputReader>());
            SetRef(flash, "controlLock", motor.GetComponent<PlayerControlLock>());

            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("School Escape: flashlight added under the camera. Press F in Play mode.");
        }

        [MenuItem("School Escape/Setup/Add Night Atmosphere To Scene")]
        public static void AddNightAtmosphere() {
            GameObject go = GameObject.Find("NightAtmosphere");
            if (go == null) {
                go = new GameObject("NightAtmosphere");
                Undo.RegisterCreatedObjectUndo(go, "Create NightAtmosphere");
            }
            var night = go.GetComponent<NightAtmosphere>();
            if (night == null) night = Undo.AddComponent<NightAtmosphere>(go);
            if (Camera.main != null) SetRef(night, "targetCamera", Camera.main);

            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("School Escape: night atmosphere added. It applies when you press Play (the Scene view stays bright).");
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