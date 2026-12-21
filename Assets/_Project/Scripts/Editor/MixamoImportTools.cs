#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SchoolEscape.EditorTools
{
    /// <summary>
    /// Sets the import settings Mixamo files need: Humanoid rig, looping (or not) and 'in place'
    /// (root transform baked into the pose, so the NavMeshAgent moves the character, not the animation).
    /// Select the FBX files in the Project window, right-click > School Escape.
    /// </summary>
    public static class MixamoImportTools
    {
        [MenuItem("Assets/School Escape/Mixamo: Set Up Selected As LOOPING (character, idle, walk, run, look around, talk)")]
        private static void SetUpLooping() => Apply(true);

        [MenuItem("Assets/School Escape/Mixamo: Set Up Selected As ONE-SHOT (notice, spotted, shrug)")]
        private static void SetUpOneShot() => Apply(false);

        private static void Apply(bool loop)
        {
            int count = 0;
            foreach (Object o in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(o);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;

                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    clip.loopTime = loop;
                    clip.loopPose = loop;
                    // "Bake Into Pose" for rotation, height and XZ position = animate in place
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = true;
                    clip.lockRootPositionXZ = true;
                    clip.keepOriginalOrientation = true;
                    clip.keepOriginalPositionY = true;
                    clip.keepOriginalPositionXZ = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"Mixamo setup applied to {count} file(s) ({(loop ? "looping" : "one-shot")}).");
        }
    }
}
#endif
