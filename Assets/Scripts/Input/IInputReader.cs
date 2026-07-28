using UnityEngine;

public interface IInputReader
{
    bool MovePressed { get; }
    Vector2 MousePosition { get; }
    bool AttackPressed { get; }
}