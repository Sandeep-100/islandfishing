using IslandFishing.Equipment;
using UnityEngine;

namespace IslandFishing.Player
{
    /// <summary>
    /// Keeps equipped fishing rod visuals synchronized with EquipmentManager without altering equipment logic.
    /// </summary>
    public class CharacterEquipmentAttachment : MonoBehaviour
    {
        [SerializeField] private EquipmentManager equipmentManager;
        [SerializeField] private Renderer rodShaftRenderer;
        [SerializeField] private Renderer rodHandleRenderer;

        [Header("Rod Visual Tints")]
        [SerializeField] private Color basicShaftColor = new Color(0.76f, 0.61f, 0.38f, 1f);
        [SerializeField] private Color improvedShaftColor = new Color(0.24f, 0.64f, 0.68f, 1f);
        [SerializeField] private Color proShaftColor = new Color(0.22f, 0.24f, 0.30f, 1f);
        [SerializeField] private Color proHandleColor = new Color(0.82f, 0.62f, 0.24f, 1f);
        [SerializeField] private Color defaultHandleColor = new Color(0.45f, 0.28f, 0.16f, 1f);

        private MaterialPropertyBlock _shaftBlock;
        private MaterialPropertyBlock _handleBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _shaftBlock = new MaterialPropertyBlock();
            _handleBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (equipmentManager != null)
            {
                equipmentManager.OnEquipmentChanged += RefreshEquippedVisuals;
                RefreshEquippedVisuals();
            }
        }

        private void OnDisable()
        {
            if (equipmentManager != null)
            {
                equipmentManager.OnEquipmentChanged -= RefreshEquippedVisuals;
            }
        }

        public void RefreshEquippedVisuals()
        {
            if (equipmentManager == null) return;

            FishingEquipmentData rod = equipmentManager.GetEquipped(EquipmentCategory.Rod);
            string id = rod != null ? rod.EquipmentId : "rod_basic";

            Color shaftCol = basicShaftColor;
            Color handleCol = defaultHandleColor;

            if (id == "rod_improved")
            {
                shaftCol = improvedShaftColor;
            }
            else if (id == "rod_pro")
            {
                shaftCol = proShaftColor;
                handleCol = proHandleColor;
            }

            if (rodShaftRenderer != null)
            {
                _shaftBlock.SetColor(BaseColorId, shaftCol);
                rodShaftRenderer.SetPropertyBlock(_shaftBlock);
            }

            if (rodHandleRenderer != null)
            {
                _handleBlock.SetColor(BaseColorId, handleCol);
                rodHandleRenderer.SetPropertyBlock(_handleBlock);
            }
        }
    }
}
