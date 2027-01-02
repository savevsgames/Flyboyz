using System;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(Targetable))]
    public sealed class PracticeEnemy : MonoBehaviour
    {
        private readonly PracticeHealth state = new PracticeHealth();
        private Targetable target;
        private FlightController player;
        private Vector3 spawn;
        private Quaternion facing;

        internal bool TrainsWith(FlightController pilot) => player == pilot;
        public int Health => state.Remaining;
        public bool IsStaggered => state.IsStaggered(Time.timeAsDouble);
        public bool IsKnockedOut => state.KnockedOut;

        public event Action<StrikeKind, Vector3> Hit;
        public event Action Staggered;
        public event Action KnockedOut;
        public event Action ResetPerformed;

        public void Configure(FlightController pilot, Vector3 worldPosition)
        {
            if (pilot == null) throw new ArgumentNullException(nameof(pilot));
            Unbind();
            target = GetComponent<Targetable>();
            player = pilot;
            spawn = worldPosition;
            facing = transform.rotation;
            target.Impact += OnImpact;
            player.PoseReset += Restore;
            Restore();
        }

        private void Unbind()
        {
            if (target != null) target.Impact -= OnImpact;
            if (player != null) player.PoseReset -= Restore;
        }

        private void OnDestroy() => Unbind();

        private void Restore()
        {
            state.Reset();
            transform.SetPositionAndRotation(spawn, facing);
            target.enabled = true;
            ResetPerformed?.Invoke();
        }

        private void OnImpact(StrikeKind kind, Vector3 direction)
        {
            if (!isActiveAndEnabled || !state.Apply(kind, Time.timeAsDouble)) return;
            if (state.KnockedOut) target.enabled = false;
            Hit?.Invoke(kind, direction);
            if (state.KnockedOut) KnockedOut?.Invoke();
            else Staggered?.Invoke();
        }
    }
}
