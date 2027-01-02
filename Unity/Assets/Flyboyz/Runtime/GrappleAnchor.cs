using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    // Author markers just outside solid surfaces. They are never combat targets.
    public sealed class GrappleAnchor : MonoBehaviour
    {
        private static readonly List<GrappleAnchor> active = new List<GrappleAnchor>();
        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        internal static bool TryAttach(FlightController pilot, Transform view)
        {
            GrappleAnchor best = null;
            float score = .985f;
            foreach (var anchor in active)
            {
                if (anchor.gameObject.scene != pilot.gameObject.scene) continue;
                Vector3 point = anchor.transform.position;
                float dot = Vector3.Dot((point - view.position).normalized, view.forward);
                float distance = Vector3.Distance(point, pilot.transform.position);
                if (dot <= score || distance <= 1.85f || distance > WeaponRow.For(Weapon.Grapple).Reach ||
                    Physics.Linecast(pilot.transform.position, point, 1 << 6, QueryTriggerInteraction.Ignore) ||
                    Physics.Linecast(view.position, point, 1 << 6, QueryTriggerInteraction.Ignore)) continue;
                best = anchor;
                score = dot;
            }
            return best != null && pilot.Grapple(best);
        }
    }
}
