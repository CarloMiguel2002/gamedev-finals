using System.Collections.Generic;
using UnityEngine;

namespace Showrunner.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    [DefaultExecutionOrder(-100)]
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] Vector3 travel = new Vector3(0f, 0f, 8f);
        [SerializeField] float speed = 2.5f;
        [SerializeField] float pauseTime = 1f;

        readonly List<CharacterController> riders = new List<CharacterController>();
        Vector3 startPosition;
        float progress;
        int direction = 1;
        float pauseTimer;

        public void Configure(Vector3 newTravel, float newSpeed, float newPause)
        {
            travel = newTravel;
            speed = newSpeed;
            pauseTime = newPause;
        }

        void Reset()
        {
            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        void Awake()
        {
            startPosition = transform.position;
            GetComponent<Rigidbody>().isKinematic = true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || travel.sqrMagnitude < 0.0001f) return;

            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                return;
            }

            progress += direction * speed * dt / travel.magnitude;
            if (progress >= 1f || progress <= 0f)
            {
                progress = Mathf.Clamp01(progress);
                direction = -direction;
                pauseTimer = pauseTime;
            }

            float eased = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 newPosition = startPosition + travel * eased;
            Vector3 delta = newPosition - transform.position;
            transform.position = newPosition;

            for (int i = riders.Count - 1; i >= 0; i--)
            {
                CharacterController rider = riders[i];
                if (rider == null) { riders.RemoveAt(i); continue; }
                if (rider.enabled) rider.Move(delta);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (other is CharacterController rider && !riders.Contains(rider)) riders.Add(rider);
        }

        void OnTriggerExit(Collider other)
        {
            if (other is CharacterController rider) riders.Remove(rider);
        }
    }
}
