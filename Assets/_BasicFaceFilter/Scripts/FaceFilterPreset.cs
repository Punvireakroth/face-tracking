using UnityEngine;

namespace FaceTracking.Filters
{
    /// <summary>
    /// Defines a face filter look: 3D props, optional face texture overlay, and particle effects.
    /// Create via Assets > Create > Face Filters > Filter Preset.
    /// </summary>
    [CreateAssetMenu(fileName = "Filter_New", menuName = "Face Filters/Filter Preset")]
    public class FaceFilterPreset : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "New Filter";

        [TextArea(2, 4)]
        public string description;

        [Header("3D Props")]
        [Tooltip("Prefabs spawned as children of the tracked face (hats, ears, etc.).")]
        public GameObject[] propPrefabs;

        [Header("Face Reskin")]
        [Tooltip("Transparent overlay material mapped to the AR face mesh UVs. Leave empty for the default face material.")]
        public Material faceOverlayMaterial;

        [Tooltip("When enabled, the underlying face mesh is hidden (props-only filter).")]
        public bool hideFaceMesh;

        [Header("Particle Effects")]
        public GameObject particleEffectPrefab;

        public Vector3 particleLocalPosition = new(0f, 0.05f, -0.08f);

        public Vector3 particleLocalEulerAngles = Vector3.zero;
    }
}
