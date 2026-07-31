using UnityEngine;
using UnityEngine.InputSystem;
using Dota.Core;

namespace Dota.Adapters
{
    // ВВОД игрока. Камера и рейкасты (запросы к физике) живут здесь, на границе.
    // Системы получают уже разрешённые данные: точку на земле и id цели - не экранные координаты.
    public sealed class PlayerInputAdapter : MonoBehaviour, IPlayerInput
    {
        [SerializeField] private Camera playerCamera;

        private PlayerInputActions actions;

        public PlayerCommand Read()
        {
            PlayerCommand cmd = new PlayerCommand();

            Camera cam = playerCamera != null ? playerCamera : Camera.main;
            if (cam == null)
                return cmd; // нет активной камеры (например, режим карты) - просто нет приказа, не падаем

            Vector2 screen = Mouse.current.position.ReadValue();

            if (actions.Player.MoveCommand.WasPressedThisFrame()
                && Physics.Raycast(cam.ScreenPointToRay(screen), out RaycastHit ground))
            {
                cmd.Move = true;
                cmd.MovePoint = ground.point;
            }

            if (actions.Player.Attack.WasPressedThisFrame()
                && Physics.Raycast(cam.ScreenPointToRay(screen), out RaycastHit hit))
            {
                UnitRef unit = hit.collider.GetComponentInParent<UnitRef>();
                if (unit != null)
                {
                    cmd.Attack = true;
                    cmd.AttackTargetId = unit.Id;
                }
            }

            return cmd;
        }

        private void Awake()
        {
            EnsureActions();
        }

        private void OnEnable()
        {
            EnsureActions();
            actions.Enable();
        }

        private void OnDisable()
        {
            if (actions != null)
                actions.Disable();
        }

        private void EnsureActions()
        {
            if (actions == null)
                actions = new PlayerInputActions();
        }
    }
}
