using System.Collections.Generic;
using UnityEngine;
using Dota.Core;

namespace Dota.Adapters
{
    // ТЕЛО. Вход: позиция из физики + кто в триггере агро. Выход: скорость и поворот.
    // Ни одного игрового решения. id проставляет фабрика при спавне.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class UnitBody : MonoBehaviour, IBody
    {
        [SerializeField] private float turnSpeed = 10f;

        private Rigidbody rb;
        private int id;
        private readonly HashSet<int> sensed = new HashSet<int>();
        private readonly List<int> sensedView = new List<int>();

        public int Id => id;
        public void SetId(int value) => id = value;

        public Vector3 Position => rb.position;

        public IReadOnlyList<int> Sensed
        {
            get
            {
                sensedView.Clear();
                sensedView.AddRange(sensed);
                return sensedView;
            }
        }

        public void Apply(Vector3 velocity, float yaw)
        {
            Vector3 v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(velocity.x, v.y, velocity.z);

            Quaternion target = Quaternion.Euler(0f, yaw, 0f);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        // Триггер-коллайдер радиусом с агро наполняет сенсор. Это тоже ВХОД от физики.
        private void OnTriggerEnter(Collider other)
        {
            UnitBody body = other.GetComponentInParent<UnitBody>();
            if (body != null && body != this)
                sensed.Add(body.Id);
        }

        private void OnTriggerExit(Collider other)
        {
            UnitBody body = other.GetComponentInParent<UnitBody>();
            if (body != null)
                sensed.Remove(body.Id);
        }
    }
}
