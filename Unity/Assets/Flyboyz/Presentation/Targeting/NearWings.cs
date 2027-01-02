using System.Collections.Generic;
using System.Linq;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flyboyz.Presentation.Targeting
{
    /// <summary>
    /// Thins wings close to the camera: those of the locked or next target, which can fill half the view in first
    /// person, and his own when a wall pushes the camera in. The clear parts
    /// fade and the dark veins stay, so the wings still read as wings. From the normal distance none of this shows.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)] // After FlightCameraRig has placed the camera.
    public sealed class NearWings : MonoBehaviour
    {
        private const float FadeFrom = 2.4f; // camera to the middle of the creature, in units
        private const float FadeTo = 1.4f;
        private const float Thinnest = 0.15f; // share of the normal opacity
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly Dictionary<Component, Renderer[]> wings = new Dictionary<Component, Renderer[]>();
        private readonly HashSet<Component> thinned = new HashSet<Component>();
        private readonly List<Component> dropped = new List<Component>();
        private MaterialPropertyBlock block;

        /// <summary>Share of the normal opacity at a distance from the camera.</summary>
        public static float Opacity(float distance) =>
            Mathf.Lerp(Thinnest, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeTo, FadeFrom, distance)));

        private Targetable locked, next;
        private Component self;

        /// <summary>The player and the creatures to look after, or null.</summary>
        public void Watch(Component player, Targetable current, Targetable candidate)
        {
            self = player;
            locked = current;
            next = candidate;
        }

        private void LateUpdate()
        {
            Thin(self, self != null ? self.transform : null);
            Thin(locked, locked != null ? locked.Aim : null);
            Thin(next, next != null ? next.Aim : null);

            // Forget the others, destroyed ones included.
            foreach (Component creature in wings.Keys)
            {
                if (creature == null || (creature != self && creature != locked && creature != next))
                {
                    dropped.Add(creature);
                }
            }

            foreach (Component creature in dropped)
            {
                if (thinned.Remove(creature) && creature != null)
                {
                    Show(creature, 1f);
                }

                wings.Remove(creature);
            }

            dropped.Clear();
        }

        private void Thin(Component creature, Transform middle)
        {
            if (creature == null)
            {
                return;
            }

            float opacity = Opacity(Vector3.Distance(transform.position, middle.position));
            if (opacity < 1f)
            {
                thinned.Add(creature);
                Show(creature, opacity);
            }
            else if (thinned.Remove(creature))
            {
                Show(creature, 1f);
            }
        }

        private void OnDisable()
        {
            foreach (Component creature in thinned.Where(creature => creature != null))
            {
                Show(creature, 1f);
            }

            thinned.Clear();
            wings.Clear();
        }

        private void Show(Component creature, float opacity)
        {
            if (!wings.TryGetValue(creature, out Renderer[] parts))
            {
                parts = creature.GetComponentsInChildren<Renderer>(true).Where(part => part.name == "Wings").ToArray();
                wings.Add(creature, parts);
            }

            block ??= new MaterialPropertyBlock();
            foreach (Renderer part in parts)
            {
                if (part == null)
                {
                    continue;
                }

                Material[] materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || materials[i].renderQueue < (int)RenderQueue.Transparent)
                    {
                        continue; // the veins are solid and cannot fade
                    }

                    Color color = materials[i].GetColor(BaseColor);
                    color.a *= opacity;
                    block.SetColor(BaseColor, color);
                    part.SetPropertyBlock(opacity < 1f ? block : null, i);
                }
            }
        }
    }
}
