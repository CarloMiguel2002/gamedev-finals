using UnityEngine;

namespace Showrunner.Player
{
    public class HeldPose : MonoBehaviour
    {
        [SerializeField] Vector3 heldRotation = new Vector3(160f, 0f, 15f);

        public Quaternion Rotation => Quaternion.Euler(heldRotation);

        public void SetRotation(Vector3 eulerDegrees) => heldRotation = eulerDegrees;
    }
}
