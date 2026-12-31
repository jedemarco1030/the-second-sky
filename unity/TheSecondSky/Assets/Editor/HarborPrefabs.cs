using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SecondSky.EditorTools
{
    /// <summary>
    /// Saves the first built instance of each reusable harbor composite as a prefab under
    /// Assets/Prefabs/Harbor, so future locations assemble from the same kit pieces
    /// (kit GLB + shared material + collider + behaviour) instead of rebuilding them.
    /// The scene keeps its own instances; prefabs are regenerated with every harbor build.
    /// </summary>
    public static class HarborPrefabs
    {
        public const string Dir = "Assets/Prefabs/Harbor";

        private static readonly string[] Composites = { "Lamp", "Crates", "Radio", "Boat", "MarketStall", "Fence" };

        private static readonly string[] KitPieces =
        {
            "barrel", "crate_large", "crate_small", "sack", "lamp_post", "wall_lantern", "fence_3m", "fence_4m",
            "mooring_bollard", "rope_coil", "net_rack", "fish_crate", "hanging_sign", "conduit_pylon",
            "shrub_round", "shrub_flowering", "shrub_hydrangea", "grass_tuft", "planter_box", "tree_small",
            "house_inn", "house_moonhouse", "house_grocer", "house_workshop", "beacon_islet", "armillary",
        };

        public static void SaveKitPrefabs(Transform root)
        {
            Directory.CreateDirectory(Dir);
            Directory.CreateDirectory(Dir + "/Kit");
            var seen = new HashSet<string>();
            int saved = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string name = t.name;
                bool composite = System.Array.IndexOf(Composites, name) >= 0;
                bool kit = System.Array.IndexOf(KitPieces, name) >= 0;
                if (!(composite || kit) || !seen.Add(name)) continue;
                // Skip kit pieces nested inside a composite; the composite already carries them.
                if (kit && t.parent != null && System.Array.IndexOf(Composites, t.parent.name) >= 0) { seen.Remove(name); continue; }

                var copy = Object.Instantiate(t.gameObject);
                copy.name = name;
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 0f, 0f));
                copy.transform.localScale = Vector3.one;
                string path = $"{Dir}/{(kit ? "Kit/" : "")}{name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(copy, path, out bool ok);
                Object.DestroyImmediate(copy);
                if (ok) saved++;
                else Debug.LogWarning($"[Harbor] Could not save prefab {path}");
            }
            Debug.Log($"[Harbor] Saved {saved} reusable prefabs to {Dir}");
        }
    }
}
