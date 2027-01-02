using System;
using System.IO;
using System.Linq;
using Flyboyz.Presentation.Characters.Editor;
using Flyboyz.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Flyboyz.Tests.EditMode
{
    public sealed class KidPrefabTests
    {
        private static readonly string[] Trailing = { "Wings", "WingBlur", "Scarf" };

        private CharacterManifest manifest;
        private GameObject kid;

        [Serializable]
        private sealed class Names
        {
            public string[] clips = null;
            public string[] sockets = null;
        }

        [SetUp]
        public void Spawn()
        {
            manifest = CharacterManifest.Load("Kid");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KidImport.PrefabPath);
            Assert.That(prefab, Is.Not.Null, "Run Flyboyz > Import Kid first");
            kid = UnityEngine.Object.Instantiate(prefab);
        }

        [TearDown]
        public void Remove()
        {
            if (kid != null)
            {
                UnityEngine.Object.DestroyImmediate(kid);
            }
        }

        [Test]
        public void ClipsAndSocketsMatchTheRegistry()
        {
            var names = JsonUtility.FromJson<Names>(
                File.ReadAllText(Path.Combine(Application.dataPath, "../../docs/Names.json")));
            AnimationClip[] clips = KidImport.LoadClips();
            Assert.That(clips.Select(clip => clip.name), Is.EquivalentTo(names.clips));
            Assert.That(clips.Where(clip => clip.isLooping).Select(clip => clip.name), Is.EquivalentTo(manifest.loops));

            string[] parts = kid.GetComponentsInChildren<Transform>(true).Select(part => part.name).ToArray();
            Assert.That(names.sockets, Is.SubsetOf(parts));
            Assert.That(manifest.bones, Is.SubsetOf(parts));
        }

        [Test]
        public void PrefabIsVisualOnly()
        {
            Assert.That(kid.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(kid.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
            Assert.That(kid.GetComponent<Animator>().applyRootMotion, Is.False);
            Assert.That(kid.transform.Find("WingBlur").gameObject.activeSelf, Is.False);
            foreach (Material material in kid.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials))
            {
                Assert.That(material, Is.Not.Null);
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"), material.name);
            }
        }

        [Test]
        public void HeCarriesEveryWeaponHiddenInHisRightHand()
        {
            Transform hand = Part("Socket_Hand_R");
            foreach (string name in new[]
            {
                "Needle", "Nunchucks", "NunchucksFree", "Staff", "PebbleGrip", "PebbleFree", "PebbleLine",
                "FlyPaperReel", "FlyPaperHead", "FlyPaperLine"
            })
            {
                Transform prop = hand.Find("Prop_" + name);
                Assert.That(prop, Is.Not.Null, name);
                Assert.That(prop.gameObject.activeSelf, Is.False, name);
                Assert.That(prop.localPosition.magnitude, Is.LessThan(0.35f), name);
            }

            foreach (string name in new[] { "PebbleLine", "FlyPaperLine" })
            {
                Transform line = hand.Find("Prop_" + name);
                Vector3 end = line.TransformPoint(line.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                Assert.That(Vector3.Distance(line.position, end), Is.EqualTo(0.5f).Within(0.02f), name + " is one unit long");
            }
        }

        [Test]
        public void HoverFacesForwardAtTheExpectedSize()
        {
            KidImport.LoadClips().First(clip => clip.name == "Hover").SampleAnimation(kid, 0f);

            Assert.That(Part("Eye_L").position.z, Is.GreaterThan(Part("Wing_L").position.z), "He must face +Z");
            Assert.That(Part("Hand_L").position.x, Is.LessThan(Part("Hand_R").position.x), "His left must be -X");

            Vector3 size = PosedBounds().size;
            float[] expected = manifest.hover_body_size_w_d_h; // width, depth, height
            Assert.That(size.x, Is.EqualTo(expected[0]).Within(0.02f));
            Assert.That(size.z, Is.EqualTo(expected[1]).Within(0.02f));
            Assert.That(size.y, Is.EqualTo(expected[2]).Within(0.02f));
        }

        [Test]
        public void ClipsNeverMoveTheRoot()
        {
            Transform root = Part("Root");
            foreach (AnimationClip clip in KidImport.LoadClips())
            {
                clip.SampleAnimation(kid, 0f);
                Vector3 start = root.position;
                clip.SampleAnimation(kid, clip.length * 0.5f);
                Assert.That(Vector3.Distance(root.position, start), Is.LessThan(1e-3f), clip.name);
                Assert.That(kid.transform.position, Is.EqualTo(Vector3.zero), clip.name);
            }
        }

        [Test]
        public void FloorClipsKeepTheBootsOnTheFloorAfterAnyOther()
        {
            AnimationClip[] clips = KidImport.LoadClips();
            Assert.That(manifest.on_floor, Is.Not.Empty);
            foreach (string before in new[] { "Hover", "GroundGuard", "Walk" })
            {
                foreach (string name in manifest.on_floor)
                {
                    // Sampling changes only what a clip animates, so this also finds a clip that leaves out his height.
                    clips.First(clip => clip.name == before).SampleAnimation(kid, 0f);
                    AnimationClip sampled = clips.First(clip => clip.name == name);
                    foreach (float share in new[] { 0f, 0.25f, 0.5f })
                    {
                        sampled.SampleAnimation(kid, sampled.length * share);
                        Assert.That(PosedBounds().min.y, Is.EqualTo(-manifest.floor).Within(0.01f), $"{name} after {before}");
                    }
                }
            }
        }

        [TestCase("Stand")]
        [TestCase("Hover")]
        [TestCase("Walk")]
        [TestCase("FlyForward")]
        [TestCase("Boost")]
        public void SolidBodyFitsBelowCeiling(string name)
        {
            const float skin = .04f;
            float height = FlightGround.CapsuleHeight;
            float top = FlightGround.CenterY(height, skin) + height * .5f + skin;
            AnimationClip clip = KidImport.LoadClips().First(c => c.name == name);
            for (int i = 0; i <= 12; ++i)
            {
                clip.SampleAnimation(kid, clip.length * i / 12f);
                Assert.That(PosedBounds().max.y, Is.LessThan(top), name + " sample " + i);
            }
        }

        private Transform Part(string name)
        {
            return kid.GetComponentsInChildren<Transform>(true).First(part => part.name == name);
        }

        /// <summary>World bounds of the posed body without wings or scarf, as Kid.json measures it.</summary>
        private Bounds PosedBounds()
        {
            var bounds = new Bounds();
            bool started = false;
            foreach (SkinnedMeshRenderer skin in kid.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (Trailing.Contains(skin.name))
                {
                    continue;
                }

                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                foreach (Vector3 vertex in mesh.vertices)
                {
                    Vector3 point = skin.transform.TransformPoint(vertex);
                    if (!started)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        started = true;
                    }

                    bounds.Encapsulate(point);
                }

                UnityEngine.Object.DestroyImmediate(mesh);
            }

            return bounds;
        }
    }
}
