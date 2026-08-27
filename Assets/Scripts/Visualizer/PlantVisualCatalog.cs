using System;
using UnityEngine;

[CreateAssetMenu(fileName = "PlantVisualCatalog", menuName = "CodeFarm/Plant Visual Catalog")]
public sealed class PlantVisualCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        public EntityType entityType;
        public GameObject prefab;
        [Min(0.1f)] public float instanceWidth = 1.2f;
        [Min(0.1f)] public float instanceHeight = 1f;
        [Range(1, 9)] public int instanceCount = 1;
        [Min(0f)] public float scatterRadius;
        public Vector3 rotationEuler;
        [Range(0f, 0.95f)] public float groundSinkRatio;
        public bool useGridLayout;
        public bool randomizeYaw = true;
    }

    public Entry[] entries = Array.Empty<Entry>();

    public bool TryGet(EntityType entityType, out Entry entry)
    {
        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i] == null || entries[i].entityType != entityType) continue;
            entry = entries[i];
            return entry.prefab != null;
        }

        entry = null;
        return false;
    }
}
