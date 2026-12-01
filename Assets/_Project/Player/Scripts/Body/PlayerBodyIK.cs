using UnityEngine;

namespace Showrunner.Player
{
    [RequireComponent(typeof(Animator))]
    public class PlayerBodyIK : MonoBehaviour
    {
        public PlayerBodyAnimator Owner;
        Animator anim;

        void Awake() => anim = GetComponent<Animator>();

        void OnAnimatorIK(int layerIndex)
        {
            if (Owner != null) Owner.ApplyIK(anim);
        }
    }
}
