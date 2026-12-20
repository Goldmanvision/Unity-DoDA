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

        [TearDown]
        public void TearDown()
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void VaseObject_DefaultTypeIdIsEmpty()
        {
            go = new GameObject("vase");
            VaseObject vase = go.AddComponent<VaseObject>();
            Assert.AreEqual(string.Empty, vase.VaseTypeId);
        }

        [Test]
        public void RoseObject_DefaultTargetIsNull()
        {
            go = new GameObject("rose");
            RoseObject rose = go.AddComponent<RoseObject>();
            Assert.IsTrue(rose.TargetVase == null);
        }

        [Test]
        public void VaseObject_SerializedFieldNameIsVaseTypeId()
        {
            go = new GameObject("vase");
            VaseObject vase = go.AddComponent<VaseObject>();
            SerializedProperty p = new SerializedObject(vase).FindProperty("vaseTypeId");
            Assert.IsNotNull(p);
            Assert.AreEqual(SerializedPropertyType.String, p.propertyType);
        }

        [Test]
        public void RoseObject_SerializedFieldNameIsTargetVase()
        {
            go = new GameObject("rose");
            RoseObject rose = go.AddComponent<RoseObject>();
            SerializedProperty p = new SerializedObject(rose).FindProperty("targetVase");
            Assert.IsNotNull(p);
            Assert.AreEqual(SerializedPropertyType.ObjectReference, p.propertyType);
        }

        [Test]
        public void BothComponents_DisallowMultiple()
        {
            Assert.IsTrue(Attribute.IsDefined(typeof(VaseObject), typeof(DisallowMultipleComponent)));
            Assert.IsTrue(Attribute.IsDefined(typeof(RoseObject), typeof(DisallowMultipleComponent)));
        }
    }
}