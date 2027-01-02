using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Flyboyz.Tests.PlayMode
{
    public sealed class FlightPrimitiveTests
    {
        [Test]
        public void BuiltShapesShareLitWithoutSharingTint()
        {
            var first = FlightPrimitive.Make(PrimitiveType.Cube, Color.yellow);
            var second = FlightPrimitive.Make(PrimitiveType.Sphere, Color.cyan);
            try
            {
                var a = first.GetComponent<Renderer>();
                var b = second.GetComponent<Renderer>();
                Assert.That(a.sharedMaterial, Is.SameAs(b.sharedMaterial));
                Assert.That(a.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                Assert.That(a.sharedMaterial.shader.isSupported, Is.True);
                var block = new MaterialPropertyBlock();
                a.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.yellow));
                b.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.cyan));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }
    }
}
