using System.Collections;
using System.Collections.Generic;
using IslandFishing.Player;
using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Equipment
{
    /// <summary>
    /// Mobile-friendly Equipment Shop & Gear Management UI.
    /// Keeps purchasing and equipment logic inside EquipmentManager.
    /// </summary>
    public class EquipmentShopUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EquipmentManager equipmentManager;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject[] otherPanelsToClose;

        [Header("Top Bar")]
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text coinsText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button categoryFilterButton;
        [SerializeField] private Text categoryFilterText;

        [Header("Scroll List")]
        [SerializeField] private Transform listContent;
        [SerializeField] private Font uiFont;

        [Header("Detail Panel")]
        [SerializeField] private Text detailNameText;
        [SerializeField] private Text detailCategoryText;
        [SerializeField] private Text detailPriceText;
        [SerializeField] private Text detailDescText;
        [SerializeField] private Text detailStatsText;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private Text purchaseButtonText;
        [SerializeField] private Button equipButton;
        [SerializeField] private Text equipButtonText;

        private readonly List<GameObject> _spawnedRows = new List<GameObject>();
        private EquipmentCategory? _categoryFilter;
        private FishingEquipmentData _selectedItem;
        private Coroutine _statusRoutine;

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(OpenPanel);
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
            if (categoryFilterButton != null) categoryFilterButton.onClick.AddListener(CycleCategoryFilter);
            if (purchaseButton != null) purchaseButton.onClick.AddListener(HandlePurchaseClicked);
            if (equipButton != null) equipButton.onClick.AddListener(HandleEquipClicked);

            if (panelRoot != null) panelRoot.SetActive(false);
            if (statusText != null) statusText.text = string.Empty;
        }

        private void OnEnable()
        {
            if (equipmentManager != null)
            {
                equipmentManager.OnEquipmentChanged += RefreshIfOpen;
                if (equipmentManager.Wallet != null)
                {
                    equipmentManager.Wallet.OnBalanceChanged += UpdateCoinsDisplay;
                }
            }
        }

        private void OnDisable()
        {
            if (equipmentManager != null)
            {
                equipmentManager.OnEquipmentChanged -= RefreshIfOpen;
                if (equipmentManager.Wallet != null)
                {
                    equipmentManager.Wallet.OnBalanceChanged -= UpdateCoinsDisplay;
                }
            }
        }

        public void OpenPanel()
        {
            if (otherPanelsToClose != null)
            {
                foreach (GameObject p in otherPanelsToClose)
                {
                    if (p != null) p.SetActive(false);
                }
            }

            if (panelRoot != null) panelRoot.SetActive(true);
            if (playerMovement != null) playerMovement.SetMovementEnabled(false);

            RefreshUI();
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (playerMovement != null) playerMovement.SetMovementEnabled(true);
        }

        private void RefreshIfOpen()
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                RefreshUI();
            }
        }

        private void CycleCategoryFilter()
        {
            if (!_categoryFilter.HasValue)
                _categoryFilter = EquipmentCategory.Rod;
            else if (_categoryFilter.Value == EquipmentCategory.Rod)
                _categoryFilter = EquipmentCategory.Reel;
            else if (_categoryFilter.Value == EquipmentCategory.Reel)
                _categoryFilter = EquipmentCategory.Line;
            else if (_categoryFilter.Value == EquipmentCategory.Line)
                _categoryFilter = EquipmentCategory.Bait;
            else
                _categoryFilter = null;

            RefreshUI();
        }

        private void UpdateCoinsDisplay(int balance)
        {
            if (coinsText != null)
            {
                coinsText.text = $"Coins: {balance}";
            }
        }

        private void RefreshUI()
        {
            if (equipmentManager == null || equipmentManager.AllEquipment == null)
                return;

            if (equipmentManager.Wallet != null)
            {
                UpdateCoinsDisplay(equipmentManager.Wallet.Balance);
            }

            if (categoryFilterText != null)
            {
                categoryFilterText.text = _categoryFilter.HasValue ? $"Filter: {_categoryFilter.Value}" : "Filter: All";
            }

            ClearRows();

            FishingEquipmentData firstMatch = null;
            bool foundSelected = false;
            IReadOnlyList<FishingEquipmentData> all = equipmentManager.AllEquipment;

            for (int i = 0; i < all.Count; i++)
            {
                FishingEquipmentData item = all[i];
                if (item == null)
                    continue;

                if (_categoryFilter.HasValue && item.Category != _categoryFilter.Value)
                    continue;

                if (firstMatch == null) firstMatch = item;
                if (_selectedItem == item) foundSelected = true;

                CreateRow(item);
            }

            if (!foundSelected)
            {
                _selectedItem = firstMatch;
            }

            UpdateDetailPanel(_selectedItem);
        }

        private void CreateRow(FishingEquipmentData item)
        {
            if (listContent == null)
                return;

            bool owned = equipmentManager.Inventory.IsOwned(item.EquipmentId);
            bool equipped = equipmentManager.Inventory.IsEquipped(item.Category, item.EquipmentId);

            GameObject rowGo = new GameObject($"EquipRow_{item.EquipmentId}");
            rowGo.transform.SetParent(listContent, false);

            RectTransform rect = rowGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, 70f);

            LayoutElement le = rowGo.AddComponent<LayoutElement>();
            le.preferredHeight = 70f;
            le.minHeight = 70f;

            Image bg = rowGo.AddComponent<Image>();
            bg.color = equipped
                ? new Color(0.18f, 0.36f, 0.28f, 0.92f)
                : owned
                    ? new Color(0.16f, 0.26f, 0.36f, 0.88f)
                    : new Color(0.12f, 0.17f, 0.22f, 0.84f);

            Button btn = rowGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            FishingEquipmentData captured = item;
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
            txt.fontSize = 23;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            string tag = equipped ? "EQUIPPED" : owned ? "OWNED" : $"{item.Price} Coins";
            txt.text = $"{item.DisplayName}  [{item.Category}]  —  {tag}";
            txt.raycastTarget = false;

            _spawnedRows.Add(rowGo);
        }

        private void UpdateDetailPanel(FishingEquipmentData item)
        {
            if (item == null)
            {
                if (detailNameText != null) detailNameText.text = "Select Gear";
                if (detailCategoryText != null) detailCategoryText.text = string.Empty;
                if (detailPriceText != null) detailPriceText.text = string.Empty;
                if (detailDescText != null) detailDescText.text = string.Empty;
                if (detailStatsText != null) detailStatsText.text = string.Empty;
                if (purchaseButton != null) purchaseButton.gameObject.SetActive(false);
                if (equipButton != null) equipButton.gameObject.SetActive(false);
                return;
            }

            bool owned = equipmentManager.Inventory.IsOwned(item.EquipmentId);
            bool equipped = equipmentManager.Inventory.IsEquipped(item.Category, item.EquipmentId);
            bool canAfford = equipmentManager.Wallet != null && equipmentManager.Wallet.CanAfford(item.Price);

            if (detailNameText != null) detailNameText.text = item.DisplayName;
            if (detailCategoryText != null) detailCategoryText.text = $"Category: {item.Category}";
            if (detailPriceText != null) detailPriceText.text = owned ? "Owned" : $"Price: {item.Price} Coins";
            if (detailDescText != null) detailDescText.text = item.Description;
            if (detailStatsText != null) detailStatsText.text = item.GetStatsSummary();

            if (purchaseButton != null)
            {
                purchaseButton.gameObject.SetActive(!owned);
                purchaseButton.interactable = !owned && canAfford;
                if (purchaseButtonText != null)
                {
                    purchaseButtonText.text = canAfford ? $"BUY ({item.Price})" : $"NEED {item.Price}";
                }
            }

            if (equipButton != null)
            {
                equipButton.gameObject.SetActive(owned);
                equipButton.interactable = owned && !equipped;
                if (equipButtonText != null)
                {
                    equipButtonText.text = equipped ? "EQUIPPED" : "EQUIP";
                }
            }
        }

        private void HandlePurchaseClicked()
        {
            if (_selectedItem == null || equipmentManager == null)
                return;

            equipmentManager.TryPurchase(_selectedItem.EquipmentId, out string msg);
            ShowStatus(msg);
            RefreshUI();
        }

        private void HandleEquipClicked()
        {
            if (_selectedItem == null || equipmentManager == null)
                return;

            equipmentManager.TryEquip(_selectedItem.EquipmentId, out string msg);
            ShowStatus(msg);
            RefreshUI();
        }

        private void ShowStatus(string message)
        {
            if (statusText == null)
                return;

            if (_statusRoutine != null) StopCoroutine(_statusRoutine);
            statusText.text = message;
            _statusRoutine = StartCoroutine(ClearStatusAfterDelay(2.4f));
        }

        private IEnumerator ClearStatusAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (statusText != null) statusText.text = string.Empty;
            _statusRoutine = null;
        }

        private void ClearRows()
        {
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i] != null) Destroy(_spawnedRows[i]);
            }
            _spawnedRows.Clear();
        }
    }
}
