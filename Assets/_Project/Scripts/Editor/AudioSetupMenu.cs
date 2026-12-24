#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SchoolEscape.Audio;
using SchoolEscape.NPC;
using SchoolEscape.Player;

namespace SchoolEscape.EditorTools {
    /// <summary>Audio setup: one-click scene setup and auto-filling the library from a folder of sound files.</summary>
    public static class AudioSetupMenu {
        private const string LibraryFolder = "Assets/_Project/ScriptableObjects/Audio";

        [MenuItem("School Escape/Setup/Add Audio System To Scene")]
        public static void AddAudioSystem() {
            AudioLibrary library = LoadOrCreateLibrary();
            library.EnsureAllEntries();
            EditorUtility.SetDirty(library);

            GameObject go = GameObject.Find("AudioSystems");
            if (go == null) {
                go = new GameObject("AudioSystems");
                Undo.RegisterCreatedObjectUndo(go, "Create AudioSystems");
            }
            var manager = go.GetComponent<AudioManager>();
            if (manager == null) manager = Undo.AddComponent<AudioManager>(go);
            SetRef(manager, "library", library);

            PlayerMotor motor = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
            if (motor != null) {
                var steps = motor.GetComponent<FootstepPlayer>();
                if (steps == null) steps = Undo.AddComponent<FootstepPlayer>(motor.gameObject);
                SetRef(steps, "motor", motor);
                SetRef(steps, "settings", new SerializedObject(motor).FindProperty("settings").objectReferenceValue);

                var pant = motor.GetComponent<PantingPlayer>();
                if (pant == null) pant = Undo.AddComponent<PantingPlayer>(motor.gameObject);
                SetRef(pant, "stamina", motor.GetComponent<PlayerStamina>());
            }

            foreach (SupervisorBrain brain in UnityEngine.Object.FindObjectsByType<SupervisorBrain>(FindObjectsSortMode.None)) {
                var audio = brain.GetComponent<SupervisorAudio>();
                if (audio == null) audio = Undo.AddComponent<SupervisorAudio>(brain.gameObject);
                SetRef(audio, "brain", brain);
            }

            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeObject = library;
            Debug.Log("School Escape: audio system added. Fill the Audio Library with sounds (see School Escape > Audio > Auto-Fill Library From Folder).");
        }

        [MenuItem("School Escape/Audio/Auto-Fill Library From Folder...")]
        public static void AutoFill() {
            AudioLibrary library = Selection.activeObject as AudioLibrary ?? FindLibrary();
            if (library == null) {
                EditorUtility.DisplayDialog("Audio", "No Audio Library found. Run School Escape > Setup > Add Audio System To Scene first.", "OK");
                return;
            }

            library.EnsureAllEntries();
            string absolute = EditorUtility.OpenFolderPanel("Choose the folder with your sound files (inside Assets)", Application.dataPath, "");
            if (string.IsNullOrEmpty(absolute)) return;
            string data = Application.dataPath.Replace('\\', '/');
            absolute = absolute.Replace('\\', '/');
            if (!absolute.StartsWith(data)) {
                EditorUtility.DisplayDialog("Audio", "The folder must be inside your project's Assets folder.", "OK");
                return;
            }
            string relative = "Assets" + absolute.Substring(data.Length);

            var ids = (SoundId[])Enum.GetValues(typeof(SoundId));
            var snake = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++) snake[i] = ToSnake(ids[i].ToString());

            var found = new Dictionary<SoundId, List<AudioClip>>();
            var unmatched = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { relative })) {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip == null) continue;
                string name = clip.name.ToLowerInvariant().Replace(' ', '_').Replace('-', '_');

                int best = -1, bestLength = 0;
                for (int i = 0; i < snake.Length; i++) {
                    string s = snake[i];
                    if (!name.StartsWith(s) || s.Length <= bestLength) continue;
                    if (name.Length == s.Length || name[s.Length] == '_' || char.IsDigit(name[s.Length])) { best = i; bestLength = s.Length; }
                }
                if (best < 0) { unmatched.Add(clip.name); continue; }
                if (!found.TryGetValue(ids[best], out List<AudioClip> list)) found[ids[best]] = list = new List<AudioClip>();
                list.Add(clip);
            }

            Undo.RecordObject(library, "Auto-fill audio library");
            int filled = 0;
            foreach (SoundEntry entry in library.Entries) {
                if (!found.TryGetValue(entry.id, out List<AudioClip> clips)) continue;
                clips.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
                entry.clips = clips.ToArray();
                filled++;
            }
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();

            Debug.Log($"Audio auto-fill: {filled} sounds filled. {unmatched.Count} files did not match any sound name: {string.Join(", ", unmatched)}", library);
            EditorUtility.DisplayDialog("Audio", $"{filled} sounds filled.\n{unmatched.Count} files did not match a sound name (see Console).", "OK");
            Selection.activeObject = library;
        }

        [MenuItem("School Escape/Audio/Log Missing Sounds")]
        public static void LogMissing() {
            AudioLibrary library = Selection.activeObject as AudioLibrary ?? FindLibrary();
            if (library == null) return;
            int missing = 0;
            var sb = new StringBuilder();
            foreach (SoundEntry e in library.Entries) {
                if (e.HasClips) continue;
                sb.AppendLine(ToSnake(e.id.ToString()));
                missing++;
            }
            Debug.Log($"{missing} of {library.Entries.Count} sounds have no clips yet:\n{sb}", library);
        }

        private static string ToSnake(string s) {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++) {
                if (char.IsUpper(s[i]) && i > 0) sb.Append('_');
                sb.Append(char.ToLowerInvariant(s[i]));
            }
            return sb.ToString();
        }

        private static AudioLibrary FindLibrary() {
            string[] guids = AssetDatabase.FindAssets("t:AudioLibrary");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<AudioLibrary>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static AudioLibrary LoadOrCreateLibrary() {
            AudioLibrary existing = FindLibrary();
            if (existing != null) return existing;

            string[] parts = { "Assets", "_Project", "ScriptableObjects", "Audio" };
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++) {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
            var library = ScriptableObject.CreateInstance<AudioLibrary>();
            library.EnsureAllEntries();
            AssetDatabase.CreateAsset(library, LibraryFolder + "/AudioLibrary.asset");
            AssetDatabase.SaveAssets();
            return library;
        }

        private static void SetRef(UnityEngine.Object target, string field, UnityEngine.Object value) {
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