#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using SchoolEscape.Inventory;

namespace SchoolEscape.EditorTools
{
    /// <summary>Menu: School Escape > Create Sample Items. Existing assets are never overwritten.</summary>
    public static class SampleItemCreator
    {
        private const string Folder = "Assets/_Project/ScriptableObjects/Items";

        [MenuItem("School Escape/Create Sample Items")]
        public static void CreateAll()
        {
            string[] parts = { "Assets", "_Project", "ScriptableObjects", "Items" };
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }

            int created = 0;
            Make("Item_KlaslokaalSleutel", "klaslokaal_sleutel", "Klaslokaalsleutel", "De sleutel van het klaslokaal.", ItemCategory.Key, true, new Color(1f, 0.85f, 0.2f), ref created);
            Make("Item_BibliotheekSleutel", "bibliotheek_sleutel", "Bibliotheeksleutel", "Een sleutel met een boekje eraan.", ItemCategory.Key, true, new Color(0.3f, 0.6f, 1f), ref created);
            Make("Item_OpslagSleutel", "opslag_sleutel", "Opslagsleutel", "De sleutel van de opslagruimte.", ItemCategory.Key, true, new Color(0.3f, 0.9f, 0.5f), ref created);
            Make("Item_UitgangSleutel", "uitgang_sleutel", "Uitgangssleutel", "De sleutel van de uitgang. Bijna vrij!", ItemCategory.Key, true, new Color(1f, 0.4f, 0.8f), ref created);
            Make("Item_Hamer", "hamer", "Hamer", "Hiermee kun je een barricade slopen.", ItemCategory.Tool, false, new Color(0.55f, 0.35f, 0.2f), ref created);
            Make("Item_Koevoet", "koevoet", "Koevoet", "Handig om kisten open te breken.", ItemCategory.Tool, false, new Color(0.85f, 0.25f, 0.25f), ref created);
            Make("Item_Notitie", "mysterieuze_notitie", "Mysterieuze notitie", "Er staat een geheime boodschap op.", ItemCategory.Note, false, new Color(0.95f, 0.95f, 0.85f), ref created);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Voorbeeldvoorwerpen", $"Created: {created}\n\nLocation: {Folder}", "OK");
        }

        private static void Make(string assetName, string id, string display, string desc, ItemCategory cat, bool consumable, Color color, ref int created)
        {
            string path = $"{Folder}/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<ItemDefinition>(path) != null) return;
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.EditorInitialize(id, display, desc, cat, consumable, color);
            AssetDatabase.CreateAsset(item, path);
            created++;
        }
    }
}
#endif
