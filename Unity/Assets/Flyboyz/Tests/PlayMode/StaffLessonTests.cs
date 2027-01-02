using System.Collections;
using System.IO;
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
        public IEnumerator StaffLessonSweepsSolidStudsAndStartsSwarm()
        {
            string previous = OpeningDirector.TestSavePath;
            string slot = Path.Combine(Application.temporaryCachePath, Path.GetRandomFileName());
            var root = new GameObject("Mitt fixture").transform;
            root.position = Vector3.up * 500;
            Transform Mark(string id, Vector3 at)
            {
                var t = new GameObject("socket." + id).transform;
                t.SetParent(root, false);
                t.localPosition = at;
                return t;
            }
            try
            {
                OpeningDirector.TestSavePath = slot;
                var coach = Mark("coach", new Vector3(-7, 9, 46));
                var stance = Mark("staff", new Vector3(-12, 7, 61));
                Mark("plan.2", new Vector3(0, 6, 39));
                for (int i = 0; i < 3; i++)
                {
                    var stud = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stud.layer = 6;
                    stud.name = "staff.hit." + i;
                    stud.transform.SetParent(root, false);
                    stud.transform.localPosition = new Vector3(-12 + (i - 1) * 1.35f, 7, 63.95f);
                    stud.transform.localScale = Vector3.one * 1.1f;
                }
                flight.gameObject.AddComponent<JackpotLesson>().Configure(root);
                flight.RequestSpawn(coach.position - Vector3.forward * 2);
                yield return new WaitForFixedUpdate();
                yield return null;
                yield return Hold(.08f, Key.E);
                Assert.That(flight.GetComponent<PilotWeaponry>().Selected, Is.EqualTo(Weapon.Staff));
                flight.RequestSpawn(stance.position);
                yield return new WaitForFixedUpdate();
                yield return Hold(.2f);
                yield return Click();
                yield return Hold(.45f);
                Assert.That(new StaffLesson(ProgressFile.Load(slot)).Ready, Is.True);
                Assert.That(flight.GetComponent<BanditoEncounter>().Remaining, Is.EqualTo(StaffLesson.SwarmSize));
            }
            finally
            {
                OpeningDirector.TestSavePath = previous;
                Object.Destroy(root.gameObject);
                File.Delete(slot);
                File.Delete(slot + ".bak");
            }
        }
    }
}
