using UnityEngine;

namespace IdyllicFantasyNature
{
    [ExecuteInEditMode]
    public class VegetationBendControl : MonoBehaviour
    {
        [SerializeField] private bool _enableBendFeature = false;
        [Tooltip("The origin where the impact on the object starts")]
        [SerializeField] private Transform _bendOrigin;
        [Range(0.3f, 1)]
        [Tooltip("object starts to bend when the player is at a certain distance")]
        [SerializeField] private float _startBendRange;
        [Range(0, 1)]
        [SerializeField] private float _bendStrength;
        [Tooltip("material of the vegetation objects")]
        [SerializeField] private Material[] _material;

        // current world space position of the bending object 
        private Vector3 _currentBendPosition;

        private void Update()
        {
            if (_enableBendFeature)
            {
                moveOnVegetation();
            }

        }

        private void OnValidate()
        {
            BendSettings();
        }

        /// <summary>
        /// the material gets the object position to know when to bend
        /// only updates when player moves
        /// </summary>
        void moveOnVegetation()
        {
            Transform origin = _bendOrigin;
            if (origin == null)
            {
                // This prefab can be dropped into a scene without assigning an origin, so use
                // the playable cat when available instead of throwing every frame.
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null) origin = player.transform;
            }
            if (origin == null || _material == null) return;

            Vector3 bendPosition = origin.position;
            if (_currentBendPosition != bendPosition)
            {
                for (int i = 0; i < _material.Length; i++)
                {
                    if (_material[i] != null)
                        _material[i].SetVector("_Player_Position", bendPosition);
                }

                _currentBendPosition = bendPosition;
            }
        }

        /// <summary>
        /// the material gets the bend settings
        /// </summary>
        void BendSettings()
        {
            if (_material == null) return;
            for (int i = 0; i < _material.Length; i++)
            {
                if (_material[i] == null) continue;
                _material[i].SetFloat("_Bend_Strength", _bendStrength);
                _material[i].SetFloat("_Start_Bend_Range", _startBendRange);
            }
        }
    }
}
