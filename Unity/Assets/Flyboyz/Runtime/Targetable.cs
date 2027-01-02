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
        internal event Action<Weapon> LessonHit;
        internal bool LessonTarget => LessonHit != null;

        private void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable() => Active.Remove(this);
        internal event Action<StrikeKind, Vector3, int, float> Impact;
        internal Weapon LastWeapon { get; private set; }
        internal StrikeWeight LastWeight { get; private set; }
        internal StrikeZone LastZone { get; private set; }

        internal void Receive(StrikeKind kind, Vector3 origin, StrikeZone zone, StrikeWeight weight)
            => ReceiveWeapon(kind, origin, zone, weight, WeaponRow.For(Weapon.Unarmed));

        internal void ReceiveWeapon(StrikeKind kind, Vector3 origin, StrikeZone zone, StrikeWeight weight, WeaponRow row)
        {
            if (TryGetComponent<PracticeEnemy>(out var enemy) && enemy.isActiveAndEnabled && enemy.Defends(kind, zone, weight))
                return;
            Vector3 delta = Aim.position - origin;
            LastWeapon = row.Id;
            LastWeight = weight;
            LastZone = zone;
            Impact?.Invoke(kind, delta.sqrMagnitude > 1e-8f ? delta.normalized : -transform.forward,
                row.DamageBonus(kind, weight == StrikeWeight.Heavy) + (zone == StrikeZone.None ? 0 : StrikeStyle.AimBonus), row.Push(weight == StrikeWeight.Heavy));
            LessonHit?.Invoke(row.Id);
            Hit?.Invoke(kind);
        }
    }
}
