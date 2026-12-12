using System;
using UnityEngine;
using UnityEditor;

namespace GambaUtilities
{

#if UNITY_EDITOR

	/// <summary> <see cref="PropertyDrawer"/> that displays a different child property of the targeted type depending on a value of type <typeparamref name="E"/>, which must also be stored and serialized as a child property of the targeted type. </summary>
	public abstract class DynamicDrawer<E> : PropertyDrawer
		where E : Enum
	{
		/// <summary> Name of the <see langword="enum"/> property used to select the target property. </summary>
		protected abstract string EnumPropertyName { get; }

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			E enumValue = GetEnumValue(property);
			string name = GetPropertyName(enumValue);

			return name.HasContent() ? base.GetPropertyHeight(property, label) : -EditorGUIUtility.standardVerticalSpacing;
		}

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			E enumValue = GetEnumValue(property);
			string name = GetPropertyName(enumValue);
			bool dynamicLabel = IsDynamicLabel(property);

			DrawProperty(position, property, name, dynamicLabel ? null : label);
		}

		private E GetEnumValue(SerializedProperty property)
		{
			SerializedProperty enumProperty = property.FindPropertyRelative(EnumPropertyName);

			return CoreUtilities.Convert<int, E>(enumProperty.intValue);
		}

		/// <summary> Selects the child property to be displayed. </summary>
		/// <returns> Name of the selected property, or either <see langword="null"/> or empty to display nothing. </returns>
		protected abstract string GetPropertyName(E enumValue);

		/// <summary> Determines whether the label should display the name of the selected child property rather than the name of the main property. </summary>
		protected virtual bool IsDynamicLabel(SerializedProperty property) => false;

		private void DrawProperty(Rect position, SerializedProperty property, string name, GUIContent label)
		{
			if (name.HasContent())
			{
				SerializedProperty target = property.FindPropertyRelative(name);
				EditorGUI.PropertyField(position, target, label);
			}
		}
	}

#endif

}