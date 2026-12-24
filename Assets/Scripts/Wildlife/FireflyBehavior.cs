using UnityEngine;

namespace IslandFishing.Wildlife
{
    /// <summary>
    /// Atmospheric nighttime fireflies that drift gently and softly pulse in brightness.
    /// </summary>
    public class FireflyBehavior : WildlifeController
    {
        [SerializeField] private Renderer glowRenderer;
        [SerializeField] private float pulseSpeed = 2.6f;

        private float _phase;
        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public override void Initialize(Vector3 homePosition, Transform playerRef)
        {
            base.Initialize(homePosition, playerRef);
            _mpb = new MaterialPropertyBlock();
            _phase = Random.Range(0f, Mathf.PI * 2f);
            PickNextTarget();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _phase += dt;

            Vector3 delta = TargetPosition - transform.position;
            if (delta.magnitude < 0.35f)
            {
                PickNextTarget();
            }
            else
            {
                transform.position += delta.normalized * moveSpeed * dt;
                transform.position += Vector3.up * Mathf.Sin(_phase * 1.8f) * 0.12f * dt;
            }

            if (glowRenderer != null && _mpb != null)
            {
                float glow = Mathf.Lerp(0.25f, 1.0f, (Mathf.Sin(_phase * pulseSpeed) + 1f) * 0.5f);
                _mpb.SetColor(BaseColorId, new Color(0.95f, 0.92f, 0.36f, glow));
                glowRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void PickNextTarget()
        {
            Vector2 off = Random.insideUnitCircle * maxWanderRadius;
            TargetPosition = HomePosition + new Vector3(off.x, Random.Range(0.4f, 2.6f), off.y);
        }
    }
}
