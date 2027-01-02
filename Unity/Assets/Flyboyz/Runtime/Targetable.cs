using System;
using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    // Only enabled hostile actors and training targets opt in. No collider required.
    [DisallowMultipleComponent]
    public sealed class Targetable : MonoBehaviour
    {
        internal static readonly List<Targetable> Active = new List<Targetable>();
        [SerializeField] private Transform aim;
        [SerializeField, Min(.01f)] private float radius = .75f;
        public Transform Aim => aim != null ? aim : transform;
        public float Radius => radius;
        public event Action<StrikeKind> Hit;

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable() => Active.Remove(this);
        internal event Action<StrikeKind, Vector3> Impact;

        internal void Receive(StrikeKind kind, Vector3 origin)
        {
            if (TryGetComponent<PracticeEnemy>(out var enemy) && enemy.isActiveAndEnabled && enemy.Defends(kind))
                return;
            Vector3 delta = Aim.position - origin;
            Impact?.Invoke(kind, delta.sqrMagnitude > 1e-8f ? delta.normalized : -transform.forward);
            Hit?.Invoke(kind);
        }
    }
}
