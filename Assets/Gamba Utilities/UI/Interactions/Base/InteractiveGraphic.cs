using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace GambaUtilities.UI
{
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