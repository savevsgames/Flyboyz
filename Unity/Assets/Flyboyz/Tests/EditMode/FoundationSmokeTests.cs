using System.Linq;
using Flyboyz.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Flyboyz.Tests.EditMode
{
    public sealed class FoundationSmokeTests
    {
        [Test]
        public void CoreAssemblyDoesNotReferenceUnity()
        {
            var unityReferences = typeof(CoreInfo).Assembly.GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name.StartsWith("UnityEngine") || name.StartsWith("UnityEditor"))
                .ToArray();

            Assert.That(unityReferences, Is.Empty);
        }

        [Test]
        public void ProjectFixedStepMatchesCoreContract()
        {
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(CoreInfo.FixedStepSeconds).Within(1e-5f));
        }

        [Test]
        public void AssetsAreSerializedAsText()
        {
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
        }
    }
}
