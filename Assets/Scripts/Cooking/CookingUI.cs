using System.Collections;
using System.Collections.Generic;
using IslandFishing.Collection;
using IslandFishing.Player;
using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Cooking
{
    /// <summary>
    /// Mobile-friendly Campfire Cooking & Cooked Food UI.
    /// Allows selecting raw fish from inventory to cook with progress feedback,
    /// and consuming cooked fish.
    /// </summary>
    public class CookingUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CookingManager cookingManager;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private CampfireInteraction campfireInteraction;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject[] otherPanelsToClose;

        [Header("Top Bar")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button rawTabButton;
        [SerializeField] private Button cookedTabButton;
        [SerializeField] private Text summaryText;
        [SerializeField] private Text statusText;

        [Header("Scroll List")]
        [SerializeField] private Transform listContent;
        [SerializeField] private Font uiFont;

        [Header("Detail Panel")]
        [SerializeField] private Text detailNameText;
        [SerializeField] private Text detailRarityText;
        [SerializeField] private Text detailWeightText;
        [SerializeField] private Text detailInfoText;
        [SerializeField] private Button cookButton;
        [SerializeField] private Button eatButton;

        [Header("Cooking Progress Bar")]
        [SerializeField] private GameObject progressRoot;
        [SerializeField] private Image progressFill;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private readonly List<GameObject> _spawnedRows = new List<GameObject>();
        private bool _showingCookedTab;
        private FishInventoryItem _selectedRaw;
        private CookedFoodItem _selectedCooked;
        private Coroutine _statusRoutine;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
            if (rawTabButton != null) rawTabButton.onClick.AddListener(() => SwitchTab(false));
            if (cookedTabButton != null) cookedTabButton.onClick.AddListener(() => SwitchTab(true));
            if (cookButton != null) cookButton.onClick.AddListener(HandleCookClicked);
            if (eatButton != null) eatButton.onClick.AddListener(HandleEatClicked);

            if (panelRoot != null) panelRoot.SetActive(false);
            if (progressRoot != null) progressRoot.SetActive(false);
            if (statusText != null) statusText.text = string.Empty;
        }

        private void OnEnable()
        {
            if (cookingManager != null)
            {
                cookingManager.OnCookingProgress += UpdateProgress;
                cookingManager.OnCookingCompleted += HandleCookingCompleted;
                cookingManager.OnCookingCancelled += HandleCookingCancelled;
                cookingManager.OnCookingDataChanged += RefreshIfOpen;

                if (cookingManager.CollectionManager != null)
                {
                    cookingManager.CollectionManager.OnCollectionUpdated += RefreshIfOpen;
                }
            }
        }

        private void OnDisable()
        {
            if (cookingManager != null)
            {
                cookingManager.OnCookingProgress -= UpdateProgress;
                cookingManager.OnCookingCompleted -= HandleCookingCompleted;
                cookingManager.OnCookingCancelled -= HandleCookingCancelled;
                cookingManager.OnCookingDataChanged -= RefreshIfOpen;

                if (cookingManager.CollectionManager != null)
                {
                    cookingManager.CollectionManager.OnCollectionUpdated -= RefreshIfOpen;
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
            if (cookingManager != null && cookingManager.IsCooking)
            {
                cookingManager.CancelCooking();
            }

            if (panelRoot != null) panelRoot.SetActive(false);
            if (progressRoot != null) progressRoot.SetActive(false);
            if (playerMovement != null) playerMovement.SetMovementEnabled(true);
            if (campfireInteraction != null) campfireInteraction.NotifyCookingClosed();
        }

        private void SwitchTab(bool showCooked)
        {
            _showingCookedTab = showCooked;
            RefreshUI();
        }

        private void RefreshIfOpen()
        {
            if (IsOpen)
            {
                RefreshUI();
            }
        }

        private void RefreshUI()
        {
            if (cookingManager == null)
                return;

            ClearRows();

            int rawCount = cookingManager.CollectionManager != null ? cookingManager.CollectionManager.Inventory.TotalCount : 0;
            int cookedCount = cookingManager.CookedInventory.TotalCount;
            if (summaryText != null)
            {
                summaryText.text = $"Raw: {rawCount}  |  Cooked: {cookedCount}";
            }

            if (_showingCookedTab)
            {
                RefreshCookedList();
            }
            else
            {
                RefreshRawList();
            }
        }

        private void RefreshRawList()
        {
            if (cookingManager.CollectionManager == null)
                return;

            IReadOnlyList<FishInventoryItem> items = cookingManager.CollectionManager.Inventory.Items;
            if (items.Count == 0)
            {
                _selectedRaw = null;
                UpdateRawDetails(null);
                return;
            }

            bool found = false;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                FishInventoryItem item = items[i];
                int qty = cookingManager.CollectionManager.Inventory.GetCountBySpecies(item.speciesName);
                CreateRow($"{item.speciesName}  [{item.rarity}]  {item.weightKg:0.00} kg  (x{qty})", () =>
                {
                    _selectedRaw = item;
                    UpdateRawDetails(item);
                });

                if (_selectedRaw != null && item.catchId == _selectedRaw.catchId)
                    found = true;
            }

            if (!found) _selectedRaw = items[items.Count - 1];
            UpdateRawDetails(_selectedRaw);
        }

        private void RefreshCookedList()
        {
            IReadOnlyList<CookedFoodItem> items = cookingManager.CookedInventory.Items;
            if (items.Count == 0)
            {
                _selectedCooked = null;
                UpdateCookedDetails(null);
                return;
            }

            bool found = false;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                CookedFoodItem item = items[i];
                int qty = cookingManager.CookedInventory.GetCountByName(item.cookedName);
                CreateRow($"{item.cookedName}  [{item.rarity}]  {item.weightKg:0.00} kg  (x{qty})", () =>
                {
                    _selectedCooked = item;
                    UpdateCookedDetails(item);
                });

                if (_selectedCooked != null && item.foodId == _selectedCooked.foodId)
                    found = true;
            }

            if (!found) _selectedCooked = items[items.Count - 1];
            UpdateCookedDetails(_selectedCooked);
        }

        private void CreateRow(string label, UnityEngine.Events.UnityAction onClick)
        {
            if (listContent == null)
                return;

            GameObject rowGo = new GameObject("CookRow");
            rowGo.transform.SetParent(listContent, false);

            RectTransform rect = rowGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, 68f);

            LayoutElement le = rowGo.AddComponent<LayoutElement>();
            le.preferredHeight = 68f;
            le.minHeight = 68f;

            Image bg = rowGo.AddComponent<Image>();
            bg.color = _showingCookedTab
                ? new Color(0.28f, 0.21f, 0.14f, 0.88f)
                : new Color(0.16f, 0.24f, 0.32f, 0.86f);

            Button btn = rowGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);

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
            txt.text = label;
            txt.raycastTarget = false;

            _spawnedRows.Add(rowGo);
        }

        private void UpdateRawDetails(FishInventoryItem item)
        {
            if (eatButton != null) eatButton.gameObject.SetActive(false);

            if (item == null)
            {
                if (detailNameText != null) detailNameText.text = "No Raw Fish";
                if (detailRarityText != null) detailRarityText.text = "Catch and keep fish to cook.";
                if (detailWeightText != null) detailWeightText.text = string.Empty;
                if (detailInfoText != null) detailInfoText.text = string.Empty;
                if (cookButton != null) { cookButton.gameObject.SetActive(true); cookButton.interactable = false; }
                return;
            }

            CookableFishData cfg = cookingManager.FindCookableConfig(item.speciesName);
            if (detailNameText != null) detailNameText.text = item.speciesName;
            if (detailRarityText != null) detailRarityText.text = $"Rarity: {item.rarity}";
            if (detailWeightText != null) detailWeightText.text = $"Weight: {item.weightKg:0.00} kg";
            if (detailInfoText != null)
            {
                detailInfoText.text = cfg != null
                    ? $"Cooks into: {cfg.CookedDisplayName}\nCook Time: {cfg.CookDurationSeconds:0.0}s\nStamina Value: +{cfg.StaminaRestoreAmount:0}"
                    : "Not cookable.";
            }

            if (cookButton != null)
            {
                cookButton.gameObject.SetActive(true);
                cookButton.interactable = cfg != null && !cookingManager.IsCooking;
            }
        }

        private void UpdateCookedDetails(CookedFoodItem item)
        {
            if (cookButton != null) cookButton.gameObject.SetActive(false);

            if (item == null)
            {
                if (detailNameText != null) detailNameText.text = "No Cooked Food";
                if (detailRarityText != null) detailRarityText.text = "Cook raw fish to make meals.";
                if (detailWeightText != null) detailWeightText.text = string.Empty;
                if (detailInfoText != null) detailInfoText.text = string.Empty;
                if (eatButton != null) { eatButton.gameObject.SetActive(true); eatButton.interactable = false; }
                return;
            }

            if (detailNameText != null) detailNameText.text = item.cookedName;
            if (detailRarityText != null) detailRarityText.text = $"Rarity: {item.rarity}";
            if (detailWeightText != null) detailWeightText.text = $"Weight: {item.weightKg:0.00} kg";
            if (detailInfoText != null) detailInfoText.text = $"Restores: +{item.staminaRestoreAmount:0} Stamina\n(Ready for future stamina)";

            if (eatButton != null)
            {
                eatButton.gameObject.SetActive(true);
                eatButton.interactable = true;
            }
        }

        private void HandleCookClicked()
        {
            if (_selectedRaw == null || cookingManager == null)
                return;

            if (cookingManager.TryStartCooking(_selectedRaw.catchId, out string msg))
            {
                if (cookButton != null) cookButton.interactable = false;
                if (progressRoot != null) progressRoot.SetActive(true);
            }
            ShowStatus(msg);
        }

        private void HandleEatClicked()
        {
            if (_selectedCooked == null || cookingManager == null)
                return;

            cookingManager.TryEatFood(_selectedCooked.foodId, out string msg);
            ShowStatus(msg);
            RefreshUI();
        }

        private void UpdateProgress(float normalized)
        {
            if (progressRoot != null)
                progressRoot.SetActive(normalized > 0f);

            if (progressFill != null)
                progressFill.fillAmount = Mathf.Clamp01(normalized);
        }

        private void HandleCookingCompleted(CookedFoodItem cooked)
        {
            if (progressRoot != null) progressRoot.SetActive(false);
            ShowStatus($"Cooked {cooked.cookedName}! Check Cooked Food tab.");
            RefreshUI();
        }

        private void HandleCookingCancelled(string reason)
        {
            if (progressRoot != null) progressRoot.SetActive(false);
            ShowStatus(reason);
            RefreshUI();
        }

        private void ShowStatus(string message)
        {
            if (statusText == null)
                return;

            if (_statusRoutine != null) StopCoroutine(_statusRoutine);
            statusText.text = message;
            _statusRoutine = StartCoroutine(ClearStatusAfterDelay(2.6f));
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
