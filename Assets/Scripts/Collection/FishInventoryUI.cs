using System.Collections.Generic;
using IslandFishing.Fishing;
using IslandFishing.Player;
using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Collection
{
    /// <summary>
    /// Mobile-friendly scrollable Fish Inventory UI with rarity/species filtering, sorting, and detail view.
    /// </summary>
    public class FishInventoryUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishCollectionManager collectionManager;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject otherPanelToClose;

        [Header("Top Bar")]
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text summaryText;
        [SerializeField] private Button rarityFilterButton;
        [SerializeField] private Text rarityFilterText;
        [SerializeField] private Button speciesFilterButton;
        [SerializeField] private Text speciesFilterText;
        [SerializeField] private Button sortButton;
        [SerializeField] private Text sortText;

        [Header("Scroll List")]
        [SerializeField] private Transform listContent;
        [SerializeField] private Font uiFont;

        [Header("Detail Panel")]
        [SerializeField] private Text detailNameText;
        [SerializeField] private Text detailRarityText;
        [SerializeField] private Text detailWeightText;
        [SerializeField] private Text detailQtyText;
        [SerializeField] private Text detailMetaText;

        private readonly List<GameObject> _spawnedRows = new List<GameObject>();
        private FishRarity? _rarityFilter;
        private int _speciesFilterIndex; // 0 = All Species
        private FishSortMode _sortMode = FishSortMode.Newest;
        private FishInventoryItem _selectedItem;

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(OpenPanel);
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
            if (rarityFilterButton != null) rarityFilterButton.onClick.AddListener(CycleRarityFilter);
            if (speciesFilterButton != null) speciesFilterButton.onClick.AddListener(CycleSpeciesFilter);
            if (sortButton != null) sortButton.onClick.AddListener(CycleSortMode);

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (collectionManager != null)
            {
                collectionManager.OnCollectionUpdated += RefreshIfOpen;
            }
        }

        private void OnDisable()
        {
            if (collectionManager != null)
            {
                collectionManager.OnCollectionUpdated -= RefreshIfOpen;
            }
        }

        public void OpenPanel()
        {
            if (otherPanelToClose != null)
            {
                otherPanelToClose.SetActive(false);
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (playerMovement != null)
            {
                playerMovement.SetMovementEnabled(false);
            }

            RefreshUI();
        }

        public void ClosePanel()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            if (playerMovement != null)
            {
                playerMovement.SetMovementEnabled(true);
            }
        }

        private void RefreshIfOpen()
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                RefreshUI();
            }
        }

        private void CycleRarityFilter()
        {
            if (!_rarityFilter.HasValue)
                _rarityFilter = FishRarity.Common;
            else if (_rarityFilter.Value == FishRarity.Common)
                _rarityFilter = FishRarity.Uncommon;
            else if (_rarityFilter.Value == FishRarity.Uncommon)
                _rarityFilter = FishRarity.Rare;
            else
                _rarityFilter = null;

            RefreshUI();
        }

        private void CycleSpeciesFilter()
        {
            int count = collectionManager != null && collectionManager.AllSpecies != null
                ? collectionManager.AllSpecies.Count
                : 0;

            _speciesFilterIndex = count > 0 ? (_speciesFilterIndex + 1) % (count + 1) : 0;
            RefreshUI();
        }

        private void CycleSortMode()
        {
            _sortMode = (FishSortMode)(((int)_sortMode + 1) % 4);
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (collectionManager == null)
                return;

            string speciesFilter = null;
            if (_speciesFilterIndex > 0 && collectionManager.AllSpecies != null && _speciesFilterIndex - 1 < collectionManager.AllSpecies.Count)
            {
                FishData fd = collectionManager.AllSpecies[_speciesFilterIndex - 1];
                speciesFilter = fd != null ? fd.FishName : null;
            }

            if (rarityFilterText != null)
                rarityFilterText.text = _rarityFilter.HasValue ? $"Rarity: {_rarityFilter.Value}" : "Rarity: All";

            if (speciesFilterText != null)
                speciesFilterText.text = string.IsNullOrEmpty(speciesFilter) ? "Species: All" : speciesFilter;

            if (sortText != null)
                sortText.text = $"Sort: {_sortMode}";

            List<FishInventoryItem> items = collectionManager.Inventory.GetFilteredAndSorted(_rarityFilter, speciesFilter, _sortMode);

            if (summaryText != null)
            {
                summaryText.text = $"Kept Fish: {items.Count} / {collectionManager.Inventory.TotalCount}";
            }

            ClearRows();

            if (items.Count == 0)
            {
                _selectedItem = null;
                UpdateDetailPanel(null);
                return;
            }

            bool foundSelected = false;
            for (int i = 0; i < items.Count; i++)
            {
                FishInventoryItem item = items[i];
                CreateRow(item);
                if (_selectedItem != null && item.catchId == _selectedItem.catchId)
                {
                    foundSelected = true;
                }
            }

            if (!foundSelected)
            {
                _selectedItem = items[0];
            }

            UpdateDetailPanel(_selectedItem);
        }

        private void CreateRow(FishInventoryItem item)
        {
            if (listContent == null)
                return;

            GameObject rowGo = new GameObject($"Row_{item.speciesName}_{item.catchId}");
            rowGo.transform.SetParent(listContent, false);

            RectTransform rect = rowGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, 68f);

            LayoutElement le = rowGo.AddComponent<LayoutElement>();
            le.preferredHeight = 68f;
            le.minHeight = 68f;

            Image bg = rowGo.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.24f, 0.32f, 0.85f);

            Button btn = rowGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            FishInventoryItem captured = item;
            btn.onClick.AddListener(() =>
            {
                _selectedItem = captured;
                UpdateDetailPanel(captured);
            });

            GameObject txtGo = new GameObject("Label");
            txtGo.transform.SetParent(rowGo.transform, false);
            RectTransform txtRect = txtGo.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(18f, 6f);
            txtRect.offsetMax = new Vector2(-18f, -6f);

            Text txt = txtGo.AddComponent<Text>();
            txt.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 24;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            int qty = collectionManager.Inventory.GetCountBySpecies(item.speciesName);
            txt.text = $"{item.speciesName}  [{item.rarity}]  —  {item.weightKg:0.00} kg   (x{qty})";
            txt.raycastTarget = false;

            _spawnedRows.Add(rowGo);
        }

        private void UpdateDetailPanel(FishInventoryItem item)
        {
            if (item == null)
            {
                if (detailNameText != null) detailNameText.text = "No Fish Selected";
                if (detailRarityText != null) detailRarityText.text = "Catch and keep fish to view details.";
                if (detailWeightText != null) detailWeightText.text = string.Empty;
                if (detailQtyText != null) detailQtyText.text = string.Empty;
                if (detailMetaText != null) detailMetaText.text = string.Empty;
                return;
            }

            if (detailNameText != null) detailNameText.text = item.speciesName;
            if (detailRarityText != null) detailRarityText.text = $"Rarity: {item.rarity}";
            if (detailWeightText != null) detailWeightText.text = $"Weight: {item.weightKg:0.00} kg";
            if (detailQtyText != null)
            {
                int qty = collectionManager.Inventory.GetCountBySpecies(item.speciesName);
                detailQtyText.text = $"In Inventory: {qty}";
            }
            if (detailMetaText != null) detailMetaText.text = $"ID: #{item.catchId}\nCaught: {item.caughtTimestamp}";
        }

        private void ClearRows()
        {
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i] != null)
                {
                    Destroy(_spawnedRows[i]);
                }
            }
            _spawnedRows.Clear();
        }
    }
}
