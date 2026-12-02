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

        public static void Set(Object target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            Property(serialized, field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Reads a reference another builder set, such as a row's button, without a getter on the runtime class.</summary>
        public static T Get<T>(Object target, string field) where T : Object =>
            Property(new SerializedObject(target), field).objectReferenceValue as T
            ?? throw new InvalidOperationException($"{target.name}.{field} holds no {typeof(T).Name}.");

        public static Object[] GetAll(Object target, string field)
        {
            SerializedProperty property = Property(new SerializedObject(target), field);
            var values = new Object[property.arraySize];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = property.GetArrayElementAtIndex(i).objectReferenceValue;
            }

            return values;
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

        public static void Set(Object target, string field, int[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Property(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).intValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Set(Object target, string field, UnityEngine.Color[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Property(serialized, field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).colorValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets an array field on each element of a serialized array of plain classes, such as <c>_chains[i]._models</c>.</summary>
        public static void SetInEach(Object target, string arrayField, string elementField, Object[][] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = ElementsOf(serialized, target, arrayField, values.Length);
            for (int i = 0; i < values.Length; i++)
            {
                SerializedProperty element = Relative(array, i, arrayField, elementField);
                element.arraySize = values[i].Length;
                for (int j = 0; j < values[i].Length; j++)
                {
                    element.GetArrayElementAtIndex(j).objectReferenceValue = values[i][j];
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Sets a field on each element of a serialized array of plain classes, such as <c>_pieces[i]._prefab</c>.</summary>
        public static void SetInEach(Object target, string arrayField, string elementField, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = ElementsOf(serialized, target, arrayField, values.Length);
            for (int i = 0; i < values.Length; i++)
            {
                Relative(array, i, arrayField, elementField).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty ElementsOf(SerializedObject serialized, Object target, string arrayField, int count)
        {
            SerializedProperty array = Property(serialized, arrayField);
            if (array.arraySize != count)
            {
                throw new InvalidOperationException($"{target.name}.{arrayField} has {array.arraySize} elements, {count} values given.");
            }

            return array;
        }

        private static SerializedProperty Relative(SerializedProperty array, int index, string arrayField, string elementField) =>
            array.GetArrayElementAtIndex(index).FindPropertyRelative(elementField)
            ?? throw new InvalidOperationException($"{arrayField} elements have no field '{elementField}'.");

        private static SerializedProperty Property(SerializedObject serialized, string field) =>
            serialized.FindProperty(field)
            ?? throw new InvalidOperationException($"{serialized.targetObject.GetType().Name} has no serialized field '{field}'.");
    }
}
