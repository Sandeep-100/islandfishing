using UnityEngine;

namespace IslandFishing.Player
{
    /// <summary>
    /// Stores articulated bone/joint and equipment attachment references on the stylized player character.
    /// </summary>
    public class PlayerCharacterReferences : MonoBehaviour
    {
        [Header("Body Hierarchy")]
        public Transform visualRoot;
        public Transform hips;
        public Transform torso;
        public Transform head;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;

        [Header("Equipment Attachment Points")]
        public Transform rightHandAnchor;
        public Transform leftHandAnchor;
        public Transform backAnchor;
        public Transform hatAnchor;
    }
}
