using System;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Flyboyz.Runtime
{
    // One local mix on the pilot. Gameplay owns all clocks and contact decisions.
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController), typeof(TargetLock))]
    public sealed class FlightSounds : MonoBehaviour
    {
        public const string VolumeKey = "Flyboyz.Volume", MuteKey = "Flyboyz.Muted";
        private FlightController flight;
        private TargetLock targeting;
        private SparringDefense defense;
        private Targetable recipient;
        private PracticeEnemy enemy;
        private FlyPaperLine line;
        private AudioSource wings, effects;
        private AudioClip[] clips;
        private bool noticed, muted;
        public FlightSound? LastCue { get; private set; }

        private AudioSource Source()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }

        private void Awake()
        {
            flight = GetComponent<FlightController>();
            targeting = GetComponent<TargetLock>();
            var cues = (FlightSound[])Enum.GetValues(typeof(FlightSound));
            clips = new AudioClip[cues.Length];
            foreach (var cue in cues)
            {
                float[] pcm = FlightSoundBank.Render(cue);
                var clip = AudioClip.Create(cue.ToString(), pcm.Length, 1, FlightSoundBank.Rate, false);
                if (clip) clip.SetData(pcm, 0);
                clips[(int)cue] = clip;
            }
            wings = Source();
            effects = Source();
            wings.clip = clips[(int)FlightSound.Wings];
            wings.loop = true;
        }

        private void OnEnable()
        {
            muted = PlayerPrefs.GetInt(MuteKey, 0) != 0;
            Mix();
            if (wings.clip) wings.Play();
            flight.Clock.Changed += Focus;
            targeting.StrikeRequested += Watch;
            targeting.ReelHooked += Hook;
            Listen(GetComponent<SparringDefense>());
        }

        private void OnDisable()
        {
            flight.Clock.Changed -= Focus;
            targeting.StrikeRequested -= Watch;
            targeting.ReelHooked -= Hook;
            Listen(null);
            Watch(null, default, 0);
            if (wings) wings.Stop();
            if (effects) effects.Stop();
        }

        private void OnDestroy()
        {
            if (wings) Destroy(wings);
            if (effects) Destroy(effects);
            foreach (var clip in clips) if (clip) Destroy(clip);
        }

        private void Listen(SparringDefense next)
        {
            if (defense)
            {
                defense.AttackCue -= Warn;
                defense.Resolved -= Respond;
            }
            defense = next;
            if (!defense) return;
            defense.AttackCue += Warn;
            defense.Resolved += Respond;
        }

        // The next click may be buffered. Track the actual strike recipient, never the reticle.
        private void Watch(Targetable target, StrikeKind kind, int count)
        {
            if (recipient) recipient.Hit -= Hit;
            if (enemy) enemy.StrikeDefended -= Defended;
            recipient = target;
            enemy = target ? target.GetComponent<PracticeEnemy>() : null;
            if (recipient) recipient.Hit += Hit;
            if (enemy) enemy.StrikeDefended += Defended;
        }

        private void Hit(StrikeKind kind)
        {
            Play(recipient.LastWeight == StrikeWeight.Heavy ? FlightSound.Heavy : FlightSound.Light);
            if (enemy && enemy.IsThrown) Play(FlightSound.Throw);
        }

        private void Defended(StrikeKind kind, AttackOutcome result) => Respond(null, result);
        private void Respond(Targetable target, AttackOutcome result)
        {
            switch (result)
            {
                case AttackOutcome.Parried:
                case AttackOutcome.Countered: Play(FlightSound.Parry); break;
                case AttackOutcome.Blocked: Play(FlightSound.Block); break;
                case AttackOutcome.GuardBroken: Play(FlightSound.Heavy); break;
                case AttackOutcome.Hit: Play(FlightSound.Light); break;
            }
        }

        private void Focus(bool active) => Play(active ? FlightSound.SlowIn : FlightSound.SlowOut);
        private void Hook(Vector3 point) => Play(FlightSound.Reel);
        private void Warn(Targetable source, double due) => Play(FlightSound.Warning);
        private void Play(FlightSound cue)
        {
            LastCue = cue;
            var clip = clips[(int)cue];
            if (clip && effects && !effects.mute) effects.PlayOneShot(clip);
        }

        private void Mix()
        {
            float volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            wings.mute = effects.mute = muted || Time.timeScale == 0 || !flight.isActiveAndEnabled;
            effects.volume = volume * .58f;
            wings.pitch = FlightSoundBank.WingPitch(flight.Velocity.magnitude, flight.CruiseSpeed);
            wings.volume = flight.IsGrounded ? 0 : volume * (flight.Clock.Active ? .075f : .15f);
        }

        private void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.f11Key.wasPressedThisFrame)
            {
                muted = !muted;
                PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
                PlayerPrefs.Save();
            }
            Mix();
            if (!defense && TryGetComponent(out SparringDefense added)) Listen(added);
            bool alert = defense && defense.isActiveAndEnabled && defense.Noticed;
            if (!noticed && alert) Play(FlightSound.Alert);
            noticed = alert;
            var next = targeting.ActiveLine;
            if (next && next != line) Play(FlightSound.Reel);
            line = next;
            if (recipient && targeting.ActiveRecipient == null) Watch(null, default, 0);
        }
    }
}
