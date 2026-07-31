using UnityEngine;
using Dota.Core;

namespace Dota.Adapters
{
    // ТЕЛО. Вход: позиция из физики. Выход: скорость и поворот. Ни одного игрового решения.
    // id проставляет фабрика при спавне.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class UnitBody : MonoBehaviour, IBody
    {
        [SerializeField] private float turnSpeed = 10f;

        private Rigidbody rb;
        private Rigidbody Rb => rb != null ? rb : (rb = GetComponent<Rigidbody>());

        public Vector3 Position => Rb.position;

        public void Apply(Vector3 velocity, float yaw)
        {
            Vector3 v = Rb.linearVelocity;
            Rb.linearVelocity = new Vector3(velocity.x, v.y, velocity.z);
            Rb.angularVelocity = Vector3.zero; // гасим паразитный крутёж по Y от контактов

            // Доворачиваемся к заданному курсу (движение или цель боя). Стоя без намерения FacingYaw не меняется - держим.
            Quaternion target = Quaternion.Euler(0f, yaw, 0f);
            Rb.MoveRotation(Quaternion.Slerp(Rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            // Ходячие юниты не должны заваливаться: физика крутит только по Y (поворот делаем сами).
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }
    }
}
