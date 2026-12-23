using System.Collections;
using System.Collections.Generic;
using IslandFishing.Collection;
using IslandFishing.Player;
using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Economy
{
    /// <summary>
    /// Mobile-friendly fish selling UI with live coin balance, individual catch selection,
    /// and a confirm/cancel dialog that prevents duplicate sales.
    /// </summary>
    public class FishSellingUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishSellingManager sellingManager;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private ShopInteraction shopInteraction;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject[] otherPanelsToClose;

        [Header("HUD Coin Balance")]
        [SerializeField] private Text hudCoinsText;
        [SerializeField] private Text shopCoinsText;
        [SerializeField] private Text statusText;

        [Header("Controls")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Button sellSelectedButton;

        [Header("Scroll List")]
        [SerializeField] private Transform listContent;
        [SerializeField] private Font uiFont;

        [Header("Selected Fish Details")]
        [SerializeField] private Text detailNameText;
        [SerializeField] private Text detailRarityText;
        [SerializeField] private Text detailWeightText;
        [SerializeField] private Text detailPriceText;

        [Header("Confirmation Dialog")]
        [SerializeField] private GameObject confirmDialogRoot;
        [SerializeField] private Text confirmMessageText;
        [SerializeField] private Button confirmSellButton;
        [SerializeField] private Button cancelSellButton;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private readonly List<GameObject> _spawnedRows = new List<GameObject>();
        private FishInventoryItem _selectedItem;
        private string _pendingCatchId;
        private Coroutine _statusRoutine;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
            if (sellSelectedButton != null) sellSelectedButton.onClick.AddListener(RequestSellConfirmation);
            if (confirmSellButton != null) confirmSellButton.onClick.AddListener(ConfirmSell);
            if (cancelSellButton != null) cancelSellButton.onClick.AddListener(CancelConfirmation);

            if (panelRoot != null) panelRoot.SetActive(false);
            if (confirmDialogRoot != null) confirmDialogRoot.SetActive(false);
            if (statusText != null) statusText.text = string.Empty;
        }

        private void OnEnable()
        {
            if (sellingManager != null)
            {
                if (sellingManager.Wallet != null)
                {
                    sellingManager.Wallet.OnBalanceChanged += UpdateBalanceDisplays;
                    UpdateBalanceDisplays(sellingManager.Wallet.Balance);
                }

                if (sellingManager.CollectionManager != null)
                {
                    sellingManager.CollectionManager.OnCollectionUpdated += RefreshIfOpen;
                }
            }
        }

        private void OnDisable()
        {
            if (sellingManager != null)
            {
                if (sellingManager.Wallet != null)
                    sellingManager.Wallet.OnBalanceChanged -= UpdateBalanceDisplays;

                if (sellingManager.CollectionManager != null)
                    sellingManager.CollectionManager.OnCollectionUpdated -= RefreshIfOpen;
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
            if (confirmDialogRoot != null) confirmDialogRoot.SetActive(false);
            if (playerMovement != null) playerMovement.SetMovementEnabled(false);

            _pendingCatchId = null;
            RefreshUI();
        }

        public void ClosePanel()
        {
            _pendingCatchId = null;
            if (confirmDialogRoot != null) confirmDialogRoot.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            if (playerMovement != null) playerMovement.SetMovementEnabled(true);
            if (shopInteraction != null) shopInteraction.NotifyShopClosed();
        }

        private void RefreshIfOpen()
        {
            if (IsOpen)
            {
                RefreshUI();
            }
        }

        private void UpdateBalanceDisplays(int balance)
        {
            string label = $"Coins: {balance}";
            if (hudCoinsText != null) hudCoinsText.text = label;
            if (shopCoinsText != null) shopCoinsText.text = label;
        }

        private void RefreshUI()
        {
            if (sellingManager == null || sellingManager.CollectionManager == null)
                return;

            if (sellingManager.Wallet != null)
            {
                UpdateBalanceDisplays(sellingManager.Wallet.Balance);
            }

            ClearRows();
            IReadOnlyList<FishInventoryItem> items = sellingManager.CollectionManager.Inventory.Items;

            if (items.Count == 0)
            {
                _selectedItem = null;
                UpdateDetailPanel(null);
                return;
            }

            bool foundSelected = false;
            for (int i = items.Count - 1; i >= 0; i--)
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
                _selectedItem = items[items.Count - 1];
            }

            UpdateDetailPanel(_selectedItem);
        }

        private void CreateRow(FishInventoryItem item)
        {
            if (listContent == null)
                return;

            int price = sellingManager.GetSellPrice(item);

            GameObject rowGo = new GameObject($"SellRow_{item.speciesName}_{item.catchId}");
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
            txt.fontSize = 23;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.text = $"{item.speciesName}  [{item.rarity}]  {item.weightKg:0.00} kg  —  {price} Coins";
            txt.raycastTarget = false;

            _spawnedRows.Add(rowGo);
        }

        private void UpdateDetailPanel(FishInventoryItem item)
        {
            if (item == null)
            {
                if (detailNameText != null) detailNameText.text = "No Fish to Sell";
                if (detailRarityText != null) detailRarityText.text = "Catch and keep fish first.";
                if (detailWeightText != null) detailWeightText.text = string.Empty;
                if (detailPriceText != null) detailPriceText.text = string.Empty;
                if (sellSelectedButton != null) sellSelectedButton.interactable = false;
                return;
            }

            int price = sellingManager.GetSellPrice(item);
            if (detailNameText != null) detailNameText.text = item.speciesName;
            if (detailRarityText != null) detailRarityText.text = $"Rarity: {item.rarity}";
            if (detailWeightText != null) detailWeightText.text = $"Weight: {item.weightKg:0.00} kg";
            if (detailPriceText != null) detailPriceText.text = $"Value: {price} Coins";
            if (sellSelectedButton != null) sellSelectedButton.interactable = true;
        }

        private void RequestSellConfirmation()
        {
            if (_selectedItem == null || sellingManager == null)
                return;

            _pendingCatchId = _selectedItem.catchId;
            int price = sellingManager.GetSellPrice(_selectedItem);

            if (confirmMessageText != null)
            {
                confirmMessageText.text = $"Sell {_selectedItem.speciesName} ({_selectedItem.weightKg:0.00} kg)\nfor {price} Coins?";
            }

            if (confirmSellButton != null) confirmSellButton.interactable = true;
            if (confirmDialogRoot != null) confirmDialogRoot.SetActive(true);
        }

        private void ConfirmSell()
        {
            if (string.IsNullOrEmpty(_pendingCatchId) || sellingManager == null)
            {
                CancelConfirmation();
                return;
            }

            // Disable confirm button immediately to prevent double-taps
            if (confirmSellButton != null) confirmSellButton.interactable = false;

            string idToSell = _pendingCatchId;
            _pendingCatchId = null;

            if (sellingManager.TrySellFish(idToSell, out int earned, out string fishName))
            {
                ShowStatus($"Sold {fishName} for +{earned} Coins!");
            }
            else
            {
                ShowStatus("Sale cancelled or already completed.");
            }

            if (confirmDialogRoot != null) confirmDialogRoot.SetActive(false);
            RefreshUI();
        }

        private void CancelConfirmation()
        {
            _pendingCatchId = null;
            if (confirmDialogRoot != null) confirmDialogRoot.SetActive(false);
            ShowStatus("Sale cancelled.");
        }

        private void ShowStatus(string message)
        {
            if (statusText == null)
                return;

            if (_statusRoutine != null)
                StopCoroutine(_statusRoutine);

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
                if (_spawnedRows[i] != null)
                    Destroy(_spawnedRows[i]);
            }
            _spawnedRows.Clear();
        }
    }
}
