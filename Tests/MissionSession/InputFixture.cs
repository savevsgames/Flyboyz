// The real OpeningInput adapter reads these two Unity values.
// Model frame and edge semantics only. Device binding needs PlayMode.
namespace UnityEngine
{
    internal static class Time { public static int frameCount; }
}

namespace UnityEngine.InputSystem
{
    public sealed class InputActionMap
    {
        public readonly InputAction Interact = new InputAction();
        public InputAction FindAction(string name, bool required) =>
            name == "Interact" && required ? Interact : throw new System.ArgumentException(name);
    }

    public sealed class InputAction
    {
        public bool Edge;
        public bool WasPressedThisFrame() => Edge;
    }
}
