using System.Collections.Generic;
using IslandFishing.Fishing;
using IslandFishing.Player;
using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Collection
{
    /// <summary>
    /// Mobile-friendly scrollable Fish Encyclopedia UI displaying discovered species,
    /// silhouettes/question marks for undiscovered species, and per-species catch records.
    /// </summary>
    public class FishEncyclopediaUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishCollectionManager collectionManager;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private GameObject otherPanelToClose;

        [Header("Top Bar")]
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text discoveryCounterText;

        [Header("Scroll List")]
        [SerializeField] private Transform listContent;
        [SerializeField] private Font uiFont;

        [Header("Species Detail Panel")]
        [SerializeField] private Image detailBadgeImage;
        [SerializeField] private Text detailNameText;
        [SerializeField] private Text detailStatusText;
        [SerializeField] private Text detailRarityText;
        [SerializeField] private Text detailStatsText;

        private readonly List<GameObject> _spawnedEntries = new List<GameObject>();
        private FishData _selectedSpecies;

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(OpenPanel);
            if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);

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

        private void RefreshUI()
        {
            if (collectionManager == null || collectionManager.AllSpecies == null)
                return;

            IReadOnlyList<FishData> allSpecies = collectionManager.AllSpecies;
            int discovered = collectionManager.GetDiscoveredSpeciesCount();

            if (discoveryCounterText != null)
            {
                discoveryCounterText.text = $"Discovered: {discovered} / {allSpecies.Count}";
            }

            ClearEntries();

            for (int i = 0; i < allSpecies.Count; i++)
            {
                FishData fish = allSpecies[i];
                if (fish == null)
                    continue;

                CreateEntry(fish);
                if (_selectedSpecies == null)
                {
                    _selectedSpecies = fish;
                }
            }

            UpdateDetailPanel(_selectedSpecies);
        }

        private void CreateEntry(FishData fish)
        {
            if (listContent == null)
                return;

            FishDiscoveryRecord rec = collectionManager.GetDiscoveryRecord(fish.FishName);
            bool discovered = rec != null && rec.isDiscovered;

            GameObject entryGo = new GameObject($"Entry_{fish.FishName}");
            entryGo.transform.SetParent(listContent, false);

            RectTransform rect = entryGo.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0f, 82f);

            LayoutElement le = entryGo.AddComponent<LayoutElement>();
            le.preferredHeight = 82f;
            le.minHeight = 82f;

            Image bg = entryGo.AddComponent<Image>();
            bg.color = discovered
                ? new Color(0.16f, 0.25f, 0.34f, 0.90f)
                : new Color(0.10f, 0.14f, 0.18f, 0.78f);

            Button btn = entryGo.AddComponent<Button>();
            btn.targetGraphic = bg;
            FishData captured = fish;
            btn.onClick.AddListener(() =>
            {
                _selectedSpecies = captured;
                UpdateDetailPanel(captured);
            });

            // Silhouette or Colored Badge
            GameObject badgeGo = new GameObject("Badge");
            badgeGo.transform.SetParent(entryGo.transform, false);
            RectTransform badgeRect = badgeGo.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.5f);
            badgeRect.anchorMax = new Vector2(0f, 0.5f);
            badgeRect.pivot = new Vector2(0f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(18f, 0f);
            badgeRect.sizeDelta = new Vector2(52f, 52f);

            Image badgeImg = badgeGo.AddComponent<Image>();
            badgeImg.color = discovered ? fish.PreviewTint : new Color(0.06f, 0.08f, 0.10f, 0.95f);
            badgeImg.raycastTarget = false;

            if (!discovered)
            {
                GameObject qGo = new GameObject("QuestionMark");
                qGo.transform.SetParent(badgeGo.transform, false);
                RectTransform qRect = qGo.AddComponent<RectTransform>();
                qRect.anchorMin = Vector2.zero;
                qRect.anchorMax = Vector2.one;
                qRect.offsetMin = Vector2.zero;
                qRect.offsetMax = Vector2.zero;
                Text qTxt = qGo.AddComponent<Text>();
                qTxt.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                qTxt.text = "?";
                qTxt.fontSize = 30;
                qTxt.fontStyle = FontStyle.Bold;
                qTxt.alignment = TextAnchor.MiddleCenter;
                qTxt.color = new Color(0.65f, 0.70f, 0.75f, 0.9f);
                qTxt.raycastTarget = false;
            }

            // Label
            GameObject txtGo = new GameObject("Label");
            txtGo.transform.SetParent(entryGo.transform, false);
            RectTransform txtRect = txtGo.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(88f, 8f);
            txtRect.offsetMax = new Vector2(-18f, -8f);

            Text txt = txtGo.AddComponent<Text>();
            txt.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 24;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.color = discovered ? Color.white : new Color(0.62f, 0.66f, 0.70f, 1f);
            txt.text = discovered
                ? $"{fish.FishName}  [{fish.Rarity}]  —  Caught: {rec.totalCaught}  |  Best: {rec.highestWeightKg:0.00} kg"
                : $"???  [{fish.Rarity}]  —  Undiscovered";
            txt.raycastTarget = false;

            _spawnedEntries.Add(entryGo);
        }

        private void UpdateDetailPanel(FishData fish)
        {
            if (fish == null)
            {
                if (detailNameText != null) detailNameText.text = "Select a Species";
                if (detailStatusText != null) detailStatusText.text = string.Empty;
                if (detailRarityText != null) detailRarityText.text = string.Empty;
                if (detailStatsText != null) detailStatsText.text = string.Empty;
                return;
            }

            FishDiscoveryRecord rec = collectionManager.GetDiscoveryRecord(fish.FishName);
            bool discovered = rec != null && rec.isDiscovered;

            if (detailBadgeImage != null)
            {
                detailBadgeImage.color = discovered ? fish.PreviewTint : new Color(0.06f, 0.08f, 0.10f, 0.95f);
            }

            if (detailNameText != null)
            {
                detailNameText.text = discovered ? fish.FishName : "???";
            }

            if (detailStatusText != null)
            {
                detailStatusText.text = discovered ? "DISCOVERED" : "UNDISCOVERED";
                detailStatusText.color = discovered
                    ? new Color(0.42f, 0.88f, 0.58f, 1f)
                    : new Color(0.70f, 0.72f, 0.76f, 1f);
            }

            if (detailRarityText != null)
            {
                detailRarityText.text = $"Rarity: {fish.Rarity}";
            }

            if (detailStatsText != null)
            {
                detailStatsText.text = discovered
                    ? $"Total Caught: {rec.totalCaught}\nHighest Weight: {rec.highestWeightKg:0.00} kg\nWeight Range: {fish.MinWeightKg:0.00} - {fish.MaxWeightKg:0.00} kg"
                    : "Catch this fish in the island's waters to record its details.";
            }
        }

        private void ClearEntries()
        {
            for (int i = 0; i < _spawnedEntries.Count; i++)
            {
                if (_spawnedEntries[i] != null)
                {
                    Destroy(_spawnedEntries[i]);
                }
            }
            _spawnedEntries.Clear();
        }
    }
}
