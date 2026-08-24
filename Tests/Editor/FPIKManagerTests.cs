namespace FuzzPhyte.Utility.Animation.Tests.Editor
{
    using NUnit.Framework;
    using UnityEngine;

    public class FPIKManagerTests
    {
        private GameObject testRoot;
        private Transform limbRoot;
        private Transform limbMid;
        private Transform limbTip;
        private Transform target;

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("FPIKManagerReachTest");
            limbRoot = CreateTransform("Root", Vector3.zero);
            limbMid = CreateTransform("Mid", new Vector3(0.5f, 0f, 0f));
            limbTip = CreateTransform("Tip", new Vector3(1f, 0f, 0f));
            target = CreateTransform("Target", new Vector3(0.75f, 0f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(testRoot);
        }

        [Test]
        public void ComputeReachFactor_ReturnsFullWeightForReachableTarget()
        {
            float result = TestableIKManager.GetReachFactor(limbRoot, limbMid, limbTip, target);

            Assert.That(result, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void ComputeReachFactor_ReturnsZeroPastPaddedMaximumReach()
        {
            target.position = new Vector3(1.1f, 0f, 0f);

            float result = TestableIKManager.GetReachFactor(limbRoot, limbMid, limbTip, target);

            Assert.That(result, Is.EqualTo(0f).Within(0.0001f));
        }

        private Transform CreateTransform(string objectName, Vector3 position)
        {
            var child = new GameObject(objectName);
            child.transform.SetParent(testRoot.transform);
            child.transform.position = position;
            return child.transform;
        }

        private class TestableIKManager : FPIKManager
        {
            public static float GetReachFactor(Transform root, Transform mid, Transform tip, Transform targetTransform)
            {
                return ComputeReachFactor(root, mid, tip, targetTransform);
            }
        }
    }
}
