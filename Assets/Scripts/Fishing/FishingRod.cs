using UnityEngine;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Controls the stylized fishing rod visuals, fishing line renderer, and bobber state.
    /// </summary>
    public class FishingRod : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject rodVisualRoot;
        [SerializeField] private Transform lineOrigin;
        [SerializeField] private LineRenderer fishingLine;
        [SerializeField] private Transform bobberTransform;

        [Header("Bobber Motion")]
        [SerializeField] private float idleBobAmplitude = 0.04f;
        [SerializeField] private float idleBobSpeed = 2.2f;
        [SerializeField] private float biteBobAmplitude = 0.16f;
        [SerializeField] private float biteBobSpeed = 14f;

        private bool _lineActive;
        private bool _biteActive;
        private Vector3 _castTargetWorld;

        private void Awake()
        {
            SetVisible(false);
            HideLine();
        }

        private void LateUpdate()
        {
            if (!_lineActive)
                return;

            float amp = _biteActive ? biteBobAmplitude : idleBobAmplitude;
            float speed = _biteActive ? biteBobSpeed : idleBobSpeed;
            float bobOffset = Mathf.Sin(Time.time * speed) * amp - (_biteActive ? 0.08f : 0f);
            Vector3 bobberPos = _castTargetWorld + Vector3.up * bobOffset;

            if (bobberTransform != null)
            {
                bobberTransform.position = bobberPos;
            }

            if (fishingLine != null && lineOrigin != null)
            {
                fishingLine.SetPosition(0, lineOrigin.position);
                fishingLine.SetPosition(1, bobberPos);
            }
        }

        public void SetVisible(bool visible)
        {
            if (rodVisualRoot != null)
            {
                rodVisualRoot.SetActive(visible);
            }

            if (!visible)
            {
                HideLine();
            }
        }

        public void ShowLine(Vector3 targetWorldPoint)
        {
            _castTargetWorld = targetWorldPoint;
            _lineActive = true;
            _biteActive = false;

            if (bobberTransform != null)
            {
                bobberTransform.gameObject.SetActive(true);
                bobberTransform.position = targetWorldPoint;
            }

            if (fishingLine != null)
            {
                fishingLine.positionCount = 2;
                fishingLine.enabled = true;
                if (lineOrigin != null)
                {
                    fishingLine.SetPosition(0, lineOrigin.position);
                    fishingLine.SetPosition(1, targetWorldPoint);
                }
            }
        }

        public void SetBobberBiteActive(bool biting)
        {
            _biteActive = biting;
        }

        public void HideLine()
        {
            _lineActive = false;
            _biteActive = false;

            if (fishingLine != null)
            {
                fishingLine.enabled = false;
            }

            if (bobberTransform != null)
            {
                bobberTransform.gameObject.SetActive(false);
            }
        }
    }
}
