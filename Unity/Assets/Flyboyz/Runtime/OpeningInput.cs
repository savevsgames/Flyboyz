using System;
using Flyboyz.Core;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // The scene owner supplies its enabled Gameplay map and calls Read once per unpaused Update.
    public sealed class OpeningInput
    {
        private readonly InputAction interact;
        private readonly OpeningTriggers triggers;
        private int lastPress = -1;

        public OpeningInput(InputActionMap gameplay, OpeningTriggers triggers)
        {
            interact = gameplay.FindAction("Interact", true);
            this.triggers = triggers;
        }

        public bool Read(string actor, V previous, V now, bool standing, bool drillComplete,
            bool kidReady, Func<bool> useFork = null, Func<bool> sealPod = null)
        {
            int frame = UnityEngine.Time.frameCount;
            bool pressed = lastPress != frame && interact.WasPressedThisFrame();
            if (pressed) lastPress = frame;
            return triggers.Sample(actor, previous, now, pressed, standing, drillComplete, kidReady, useFork, sealPod);
        }
    }
}
