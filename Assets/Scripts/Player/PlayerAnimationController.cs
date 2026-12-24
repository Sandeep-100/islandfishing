using IslandFishing.Fishing;
using UnityEngine;

namespace IslandFishing.Player
{
    /// <summary>
    /// Updates Animator parameters and drives smooth procedural articulated joint animations
    /// for idle breathing, walk, run, jump/fall/land, and all fishing states.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerAnimationController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerCharacterReferences refs;
        [SerializeField] private FishingController fishingController;

        [Header("Animation Tuning")]
        [SerializeField] private float blendSpeed = 12f;
        [SerializeField] private float walkStrideSpeed = 7.5f;
        [SerializeField] private float runStrideSpeed = 11.5f;

        private PlayerMovement _movement;
        private float _smoothedSpeed;
        private float _stridePhase;
        private float _idlePhase;
        private float _landSquash;
        private bool _wasGrounded = true;

        private Vector3 _hipsBaseLocalPos;
        private Quaternion _torsoBaseRot;
        private Quaternion _headBaseRot;
        private Quaternion _lArmBaseRot;
        private Quaternion _rArmBaseRot;
        private Quaternion _lLegBaseRot;
        private Quaternion _rLegBaseRot;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int IsFishingHash = Animator.StringToHash("IsFishing");
        private static readonly int IsBitingHash = Animator.StringToHash("IsBiting");
        private static readonly int IsReelingHash = Animator.StringToHash("IsReeling");

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            if (refs == null) refs = GetComponent<PlayerCharacterReferences>();
            if (fishingController == null) fishingController = GetComponent<FishingController>();
            CacheBasePose();
        }

        private void CacheBasePose()
        {
            if (refs == null) return;
            if (refs.hips != null) _hipsBaseLocalPos = refs.hips.localPosition;
            if (refs.torso != null) _torsoBaseRot = refs.torso.localRotation;
            if (refs.head != null) _headBaseRot = refs.head.localRotation;
            if (refs.leftArm != null) _lArmBaseRot = refs.leftArm.localRotation;
            if (refs.rightArm != null) _rArmBaseRot = refs.rightArm.localRotation;
            if (refs.leftLeg != null) _lLegBaseRot = refs.leftLeg.localRotation;
            if (refs.rightLeg != null) _rLegBaseRot = refs.rightLeg.localRotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float speed = _movement.HorizontalSpeed;
            bool grounded = _movement.IsGrounded;
            float vSpeed = _movement.VerticalSpeed;

            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, speed, 1f - Mathf.Exp(-blendSpeed * dt));

            if (!_wasGrounded && grounded)
            {
                _landSquash = 1f;
            }
            _wasGrounded = grounded;
            _landSquash = Mathf.MoveTowards(_landSquash, 0f, dt * 4.5f);

            bool isFishing = fishingController != null && fishingController.IsInFishingMode;
            bool isWaiting = fishingController != null && fishingController.IsWaitingForBite;
            bool isBiting = fishingController != null && fishingController.IsBiteActive;
            bool isReeling = fishingController != null && fishingController.IsReeling;
            bool isCatch = fishingController != null && fishingController.IsCatchDecision;

            // Update Animator Controller parameters cleanly (when assigned)
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat(SpeedHash, _smoothedSpeed);
                animator.SetBool(IsGroundedHash, grounded);
                animator.SetFloat(VerticalSpeedHash, vSpeed);
                animator.SetBool(IsFishingHash, isFishing);
                animator.SetBool(IsBitingHash, isBiting);
                animator.SetBool(IsReelingHash, isReeling);
            }

            if (refs == null) return;

            _idlePhase += dt * 2.1f;

            // Compute target joint offsets smoothly
            float hipBob = Mathf.Sin(_idlePhase) * 0.015f - _landSquash * 0.08f;
            float torsoPitch = Mathf.Sin(_idlePhase) * 1.4f;
            float headPitch = -Mathf.Sin(_idlePhase) * 1.2f;
            float lArmX = 0f, rArmX = 0f, lLegX = 0f, rLegX = 0f;

            if (isFishing)
            {
                // Fishing pose library
                rArmX = -38f; // Holding rod forward
                lArmX = -18f;
                if (isWaiting)
                {
                    rArmX += Mathf.Sin(_idlePhase * 1.1f) * 3f;
                    torsoPitch = 3f;
                }
                else if (isBiting)
                {
                    rArmX = -50f + Mathf.Sin(Time.time * 18f) * 8f;
                    torsoPitch = 8f + Mathf.Sin(Time.time * 16f) * 3f;
                }
                else if (isReeling)
                {
                    rArmX = -58f + Mathf.Sin(Time.time * 14f) * 12f;
                    lArmX = -46f + Mathf.Cos(Time.time * 14f) * 16f;
                    torsoPitch = -5f;
                }
                else if (isCatch)
                {
                    rArmX = -82f;
                    lArmX = -65f;
                    torsoPitch = -6f;
                    hipBob = 0.04f;
                }
            }
            else if (!grounded)
            {
                // Jump / fall pose
                float rise = Mathf.Clamp(vSpeed / 7f, -1f, 1f);
                lArmX = -45f * (0.6f + 0.4f * rise);
                rArmX = -45f * (0.6f + 0.4f * rise);
                lLegX = -22f;
                rLegX = 18f;
                torsoPitch = rise > 0 ? -6f : 10f;
            }
            else if (_smoothedSpeed > 0.25f)
            {
                // Walk / Run cycle
                float runT = Mathf.Clamp01((_smoothedSpeed - 4.0f) / 3.5f);
                float freq = Mathf.Lerp(walkStrideSpeed, runStrideSpeed, runT);
                _stridePhase += dt * freq;

                float swing = Mathf.Lerp(26f, 44f, runT) * Mathf.Clamp01(_smoothedSpeed / 2.2f);
                float s = Mathf.Sin(_stridePhase);
                lLegX = s * swing;
                rLegX = -s * swing;
                lArmX = -s * swing * 0.78f;
                rArmX = s * swing * 0.78f;
                hipBob = Mathf.Abs(Mathf.Cos(_stridePhase)) * Mathf.Lerp(0.04f, 0.08f, runT) - _landSquash * 0.08f;
                torsoPitch = Mathf.Lerp(3f, 11f, runT);
            }

            float lerpT = 1f - Mathf.Exp(-blendSpeed * dt);

            if (refs.hips != null)
            {
                refs.hips.localPosition = Vector3.Lerp(refs.hips.localPosition, _hipsBaseLocalPos + Vector3.up * hipBob, lerpT);
            }
            if (refs.torso != null)
            {
                refs.torso.localRotation = Quaternion.Slerp(refs.torso.localRotation, _torsoBaseRot * Quaternion.Euler(torsoPitch, 0f, 0f), lerpT);
            }
            if (refs.head != null)
            {
                refs.head.localRotation = Quaternion.Slerp(refs.head.localRotation, _headBaseRot * Quaternion.Euler(headPitch, 0f, 0f), lerpT);
            }
            if (refs.leftArm != null)
            {
                refs.leftArm.localRotation = Quaternion.Slerp(refs.leftArm.localRotation, _lArmBaseRot * Quaternion.Euler(lArmX, 0f, 0f), lerpT);
            }
            if (refs.rightArm != null)
            {
                refs.rightArm.localRotation = Quaternion.Slerp(refs.rightArm.localRotation, _rArmBaseRot * Quaternion.Euler(rArmX, 0f, 0f), lerpT);
            }
            if (refs.leftLeg != null)
            {
                refs.leftLeg.localRotation = Quaternion.Slerp(refs.leftLeg.localRotation, _lLegBaseRot * Quaternion.Euler(lLegX, 0f, 0f), lerpT);
            }
            if (refs.rightLeg != null)
            {
                refs.rightLeg.localRotation = Quaternion.Slerp(refs.rightLeg.localRotation, _rLegBaseRot * Quaternion.Euler(rLegX, 0f, 0f), lerpT);
            }
        }
    }
}
