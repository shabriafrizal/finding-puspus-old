using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Small, dependency-free input reader for the jam player. It reads keyboard,
/// mouse and gamepad directly so it works immediately; swap the internals for
/// an InputActionAsset later when you need rebinding.
/// </summary>
[DefaultExecutionOrder(-100)]
public class PlayerInputReader : MonoBehaviour
{
    public Vector2 Move { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool JumpHeld { get; private set; }

    // Mouse aim and attack button for the top-down charge shooter.
    public Vector2 MouseScreenPosition { get; private set; }
    public bool AttackPressed { get; private set; }
    public bool AttackHeld { get; private set; }
    public bool AttackReleased { get; private set; }

    private void Update()
    {
        Vector2 move = Vector2.zero;
        JumpPressed = false;
        JumpHeld = false;
        AttackPressed = false;
        AttackHeld = false;
        AttackReleased = false;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;

            JumpHeld |= keyboard.spaceKey.isPressed;
            if (keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.wKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame)
            {
                JumpPressed = true;
            }
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 stick = gamepad.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.04f)
                move += stick;

            Vector2 dpad = gamepad.dpad.ReadValue();
            if (dpad != Vector2.zero)
                move += dpad;

            JumpHeld |= gamepad.buttonSouth.isPressed;
            if (gamepad.buttonSouth.wasPressedThisFrame)
                JumpPressed = true;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            MouseScreenPosition = mouse.position.ReadValue();
            AttackHeld = mouse.leftButton.isPressed;
            AttackPressed = mouse.leftButton.wasPressedThisFrame;
            AttackReleased = mouse.leftButton.wasReleasedThisFrame;
        }

        Move = Vector2.ClampMagnitude(move, 1f);
    }
}
