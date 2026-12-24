#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SchoolEscape.Core;
using SchoolEscape.Inventory;
using SchoolEscape.Objectives;
using SchoolEscape.Puzzles;
using SchoolEscape.UI;

namespace SchoolEscape.EditorTools
{
    /// <summary>Menus for the objective system: scene setup and a sample quest line.</summary>
    public static class ObjectiveSetupMenu
    {
        private const string Folder = "Assets/_Project/ScriptableObjects/Objectives";

        [MenuItem("School Escape/Setup/Add Objective System To Scene")]
        public static void AddObjectiveSystem()
        {
            GameObject go = GameObject.Find("ObjectiveSystems");
            if (go == null)
            {
                go = new GameObject("ObjectiveSystems");
                Undo.RegisterCreatedObjectUndo(go, "Create ObjectiveSystems");
            }
            var manager = go.GetComponent<ObjectiveManager>();
            if (manager == null) manager = Undo.AddComponent<ObjectiveManager>(go);
            var hud = go.GetComponent<ObjectiveHudUI>();
            if (hud == null) hud = Undo.AddComponent<ObjectiveHudUI>(go);

            SetRef(hud, "manager", manager);
            string[] guids = AssetDatabase.FindAssets("t:ObjectiveChain");
            if (guids.Length > 0)
                SetRef(manager, "chain", AssetDatabase.LoadAssetAtPath<ObjectiveChain>(AssetDatabase.GUIDToAssetPath(guids[0])));
            else
                Debug.LogWarning("No Objective Chain asset yet. Use School Escape > Create Sample Objectives, or Create > School Escape > Objectives > Objective Chain.");

            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
        }

        [MenuItem("School Escape/Create Sample Objectives")]
        public static void CreateSamples()
        {
            EnsureFolder();

            PuzzleDefinition language = Find<PuzzleDefinition>("Puzzle_TaalWerkwoorden");
            PuzzleDefinition math = Find<PuzzleDefinition>("Puzzle_RekenenGroep8");
            ItemDefinition key = Find<ItemDefinition>("Item_KlaslokaalSleutel");

            GameEventChannel escaped = LoadOrCreate<GameEventChannel>("Event_Escaped");

            var list = new List<ObjectiveDefinition>();

            var solve = Make("Objective_01_LosOp", "los_op", "Los de taalopdracht op", "",
                "Zoek een computer en los de vragen op.", false, "Goed zo! De opdracht is opgelost.",
                language != null ? ObjectiveRequirement.ForPuzzle(language) : ObjectiveRequirement.ForFlag("taal_opgelost", "Los de taalopdracht op"));
            list.Add(solve);

            var getKey = Make("Objective_02_Sleutel", "pak_sleutel", "Pak de sleutel van het klaslokaal", "",
                "Kijk goed rond: de sleutel is ergens verschenen.", false, "Je hebt de sleutel! Welke deur past erbij?",
                key != null ? ObjectiveRequirement.ForItem(key) : ObjectiveRequirement.ForFlag("sleutel", "Pak de sleutel"));
            list.Add(getKey);

            var bonus = Make("Objective_03_Bonus", "bonus_rekenen", "Los de rekenopdracht op", "",
                "Extra uitdaging! Je hoeft dit niet te doen.", true, "Wat een rekenkampioen!",
                math != null ? ObjectiveRequirement.ForPuzzle(math) : ObjectiveRequirement.ForFlag("reken_opgelost", "Los de rekenopdracht op"));
            list.Add(bonus);

            var exit = Make("Objective_04_Ontsnap", "ontsnap", "Ontsnap uit de school", "",
                "Vind de uitgang en open de deur.", false, "Je bent ontsnapt!",
                ObjectiveRequirement.ForEvent(escaped, "Open de uitgang"));
            list.Add(exit);

            string chainPath = $"{Folder}/ObjectiveChain.asset";
            var chain = AssetDatabase.LoadAssetAtPath<ObjectiveChain>(chainPath);
            if (chain == null)
            {
                chain = ScriptableObject.CreateInstance<ObjectiveChain>();
                chain.EditorInitialize(list, true, null);
                AssetDatabase.CreateAsset(chain, chainPath);
            }
            AssetDatabase.SaveAssets();
            Selection.activeObject = chain;
            EditorUtility.DisplayDialog("Voorbeelddoelen",
                "Sample objectives created in " + Folder + ".\n\nThe last goal finishes when the Game Event Channel 'Event_Escaped' is raised. " +
                "Give your exit door DoorController > Opened Channel = Event_Escaped.", "OK");
        }

        private static ObjectiveDefinition Make(string assetName, string id, string title, string desc, string hint,
            bool optional, string done, ObjectiveRequirement requirement)
        {
            string path = $"{Folder}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ObjectiveDefinition>(path);
            if (existing != null) return existing;
            var def = ScriptableObject.CreateInstance<ObjectiveDefinition>();
            def.EditorInitialize(id, title, desc, hint, optional, done, requirement);
            AssetDatabase.CreateAsset(def, path);
            return def;
        }

        private static T LoadOrCreate<T>(string assetName) where T : ScriptableObject
        {
            string path = $"{Folder}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T Find<T>(string assetName) where T : Object
        {
            string[] guids = AssetDatabase.FindAssets(assetName + " t:" + typeof(T).Name);
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static void EnsureFolder()
        {
            string[] parts = { "Assets", "_Project", "ScriptableObjects", "Objectives" };
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static void SetRef(Object target, string field, Object value)
        {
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
