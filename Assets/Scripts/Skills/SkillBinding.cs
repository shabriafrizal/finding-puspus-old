using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>What kind of input a skill slot is bound to.</summary>
public enum SkillBindingKind { None, Key, MouseButton, ScrollUp, ScrollDown }

/// <summary>Mouse buttons that can be bound to a skill. Left is reserved for shooting.</summary>
public enum SkillMouseButton { Right, Middle, Back, Forward }

/// <summary>
/// One skill slot binding: a keyboard key, a mouse button, or a wheel direction.
/// Serialized as-is on <see cref="SkillSlotController"/>, so the inspector shows
/// the kind plus the relevant key / mouse field.
/// </summary>
[Serializable]
public struct SkillBinding
{
    public SkillBindingKind kind;
    public Key key;
    public SkillMouseButton mouseButton;

    public bool IsBound => kind != SkillBindingKind.None;

    public static SkillBinding FromKey(Key key)
    {
        return key == Key.None
            ? default
            : new SkillBinding { kind = SkillBindingKind.Key, key = key };
    }

    public static SkillBinding FromMouseButton(SkillMouseButton button)
    {
        return new SkillBinding { kind = SkillBindingKind.MouseButton, mouseButton = button };
    }

    public static SkillBinding FromScroll(bool up)
    {
        return new SkillBinding { kind = up ? SkillBindingKind.ScrollUp : SkillBindingKind.ScrollDown };
    }

    public bool SameAs(SkillBinding other)
    {
        if (kind != other.kind)
            return false;

        switch (kind)
        {
            case SkillBindingKind.Key:
                return key == other.key;
            case SkillBindingKind.MouseButton:
                return mouseButton == other.mouseButton;
            default:
                return true;
        }
    }

    /// <summary>True on the frame this binding's input was pressed / scrolled.</summary>
    public bool WasPressedThisFrame()
    {
        switch (kind)
        {
            case SkillBindingKind.Key:
            {
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && key != Key.None && keyboard[key].wasPressedThisFrame;
            }

            case SkillBindingKind.MouseButton:
            {
                Mouse mouse = Mouse.current;
                ButtonControl button = GetButton(mouse, mouseButton);
                return button != null && button.wasPressedThisFrame;
            }

            case SkillBindingKind.ScrollUp:
            {
                Mouse mouse = Mouse.current;
                return mouse != null && mouse.scroll.ReadValue().y > 0.01f;
            }

            case SkillBindingKind.ScrollDown:
            {
                Mouse mouse = Mouse.current;
                return mouse != null && mouse.scroll.ReadValue().y < -0.01f;
            }

            default:
                return false;
        }
    }

    private static ButtonControl GetButton(Mouse mouse, SkillMouseButton button)
    {
        if (mouse == null)
            return null;

        switch (button)
        {
            case SkillMouseButton.Right: return mouse.rightButton;
            case SkillMouseButton.Middle: return mouse.middleButton;
            case SkillMouseButton.Back: return mouse.backButton;
            case SkillMouseButton.Forward: return mouse.forwardButton;
            default: return null;
        }
    }
}
