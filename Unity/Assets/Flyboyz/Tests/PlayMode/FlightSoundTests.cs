using System.Collections;
using System.Linq;
using Flyboyz.Core;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator WingPitchContactAndMuteShareOneMix()
        {
            bool hadMute = PlayerPrefs.HasKey(FlightSounds.MuteKey);
            bool hadVolume = PlayerPrefs.HasKey(FlightSounds.VolumeKey);
            int mute = PlayerPrefs.GetInt(FlightSounds.MuteKey);
            float volume = PlayerPrefs.GetFloat(FlightSounds.VolumeKey);
            try
            {
                PlayerPrefs.SetFloat(FlightSounds.VolumeKey, .5f);
                yield return StartAt(12f, 0);
                var sounds = flight.GetComponent<FlightSounds>();
                Assert.That(sounds, Is.Not.Null);
                var sources = flight.GetComponents<AudioSource>();
                var loop = sources.Single(s => s.loop);
                var effects = sources.Single(s => !s.loop);
                float pitch = loop.pitch;
                float level = effects.volume;
                PlayerPrefs.SetFloat(FlightSounds.VolumeKey, .25f);
                yield return Hold(.35f, Key.W);
                Assert.That(loop.pitch, Is.GreaterThan(pitch));
                Assert.That(effects.volume, Is.EqualTo(level * .5f).Within(.001f));
                Press(Key.F11);
                yield return null;
                Press();
                yield return null;
                Assert.That(loop.mute, Is.EqualTo(mute == 0));
                Assert.That(effects.mute, Is.EqualTo(loop.mute));
                Press(Key.F11);
                yield return null;
                Press();
                yield return null;
                Assert.That(effects.mute, Is.EqualTo(mute != 0));
                yield return StartAt(12f, 0);
                Creature(flight.transform.position + Vector3.forward * 1.3f);
                yield return Click();
                yield return Hold(.4f);
                Assert.That(sounds.LastCue, Is.EqualTo(FlightSound.Light));
            }
            finally
            {
                if (hadMute) PlayerPrefs.SetInt(FlightSounds.MuteKey, mute);
                else PlayerPrefs.DeleteKey(FlightSounds.MuteKey);
                if (hadVolume) PlayerPrefs.SetFloat(FlightSounds.VolumeKey, volume);
                else PlayerPrefs.DeleteKey(FlightSounds.VolumeKey);
                PlayerPrefs.Save();
            }
        }
    }
}
