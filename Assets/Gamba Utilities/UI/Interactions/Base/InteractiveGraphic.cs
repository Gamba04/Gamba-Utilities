using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace GambaUtilities.UI
{
	using Editor;

	[SelectionBase]
	[DisallowMultipleComponent]
	[HideMonoScript]
	public abstract class InteractiveGraphic : TouchReceiver
	{

		#region Structures

		protected enum InteractionSpace
		{
			UI,
			World
		}

		protected enum InteractionState
		{
			None,
			Normal,
			Hover,
			Pressed
		}

		[Serializable]
		protected struct TargetInput
		{
			[HideInInspector]
			public InteractionSpace space;

			public RectTransform rectTransform;
			public Collider2D collider;

			public void EditorUpdate(InteractionSpace space)
			{
				this.space = space;
			}
		}

		[Serializable]
		protected struct TargetGraphic
		{
			[SerializeField, HideInInspector]
			private InteractionSpace space;
			[SerializeField, HideInInspector]
			private bool dynamicLabel;

			[SerializeField]
			private Graphic graphic;
			[SerializeField]
			private SpriteRenderer sprite;

			#region Values

			public void SetColor(Color color)
			{
				switch (space)
				{
					case InteractionSpace.UI: if (graphic) graphic.canvasRenderer.SetColor(color); break;
					case InteractionSpace.World: if (sprite) sprite.color = color; break;
				}
			}

			public void SetLocalPosition(Vector2 position)
			{
				switch (space)
				{
					case InteractionSpace.UI: if (graphic) graphic.rectTransform.anchoredPosition = position; break;
					case InteractionSpace.World: if (sprite) sprite.transform.localPosition = position.WithDepth(sprite.transform.localPosition.z); break;
				}
			}

			public void SetScale(Vector2 scale)
			{
				if (TryGetTransform(out Transform transform))
				{
					transform.localScale = scale.GetScale2D();
				}
			}

			public bool TryGetTransform<T>(out T transform)
				where T : Transform
			{
				return TryGetComponent(out Component component) ? transform = component.transform as T : transform = null;
			}

			public bool TryGetComponent<C>(out C component)
				where C : Component
			{
				return component = space switch
				{
					InteractionSpace.UI => graphic as C,
					InteractionSpace.World => sprite as C,
					_ => null
				};
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Editor

#if UNITY_EDITOR

			/// <param name="dynamicLabel"> Ignores the default label and displays a dynamic label of the internal fields. </param>
			public void EditorUpdate(InteractionSpace space, bool dynamicLabel = false)
			{
				this.space = space;
				this.dynamicLabel = dynamicLabel;
			}

			[CustomPropertyDrawer(typeof(TargetGraphic), true)]
			private class TargetGraphicDrawer : DynamicDrawer<InteractionSpace>
			{
				protected override string EnumPropertyName => nameof(space);

				protected override bool IsDynamicLabel(SerializedProperty property)
				{
					return property.FindPropertyRelative(nameof(dynamicLabel)).boolValue;
				}

				protected override string GetPropertyName(InteractionSpace space) => space switch
				{
					InteractionSpace.UI => nameof(graphic),
					InteractionSpace.World => nameof(sprite),
					_ => null
				};
			}

#endif

			#endregion

		}

		[Serializable]
		protected struct Preview
		{
			[SerializeField]
			private InteractionState state;

			#region Values

			public Preview(InteractionState state) => this.state = state;

			public static implicit operator Preview(InteractionState state) => new Preview(state);

			public static implicit operator InteractionState(Preview preview) => preview.state;

			public static implicit operator bool(Preview preview) => preview.state > InteractionState.None;

			public static bool operator ==(Preview a, Preview b) => a.Equals(b);

			public static bool operator !=(Preview a, Preview b) => !a.Equals(b);

			public override bool Equals(object obj) => obj is Preview preview && preview.state == state;

			public override int GetHashCode() => base.GetHashCode();

			public void Init()
			{
				if (Application.isPlaying)
				{
					state = InteractionState.None;
				}
			}

			/// <summary> Updates the preview with a new value, and calls <paramref name="applyState"/> if appropiate. </summary>
			/// <remarks> This method is intended to be called on a hidden cached preview, triggered from <see langword="OnValidate"/>. </remarks>
			public void Update(Preview preview, Action<InteractionState> applyState)
			{
				if (preview || this)
				{
					applyState(preview);
				}

				this = preview;
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Editor

#if UNITY_EDITOR

			[CustomPropertyDrawer(typeof(Preview))]
			private class PreviewDrawer : PropertyDrawer
			{
				public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
				{
					SerializedProperty state = property.FindPropertyRelative(nameof(Preview.state));
					InteractiveGraphic graphic = property.serializedObject.targetObject as InteractiveGraphic;

					DrawState(position, state, label);
					DrawButton(position, property, graphic);
				}

				private void DrawState(Rect position, SerializedProperty state, GUIContent label)
				{
					EditorGUI.PropertyField(position, state, label);
				}

				private void DrawButton(Rect position, SerializedProperty property, InteractiveGraphic graphic)
				{
					GUI.enabled = property.GetValueOfType<Preview>();

					position.x = EditorGUIUtility.labelWidth;
					position.width = 20;

					if (GUI.Button(position, GUIContent.none, GUIStyle.none)) Refresh(graphic);

					GUIContent content = new GUIContent("↻", "Refresh");
					GUIStyle style = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };

					EditorGUI.LabelField(position, content, style);

					GUI.enabled = true;
				}

				private void Refresh(InteractiveGraphic graphic)
				{
					graphic.OnValidate();

					EditorApplication.QueuePlayerLoopUpdate();
				}
			}

#endif

			#endregion

		}

		#endregion

		public bool interactable = true;

		#region Input

		protected bool OverlapInput(Vector2 screenPosition, InteractionSpace space, TargetInput input)
		{
			return space switch
			{
				InteractionSpace.UI => OverlapUI(),
				InteractionSpace.World => OverlapWorld(),
				_ => false
			};

			bool OverlapUI() => input.rectTransform && canvas && this.OverlapUI(screenPosition, input.rectTransform, canvas);

			bool OverlapWorld() => input.collider && Overlap3D(screenPosition, input.collider);
		}

		protected void ResetInput(out InteractionSpace space, out TargetInput input)
		{
			space = transform is RectTransform ? InteractionSpace.UI : InteractionSpace.World;
			input = new TargetInput()
			{
				space = space,
				rectTransform = transform as RectTransform,
				collider = GetComponent<Collider2D>()
			};
		}

		#endregion

	}
}