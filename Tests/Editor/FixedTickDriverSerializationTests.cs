using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mwm.Tick.Tests
{
    public sealed class FixedTickDriverSerializationTests
    {
        [Test]
        public void LegacyCallbackCapLoadsIntoTheRenamedSetting()
        {
            const string prefabPath = "Packages/com.mwm.tick/Tests/Editor/Fixtures/LegacyFixedTickDriver.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab);

            var driver = prefab.GetComponent<FixedTickDriver>();
            Assert.IsNotNull(driver);
            Assert.AreEqual(7, driver.MaxIntervalCallbacksPerStep);
        }
    }
}
