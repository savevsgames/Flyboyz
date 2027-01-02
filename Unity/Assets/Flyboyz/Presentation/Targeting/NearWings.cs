using System.Collections.Generic;
using System.Linq;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flyboyz.Presentation.Targeting
{
    /// <summary>
    /// Thins the wings of the locked or next target close to the camera, because in first person a partner's spread wings can fill
    /// half the view. The clear parts fade and the dark veins stay, so the wings still read as wings.
    /// From behind the kid the camera is too far away for this to show.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1100)] // After FlightCameraRig has placed the camera.
    public sealed class NearWings : MonoBehaviour
    {
        private const float FadeFrom = 2.4f; // camera to the middle of the creature, in units
        private const float FadeTo = 1.4f;
        private const float Thinnest = 0.15f; // share of the normal opacity
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly Dictionary<Targetable, Renderer[]> wings = new Dictionary<Targetable, Renderer[]>();
        private readonly HashSet<Targetable> thinned = new HashSet<Targetable>();
        private MaterialPropertyBlock block;

        /// <summary>Share of the normal opacity at a distance from the camera.</summary>
        public static float Opacity(float distance) =>
            Mathf.Lerp(Thinnest, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeTo, FadeFrom, distance)));

        private Targetable locked, next;

        /// <summary>The creatures to look after, or null.</summary>
        public void Watch(Targetable current, Targetable candidate)
        {
            locked = current;
            next = candidate;
        }

        private void LateUpdate()
        {
            Thin(locked);
            Thin(next);
            foreach (Targetable creature in thinned.Where(creature => creature != locked && creature != next).ToArray())
            {
                thinned.Remove(creature);
                if (creature != null)
                {
                    Show(creature, 1f);
                }
            }
        }

        private void Thin(Targetable creature)
        {
            if (creature == null)
            {
                return;
            }

            float opacity = Opacity(Vector3.Distance(transform.position, creature.Aim.position));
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
            foreach (Targetable creature in thinned.Where(creature => creature != null))
            {
                Show(creature, 1f);
            }

            thinned.Clear();
            wings.Clear();
        }

        private void Show(Targetable creature, float opacity)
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
