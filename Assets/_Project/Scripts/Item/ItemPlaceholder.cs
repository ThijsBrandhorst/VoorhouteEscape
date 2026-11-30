using UnityEngine;

namespace SchoolEscape.Inventory
{
    /// <summary>Creates a small coloured cube for items that have no model yet.</summary>
    public static class ItemPlaceholder
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public static GameObject Create(ItemDefinition item, float size, bool withCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Placeholder_" + item.ItemId;
            go.transform.localScale = Vector3.one * size;

            if (!withCollider && go.TryGetComponent(out Collider col))
            {
                col.enabled = false;
                Object.Destroy(col);
            }

            var block = new MaterialPropertyBlock();
            var r = go.GetComponent<Renderer>();
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, item.PlaceholderColor);
            block.SetColor(ColorId, item.PlaceholderColor);
            r.SetPropertyBlock(block);
            return go;
        }
    }
}
