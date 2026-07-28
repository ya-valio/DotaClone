using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : MonoBehaviour, IInputReader
{
    private PlayerInputActions inputActions;

    public bool MovePressed =>
        inputActions.Player.MoveCommand.WasPressedThisFrame();

    public Vector2 MousePosition =>
        Mouse.current.position.ReadValue();
    
    public bool AttackPressed =>
        inputActions.Player.Attack.WasPressedThisFrame();
    
    private void Awake()
    {
        inputActions = new PlayerInputActions();
    }

    private void OnEnable()
    {
        inputActions.Enable();
    }

    private void OnDisable()
    {
        inputActions.Disable();
    }
}