#if UNITY_EDITOR
using System.Collections;
using Flyboyz.Presentation.Menu;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator MenuSettingsSurviveClosingAndHealthRebind()
        {
            const string speed = "Flyboyz.MouseSpeed", invert = "Flyboyz.InvertPitch",
                volume = "Flyboyz.Volume", health = "Flyboyz.Health";
            float? oldSpeed = PlayerPrefs.HasKey(speed) ? PlayerPrefs.GetFloat(speed) : (float?)null;
            float? oldVolume = PlayerPrefs.HasKey(volume) ? PlayerPrefs.GetFloat(volume) : (float?)null;
            int? oldInvert = PlayerPrefs.HasKey(invert) ? PlayerPrefs.GetInt(invert) : (int?)null;
            int? oldHealth = PlayerPrefs.HasKey(health) ? PlayerPrefs.GetInt(health) : (int?)null;
            var menu = flight.GetComponent<GameMenu>();
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            try
            {
                foreach (string key in new[] { speed, invert, volume, health }) PlayerPrefs.DeleteKey(key);
                defense.BindHealth(null, null);
                Assert.That(defense.HealthEnabled, Is.True);
                yield return Tap(Key.M);
                yield return Tap(Key.Tab);
                yield return Tap(Key.RightArrow);
                yield return Tap(Key.DownArrow);
                yield return Tap(Key.RightArrow);
                yield return Tap(Key.DownArrow);
                yield return Tap(Key.LeftArrow);
                Assert.That(PlayerPrefs.HasKey(health), Is.False, "unrelated preferences preserve scene defaults");
                yield return Tap(Key.DownArrow);
                yield return Tap(Key.RightArrow);
                Assert.That(defense.HealthEnabled, Is.False);
                Capture("MenuSettings");
                yield return Tap(Key.Escape);
                Assert.That(menu.IsOpen, Is.False);
                Assert.That(PlayerPrefs.GetFloat(volume), Is.EqualTo(.95f).Within(.001f));
                defense.BindHealth(null, null);
                Assert.That(defense.HealthEnabled, Is.False, "next mission inherits explicit choice");
                yield return Tap(Key.M);
                Assert.That(menu.Look(new Vector2(4, 8)), Is.EqualTo(new Vector2(5, -10)));
                yield return Tap(Key.M);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
            finally
            {
                menu.Close();
                Object.DestroyImmediate(defense);
                if (oldSpeed.HasValue) PlayerPrefs.SetFloat(speed, oldSpeed.Value); else PlayerPrefs.DeleteKey(speed);
                if (oldVolume.HasValue) PlayerPrefs.SetFloat(volume, oldVolume.Value); else PlayerPrefs.DeleteKey(volume);
                if (oldInvert.HasValue) PlayerPrefs.SetInt(invert, oldInvert.Value); else PlayerPrefs.DeleteKey(invert);
                if (oldHealth.HasValue) PlayerPrefs.SetInt(health, oldHealth.Value); else PlayerPrefs.DeleteKey(health);
                PlayerPrefs.Save();
            }
        }
    }
}
#endif
