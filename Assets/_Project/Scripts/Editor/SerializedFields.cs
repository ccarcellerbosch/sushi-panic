using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace SushiPanic.Editor
{
    /// <summary>
    /// Sets private serialized fields from the builders, the way the inspector would. Runtime classes keep their
    /// fields private and need no setters that only editor code would call.
    /// </summary>
    internal static class SerializedFields
    {
        public static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            Property(serialized, field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            Property(serialized, field).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            Property(serialized, field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Property(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets a field on each element of a serialized array of plain classes, such as <c>_chains[i]._mesh</c>.</summary>
        public static void SetInEach(Object target, string arrayField, string elementField, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = Property(serialized, arrayField);
            if (array.arraySize != values.Length)
            {
                throw new InvalidOperationException($"{target.name}.{arrayField} has {array.arraySize} elements, {values.Length} values given.");
            }

            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i).FindPropertyRelative(elementField)
                    ?? throw new InvalidOperationException($"{arrayField} elements have no field '{elementField}'.");
                element.objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Property(SerializedObject serialized, string field) =>
            serialized.FindProperty(field)
            ?? throw new InvalidOperationException($"{serialized.targetObject.GetType().Name} has no serialized field '{field}'.");
    }
}
