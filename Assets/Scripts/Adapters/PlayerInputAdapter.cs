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
                UnitBody body = hit.collider.GetComponentInParent<UnitBody>();
                if (body != null)
                {
                    cmd.Attack = true;
                    cmd.AttackTargetId = body.Id;
                }
            }

            return cmd;
        }

        private void Awake()
        {
            actions = new PlayerInputActions();
        }

        private void OnEnable()
        {
            actions.Enable();
        }

        private void OnDisable()
        {
            actions.Disable();
        }
    }
}
