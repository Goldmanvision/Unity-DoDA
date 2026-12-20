using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DoDA.Data.Tests
{
    /// <summary>
    /// EditMode tests for the VaseObject and RoseObject components: default values, serialized field names and the one-per-object rule.
    /// </summary>
    public class RoseVaseComponentTests
    {
        private GameObject go;

        /// <summary>Destroys the test object.</summary>
        [TearDown]
        public void TearDown()
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        /// <summary>A new VaseObject has an empty vase type id.</summary>
        [Test]
        public void VaseObject_DefaultTypeIdIsEmpty()
        {
            go = new GameObject("vase");
            VaseObject vase = go.AddComponent<VaseObject>();
            Assert.AreEqual(string.Empty, vase.VaseTypeId);
        }

        /// <summary>A new RoseObject has no target vase.</summary>
        [Test]
        public void RoseObject_DefaultTargetIsNull()
        {
            go = new GameObject("rose");
            RoseObject rose = go.AddComponent<RoseObject>();
            Assert.IsTrue(rose.TargetVase == null);
        }

        /// <summary>The serialized field is a string named vaseTypeId. Renaming it would break saved scenes.</summary>
        [Test]
        public void VaseObject_SerializedFieldNameIsVaseTypeId()
        {
            go = new GameObject("vase");
            VaseObject vase = go.AddComponent<VaseObject>();
            SerializedProperty p = new SerializedObject(vase).FindProperty("vaseTypeId");
            Assert.IsNotNull(p);
            Assert.AreEqual(SerializedPropertyType.String, p.propertyType);
        }

        /// <summary>The serialized field is an object reference named targetVase. Renaming it would break saved scenes.</summary>
        [Test]
        public void RoseObject_SerializedFieldNameIsTargetVase()
        {
            go = new GameObject("rose");
            RoseObject rose = go.AddComponent<RoseObject>();
            SerializedProperty p = new SerializedObject(rose).FindProperty("targetVase");
            Assert.IsNotNull(p);
            Assert.AreEqual(SerializedPropertyType.ObjectReference, p.propertyType);
        }

        /// <summary>VaseObject and RoseObject can each be added to an object only once.</summary>
        [Test]
        public void BothComponents_DisallowMultiple()
        {
            Assert.IsTrue(Attribute.IsDefined(typeof(VaseObject), typeof(DisallowMultipleComponent)));
            Assert.IsTrue(Attribute.IsDefined(typeof(RoseObject), typeof(DisallowMultipleComponent)));
        }
    }
}