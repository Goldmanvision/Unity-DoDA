using DoDA.Data;
using UnityEngine;

namespace DoDA.TestRoom
{
    // Ticket 27: spawns placeholder world items as colored physics cubes sized from the item footprint. Final art comes later.
    public static class WorldItems
    {
        public const float CellMeters = 0.12f;
        public const float ThicknessMeters = 0.1f;
        public const float DropForwardMeters = 1.2f;
        public const float DropDownMeters = 0.3f;

        public static WorldItem Spawn(Vector3 position, Quaternion rotation, ItemDefinition def, int count, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "WorldItem_" + def.Id;
            float w = Mathf.Max(def.Width, 1) * CellMeters;
            float h = Mathf.Max(def.Height, 1) * CellMeters;
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = new Vector3(w, ThicknessMeters, h);
            Rigidbody body = go.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(def.WeightKg * Mathf.Max(1, count), 0.01f); // Ticket 29: mass from item weight in kilograms
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = color;
            WorldItem item = go.AddComponent<WorldItem>();
            item.Item = def;
            item.Count = count;
            return item;
        }

        // Drops a stack in front of the camera. index lifts each extra stack so several drops do not start inside each other.
        public static WorldItem DropInFront(Camera cam, ItemDefinition def, int count, Color color, int index)
        {
            Vector3 flat = cam.transform.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 position = cam.transform.position + flat * DropForwardMeters + Vector3.down * DropDownMeters + Vector3.up * (0.15f * index);
            return Spawn(position, Quaternion.LookRotation(flat, Vector3.up), def, count, color);
        }
    }
}