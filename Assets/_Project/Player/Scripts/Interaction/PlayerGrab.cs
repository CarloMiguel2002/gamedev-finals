using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Showrunner.Player
{
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerGrab : MonoBehaviour
    {
        [SerializeField] float pickupRange = 3.5f;
        [SerializeField] float maxMass = 25f;
        [SerializeField] LayerMask grabLayers = ~0;

        [SerializeField] Vector3 heldPosition = new Vector3(0.35f, -0.15f, 0.7f);
        [SerializeField] float holdStiffness = 25f;
        [SerializeField] float rotationStiffness = 15f;
        [SerializeField] float maxFollowSpeed = 25f;
        [SerializeField] float dropDistance = 2.5f;

        [SerializeField] float throwPower = 48f;
        [SerializeField] float aimDistance = 100f;
        [SerializeField] float fullSpeedMass = 5f;
        [SerializeField, Range(0f, 1f)] float minThrowSpeedFraction = 0.3f;
        [SerializeField] float throwSpin = 12f;
        [SerializeField, Range(0f, 1f)] float throwSpinRandomness = 0.3f;
        [SerializeField] bool inheritPlayerVelocity = true;

        [SerializeField] bool showCrosshair = true;
        [SerializeField] bool showPrompts = true;

        public Rigidbody HeldObject => held;
        public bool IsHolding => held != null;
        public event Action<Rigidbody> PickedUp;
        public event Action<Rigidbody> Thrown;
        public event Action<Rigidbody> Dropped;

        PlayerMovement movement;
        CharacterController controller;
        PlayerInput playerInput;
        InputAction interactAction, throwAction;
        Transform cameraTransform;

        Rigidbody held;
        Collider[] heldColliders;
        float heldSize;
        float heldYawOffset;
        HeldPose heldPose;
        bool heldUsedGravity;
        RigidbodyInterpolation heldInterpolation;
        Rigidbody lookTarget;

        GUIStyle promptStyle;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            playerInput = GetComponent<PlayerInput>();
        }

        void Start()
        {
            if (playerInput != null && playerInput.actions != null)
            {
                interactAction = playerInput.actions.FindAction("Interact", false);
                throwAction = playerInput.actions.FindAction("Throw", false);
            }

            if (interactAction == null || throwAction == null)
            {
                Debug.LogWarning("PlayerGrab: the PlayerInput's actions asset needs 'Interact' and 'Throw' " +
                                 "actions. Picking up is disabled.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            if (held != null) Release(throwIt: false);
        }

        void Update()
        {
            if (Camera.main != null) cameraTransform = Camera.main.transform;
            if (cameraTransform == null) return;

            if (held != null && !held.gameObject.activeInHierarchy) Release(throwIt: false);

            lookTarget = held == null ? FindGrabbable() : null;

            if (interactAction.WasPressedThisFrame())
            {
                if (held != null) Release(throwIt: false);
                else if (lookTarget != null) PickUp(lookTarget);
            }
            else if (held != null && throwAction.WasPressedThisFrame())
            {
                Release(throwIt: true);
            }
        }

        void FixedUpdate()
        {
            if (held == null || cameraTransform == null) return;

            Vector3 offset = heldPosition + Vector3.forward * heldSize;
            Vector3 holdPoint = cameraTransform.TransformPoint(offset);
            Vector3 toHoldPoint = holdPoint - held.worldCenterOfMass;

            if (toHoldPoint.magnitude > dropDistance)
            {
                Release(throwIt: false);
                return;
            }

            Vector3 velocity = Vector3.ClampMagnitude(toHoldPoint * holdStiffness, maxFollowSpeed);
            held.linearVelocity = velocity + movement.Velocity;

            Quaternion targetRotation = heldPose != null
                ? Quaternion.Euler(0f, CameraYaw(), 0f) * heldPose.Rotation
                : Quaternion.Euler(0f, CameraYaw() + heldYawOffset, 0f);
            Quaternion delta = targetRotation * Quaternion.Inverse(held.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            held.angularVelocity = Mathf.Abs(angle) > 0.01f && !float.IsNaN(axis.x)
                ? axis * (angle * Mathf.Deg2Rad * rotationStiffness)
                : Vector3.zero;
        }

        float CameraYaw() => cameraTransform != null ? cameraTransform.eulerAngles.y : transform.eulerAngles.y;

        Rigidbody FindGrabbable()
        {
            if (!Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, pickupRange,
                                 grabLayers, QueryTriggerInteraction.Ignore))
                return null;

            Rigidbody body = hit.rigidbody;
            if (body == null || body.isKinematic || body.mass > maxMass) return null;
            if (body.transform.IsChildOf(transform)) return null;
            return body;
        }

        void PickUp(Rigidbody body)
        {
            held = body;
            heldColliders = body.GetComponentsInChildren<Collider>();
            foreach (Collider c in heldColliders) Physics.IgnoreCollision(c, controller, true);

            heldSize = 0f;
            if (heldColliders.Length > 0)
            {
                Bounds bounds = heldColliders[0].bounds;
                for (int i = 1; i < heldColliders.Length; i++) bounds.Encapsulate(heldColliders[i].bounds);
                heldSize = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
            }
            heldYawOffset = Mathf.DeltaAngle(CameraYaw(), body.rotation.eulerAngles.y);
            heldPose = body.GetComponent<HeldPose>();

            heldUsedGravity = body.useGravity;
            heldInterpolation = body.interpolation;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            if (body.collisionDetectionMode == CollisionDetectionMode.Discrete)
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            PickedUp?.Invoke(body);
        }

        void Release(bool throwIt)
        {
            Rigidbody body = held;
            Collider[] colliders = heldColliders;
            held = null;
            heldColliders = null;
            if (body == null) return;

            body.useGravity = heldUsedGravity;
            body.interpolation = heldInterpolation;

            Vector3 baseVelocity = inheritPlayerVelocity ? movement.Velocity : Vector3.zero;
            if (throwIt && cameraTransform != null)
            {
                float massFactor = Mathf.Clamp(fullSpeedMass / Mathf.Max(body.mass, 0.01f), minThrowSpeedFraction, 1f);
                body.linearVelocity = baseVelocity + AimDirection(body, colliders) * (throwPower * massFactor);

                if (throwSpin > 0f)
                {
                    Vector3 axis = (cameraTransform.right + UnityEngine.Random.insideUnitSphere * throwSpinRandomness).normalized;
                    float spin = throwSpin * massFactor;
                    body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, spin * 1.5f);
                    body.angularVelocity = axis * spin;
                }
                Thrown?.Invoke(body);
            }
            else
            {
                body.linearVelocity = baseVelocity;
                Dropped?.Invoke(body);
            }

            if (isActiveAndEnabled) StartCoroutine(RestoreCollisionAfterDelay(colliders, 0.3f));
            else RestoreCollision(colliders);
        }

        Vector3 AimDirection(Rigidbody body, Collider[] bodyColliders)
        {
            Vector3 aimPoint = cameraTransform.position + cameraTransform.forward * aimDistance;
            RaycastHit[] hits = Physics.RaycastAll(cameraTransform.position, cameraTransform.forward, aimDistance,
                                                   ~0, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == controller || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.rigidbody == body) continue;
                if (hit.distance < closest)
                {
                    closest = hit.distance;
                    aimPoint = hit.point;
                }
            }

            Vector3 direction = aimPoint - body.worldCenterOfMass;
            return direction.sqrMagnitude > 0.25f ? direction.normalized : cameraTransform.forward;
        }

        IEnumerator RestoreCollisionAfterDelay(Collider[] colliders, float delay)
        {
            yield return new WaitForSeconds(delay);
            RestoreCollision(colliders);
        }

        void RestoreCollision(Collider[] colliders)
        {
            if (colliders == null || controller == null) return;
            foreach (Collider c in colliders)
                if (c != null) Physics.IgnoreCollision(c, controller, false);
        }

        void OnGUI()
        {
            if (!showCrosshair && !showPrompts) return;
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;

            if (showCrosshair)
            {
                Color old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, held != null || lookTarget != null ? 0.95f : 0.5f);
                GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), Texture2D.whiteTexture);
                GUI.color = old;
            }

            if (!showPrompts) return;
            string text = null;
            if (held != null) text = $"[{KeyName(throwAction)}] Throw     [{KeyName(interactAction)}] Drop";
            else if (lookTarget != null) text = $"[{KeyName(interactAction)}] Pick up";
            if (text == null) return;

            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 18,
                    fontStyle = FontStyle.Bold
                };
            }

            var rect = new Rect(cx - 200f, cy + 24f, 400f, 30f);
            promptStyle.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, promptStyle);
            promptStyle.normal.textColor = Color.white;
            GUI.Label(rect, text, promptStyle);
        }

        string KeyName(InputAction action)
        {
            if (action == null) return "?";
            string scheme = playerInput != null ? playerInput.currentControlScheme : null;
            string name = string.IsNullOrEmpty(scheme)
                ? action.GetBindingDisplayString()
                : action.GetBindingDisplayString(InputBinding.MaskByGroup(scheme));
            return string.IsNullOrEmpty(name) ? action.GetBindingDisplayString() : name;
        }
    }
}
