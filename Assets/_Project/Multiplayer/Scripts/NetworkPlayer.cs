using System.Collections.Generic;
using Showrunner.Player;
using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Showrunner.Multiplayer
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkObject))]
    public class NetworkPlayer : NetworkBehaviour
    {
        public static NetworkPlayer LocalPlayer { get; private set; }

        /// <summary>Every spawned player (local and remote). Used for race placement.</summary>
        public static readonly List<NetworkPlayer> All = new List<NetworkPlayer>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        [SerializeField] string localPlayerTag = "Player";

        // ---- Race progress, written by the owner and readable by everyone (see Showrunner.UI.RaceStandings).
        readonly NetworkVariable<int> raceCheckpoint = new NetworkVariable<int>(-1,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<float> raceDistance = new NetworkVariable<float>(0f,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<float> raceFinishTime = new NetworkVariable<float>(-1f,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Furthest checkpoint index reached (-1 = none).</summary>
        public int RaceCheckpoint => raceCheckpoint.Value;
        /// <summary>Distance (m) to the next checkpoint.</summary>
        public float RaceDistance => raceDistance.Value;
        /// <summary>Finish time in seconds, or -1 if not finished.</summary>
        public float RaceFinishTime => raceFinishTime.Value;
        public bool RaceFinished => raceFinishTime.Value >= 0f;
        // ---- Player name, set by the owner on spawn from LocalName (entered in the Multiplayer menu).
        public const int MaxNameLength = 14; // fits FixedString32Bytes even with 2-byte characters

        /// <summary>Name the local player will use; set by the UI before hosting/joining.</summary>
        public static string LocalName { get; set; } = "";

        readonly NetworkVariable<Unity.Collections.FixedString32Bytes> playerName =
            new NetworkVariable<Unity.Collections.FixedString32Bytes>(default,
                NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public string DisplayName
        {
            get
            {
                string n = playerName.Value.ToString();
                return string.IsNullOrWhiteSpace(n) ? $"PLAYER {OwnerClientId + 1}" : n;
            }
        }

        public static string SanitizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string n = raw.Trim().ToUpperInvariant();
            return n.Length > MaxNameLength ? n.Substring(0, MaxNameLength) : n;
        }

        /// <summary>Owner only: publish this player's race progress to everyone.</summary>
        public void PublishRaceProgress(int checkpoint, float distance, float finishTime)
        {
            if (!IsSpawned || !IsOwner) return;
            if (raceCheckpoint.Value != checkpoint) raceCheckpoint.Value = checkpoint;
            if (Mathf.Abs(raceDistance.Value - distance) > 0.25f) raceDistance.Value = distance;
            if (!Mathf.Approximately(raceFinishTime.Value, finishTime)) raceFinishTime.Value = finishTime;
        }

        PlayerMovement movement;
        CharacterController characterController;
        PlayerInputState inputs;
        PlayerBodyAnimator bodyAnimator;
        readonly List<Behaviour> ownerOnlyBehaviours = new List<Behaviour>();

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            characterController = GetComponent<CharacterController>();
            inputs = GetComponent<PlayerInputState>();
            bodyAnimator = GetComponent<PlayerBodyAnimator>();

            CollectOwnerOnlyBehaviour<PlayerMovement>();
            CollectOwnerOnlyBehaviour<PlayerLook>();
            CollectOwnerOnlyBehaviour<PlayerCamera>();
            CollectOwnerOnlyBehaviour<PlayerSpeedFov>();
            CollectOwnerOnlyBehaviour<PlayerArms>();
            CollectOwnerOnlyBehaviour<PlayerInputState>();
            CollectOwnerOnlyBehaviour<PlayerInput>();
        }

        void CollectOwnerOnlyBehaviour<T>() where T : Behaviour
        {
            var component = GetComponent<T>();
            if (component != null) ownerOnlyBehaviours.Add(component);
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            if (!All.Contains(this)) All.Add(this);

            if (IsOwner)
            {
                LocalPlayer = this;
                string localName = SanitizeName(LocalName);
                if (localName.Length > 0)
                {
                    try { playerName.Value = new Unity.Collections.FixedString32Bytes(localName); }
                    catch (System.Exception) { /* too many bytes (e.g. emoji): keep default "PLAYER N" */ }
                }
                gameObject.tag = localPlayerTag;
                SetOwnerComponentsEnabled(true);
                if (bodyAnimator != null) bodyAnimator.SetRemoteProxy(false);

                MoveToSpawn();
                BindSceneCamera();
                SetInputFocus(!MultiplayerSessionUI.IsMenuOpen);
            }
            else
            {
                gameObject.tag = "Untagged";
                SetOwnerComponentsEnabled(false);
                if (bodyAnimator != null) bodyAnimator.SetRemoteProxy(true);
            }
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            if (LocalPlayer == this) LocalPlayer = null;
            base.OnNetworkDespawn();
        }

        public void SetInputFocus(bool gameplayActive)
        {
            if (!IsOwner) return;
            if (inputs != null)
            {
                inputs.cursorLocked = gameplayActive;
                inputs.cursorInputForLook = gameplayActive;
                inputs.GameplayInputEnabled = gameplayActive;
            }

            Cursor.lockState = gameplayActive ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !gameplayActive;
        }

        public void TeleportLocal(Vector3 position, Quaternion rotation)
        {
            if (!IsOwner) return;

            if (movement != null)
            {
                movement.Teleport(position, rotation);
                return;
            }

            if (characterController != null) characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (characterController != null) characterController.enabled = true;
            Physics.SyncTransforms();
        }

        void SetOwnerComponentsEnabled(bool owner)
        {
            foreach (Behaviour b in ownerOnlyBehaviours)
                if (b != null) b.enabled = owner;

            if (characterController != null) characterController.enabled = owner;
        }

        void MoveToSpawn()
        {
            if (MultiplayerSpawnManager.TryGetSpawn(OwnerClientId, out Vector3 pos, out Quaternion rot))
            {
                TeleportLocal(pos, rot);
                return;
            }

            GameObject fallback = GameObject.Find("PlayerStart");
            if (fallback != null) TeleportLocal(fallback.transform.position, fallback.transform.rotation);
        }

        void BindSceneCamera()
        {
            var view = GetComponent<PlayerCamera>();
            if (view == null || view.CameraRoot == null) return;
            Transform followTarget = view.CameraRoot;

            var vcam = FindAnyObjectByType<CinemachineVirtualCameraBase>(FindObjectsInactive.Exclude);
            if (vcam != null)
            {
                vcam.Follow = followTarget;
                vcam.OnTargetObjectWarped(followTarget, followTarget.position - vcam.transform.position);
            }
        }
    }
}
