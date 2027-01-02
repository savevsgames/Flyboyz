using System;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(TargetLock))]
    public sealed class PilotWeaponry : MonoBehaviour
    {
        private WeaponKit kit;
        private TargetLock targeting;
        private Action save;
        private GameObject shape;
        private InputActionMap bound;
        private readonly InputAction[] equipment = new InputAction[6];
        public Weapon Selected => kit?.Current ?? Weapon.Unarmed;

        public bool Has(Weapon item) => kit != null && kit.Learned(item);

        public void Bind(CampaignProgress progress, Action saveLesson)
        {
            targeting = GetComponent<TargetLock>();
            kit = new WeaponKit(progress);
            save = saveLesson;
            Display();
        }

        // Call once from the corresponding Jackpot lesson, including on replay.
        public bool Teach(Weapon item)
        {
            if (kit == null || !kit.Teach(item)) return false;
            save?.Invoke();
            return true;
        }

        public bool Select(Weapon item)
        {
            if (kit == null || !isActiveAndEnabled) return false;
            Weapon previous = Selected;
            if (!kit.Select(item)) return false;
            if (previous != Selected) Display();
            return true;
        }

        public void Read(InputActionMap gameplay)
        {
            if (!isActiveAndEnabled || gameplay == null) return;
            if (bound != gameplay)
            {
                for (int i = 0; i < equipment.Length; ++i)
                    equipment[i] = gameplay.FindAction("Equipment" + (i + 1), true);
                bound = gameplay;
            }
            for (int i = 0; i < equipment.Length; ++i)
                if (equipment[i].WasPressedThisFrame()) Select((Weapon)(i + 1));
        }

        private void OnEnable()
        {
            if (kit != null) Display();
        }

        private void OnDisable()
        {
            if (targeting != null) targeting.WeaponSlot = Weapon.Unarmed;
            if (shape != null) Destroy(shape);
        }

        private void Display()
        {
            targeting.WeaponSlot = Selected;
            if (shape != null) Destroy(shape);
            if (Selected == Weapon.Unarmed) return;
            shape = new GameObject(Selected.ToString());
            Transform grip = transform;
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.name == "Socket_Hand_R") { grip = child; break; }
            shape.transform.SetParent(grip, false);
            if (grip == transform) shape.transform.localPosition = new Vector3(.35f, 0, .3f);

            void Part(PrimitiveType type, Vector3 offset, Vector3 size)
            {
                var piece = GameObject.CreatePrimitive(type);
                piece.GetComponent<Collider>().enabled = false;
                var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                if (pipeline != null) piece.GetComponent<Renderer>().sharedMaterial = pipeline.defaultMaterial;
                piece.transform.SetParent(shape.transform, false);
                piece.transform.localPosition = offset;
                piece.transform.localScale = size;
            }

            if (Selected == Weapon.Needle)
            {
                Part(PrimitiveType.Cylinder, Vector3.up * .5f, new Vector3(.035f, .7f, .035f));
                Part(PrimitiveType.Cube, Vector3.up * .12f, new Vector3(.32f, .04f, .04f));
            }
            else if (Selected == Weapon.Nunchucks)
            {
                Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(.055f, .33f, .055f));
                Part(PrimitiveType.Cube, new Vector3(.12f, .33f, 0), new Vector3(.24f, .015f, .015f));
                Part(PrimitiveType.Cylinder, Vector3.right * .24f, new Vector3(.055f, .33f, .055f));
            }
            else if (Selected == Weapon.Staff)
                Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(.055f, .9f, .055f));
            else if (Selected == Weapon.Pebble)
            {
                Part(PrimitiveType.Cylinder, Vector3.down * .3f, new Vector3(.018f, .3f, .018f));
                Part(PrimitiveType.Sphere, Vector3.down * .6f, Vector3.one * .16f);
            }
            else
            {
                Part(PrimitiveType.Cube, Vector3.forward * .20f, new Vector3(.16f,.05f,.35f));
                Part(PrimitiveType.Cylinder, Vector3.up * .08f, new Vector3(.26f,.055f,.26f));
            }
        }
    }
}
