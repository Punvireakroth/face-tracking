using UnityEngine;

namespace FaceTracking.Filters
{
    /// <summary>
    /// Lives on the AR face prefab. Spawns props and applies face materials when a filter preset is selected.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceFilterApplier : MonoBehaviour
    {
        [SerializeField]
        Transform m_PropsRoot;

        [SerializeField]
        MeshRenderer m_FaceMeshRenderer;

        [SerializeField]
        Material m_DefaultFaceMaterial;

        GameObject m_ActiveParticleEffect;
        FaceFilterPreset m_CurrentPreset;

        public FaceFilterPreset CurrentPreset => m_CurrentPreset;

        void Awake()
        {
            if (m_PropsRoot == null)
            {
                var root = transform.Find("FilterProps");
                if (root == null)
                {
                    root = new GameObject("FilterProps").transform;
                    root.SetParent(transform, false);
                }

                m_PropsRoot = root;
            }

            if (m_FaceMeshRenderer == null)
                m_FaceMeshRenderer = GetComponent<MeshRenderer>();

            if (m_DefaultFaceMaterial == null && m_FaceMeshRenderer != null && m_FaceMeshRenderer.sharedMaterial != null)
                m_DefaultFaceMaterial = m_FaceMeshRenderer.sharedMaterial;
        }

        public void Apply(FaceFilterPreset preset)
        {
            m_CurrentPreset = preset;
            ClearProps();
            ClearParticleEffect();

            if (preset == null)
            {
                ApplyFaceMaterial(m_DefaultFaceMaterial, false);
                return;
            }

            if (preset.propPrefabs != null)
            {
                foreach (var propPrefab in preset.propPrefabs)
                {
                    if (propPrefab == null)
                        continue;

                    Instantiate(propPrefab, m_PropsRoot);
                }
            }

            var overlay = preset.faceOverlayMaterial != null ? preset.faceOverlayMaterial : m_DefaultFaceMaterial;
            ApplyFaceMaterial(overlay, preset.hideFaceMesh);

            if (preset.particleEffectPrefab != null)
            {
                m_ActiveParticleEffect = Instantiate(preset.particleEffectPrefab, m_PropsRoot);
                m_ActiveParticleEffect.transform.localPosition = preset.particleLocalPosition;
                m_ActiveParticleEffect.transform.localEulerAngles = preset.particleLocalEulerAngles;
            }
        }

        void ApplyFaceMaterial(Material material, bool hideMesh)
        {
            if (m_FaceMeshRenderer == null)
                return;

            m_FaceMeshRenderer.enabled = !hideMesh;

            if (!hideMesh && material != null)
                m_FaceMeshRenderer.sharedMaterial = material;
        }

        void ClearProps()
        {
            if (m_PropsRoot == null)
                return;

            for (var i = m_PropsRoot.childCount - 1; i >= 0; i--)
                Destroy(m_PropsRoot.GetChild(i).gameObject);
        }

        void ClearParticleEffect()
        {
            m_ActiveParticleEffect = null;
        }
    }
}
