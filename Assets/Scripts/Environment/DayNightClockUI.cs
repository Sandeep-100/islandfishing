using UnityEngine;
using UnityEngine.UI;

namespace IslandFishing.Environment
{
    /// <summary>
    /// Displays a small, unobtrusive in-game clock and day/night phase indicator.
    /// </summary>
    public class DayNightClockUI : MonoBehaviour
    {
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private Text timeText;
        [SerializeField] private Image phaseDotImage;

        [Header("Phase Colors")]
        [SerializeField] private Color dayColor = new Color(1.0f, 0.85f, 0.30f, 1f);
        [SerializeField] private Color twilightColor = new Color(0.98f, 0.56f, 0.30f, 1f);
        [SerializeField] private Color nightColor = new Color(0.62f, 0.78f, 1.0f, 1f);

        private void OnEnable()
        {
            if (dayNightCycle != null)
            {
                dayNightCycle.OnTimeUpdated += UpdateClock;
                UpdateClock(dayNightCycle.CurrentHour, dayNightCycle.CurrentPhase);
            }
        }

        private void OnDisable()
        {
            if (dayNightCycle != null)
            {
                dayNightCycle.OnTimeUpdated -= UpdateClock;
            }
        }

        private void UpdateClock(float hour, TimePhase phase)
        {
            if (timeText != null)
            {
                int h24 = Mathf.FloorToInt(hour) % 24;
                int mins = Mathf.FloorToInt((hour - Mathf.Floor(hour)) * 60f) % 60;
                string suffix = h24 >= 12 ? "PM" : "AM";
                int h12 = h24 % 12;
                if (h12 == 0) h12 = 12;
                timeText.text = $"{h12:00}:{mins:00} {suffix}";
            }

            if (phaseDotImage != null)
            {
                switch (phase)
                {
                    case TimePhase.Day:
                        phaseDotImage.color = dayColor;
                        break;
                    case TimePhase.Dawn:
                    case TimePhase.Sunset:
                        phaseDotImage.color = twilightColor;
                        break;
                    default:
                        phaseDotImage.color = nightColor;
                        break;
                }
            }
        }
    }
}
