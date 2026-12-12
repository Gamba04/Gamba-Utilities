using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEditor;

namespace GambaUtilities.UI
{
	using Editor;

	public class Button : InteractiveGraphic
	{

		#region Target

		[Serializable]
		private class Target : SerializableElement
		{
			[SerializeField, HideInInspector]
			public bool overridePosition;

			[SerializeField]
			private TargetGraphic graphic;
			[SerializeField]
			private TargetState normal;
			[SerializeField]
			private TargetState hover;
			[SerializeField]
			private TargetState pressed;
			[SerializeField]
			[Min(0)]
			private float duration;

			[SerializeField, HideInInspector]
			private Transition<TargetState> transition = new Transition<TargetState>();

			private bool interactions = true;

			#region Init

			public Target() => Init();

			public override void Init()
			{
				normal = TargetState.Default;
				hover = TargetState.Default;
				pressed = TargetState.Default;
				duration = 0.1f;
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region States

			public void SetState(InteractionState state)
			{
				TargetState target = GetTarget(state);

				if (transition.Start(target, true))
				{
					Apply(graphic, target);
				}
			}

			public void ApplyState(InteractionState state)
			{
				TargetState target = GetTarget(state);

				Apply(graphic, target);
			}

			private TargetState GetTarget(InteractionState state)
			{
				return state switch
				{
					InteractionState.None => TargetState.Default,
					InteractionState.Normal => normal,
					InteractionState.Hover => hover,
					InteractionState.Pressed => pressed,
					_ => throw new InvalidCastException()
				};
			}

			private void Apply(TargetGraphic graphic, TargetState state)
			{
				graphic.SetColor(state.color);
				graphic.SetScale(state.scale);

				if (state.overridePosition)
				{
					graphic.SetLocalPosition(state.position);
				}
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Update

			public void Update(bool interactions)
			{
				UpdateInteractions(interactions);
				UpdateTransition();
			}

			private void UpdateInteractions(bool interactions)
			{
				if (!interactions && this.interactions)
				{
					transition.Start(normal, true);
				}

				this.interactions = interactions;
			}

			private void UpdateTransition()
			{
				if (transition.Update(out TargetState state))
				{
					Apply(graphic, state);
				}
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Editor

			public void EditorUpdate(int index, InteractionSpace space, InteractionState preview)
			{
				UpdateValues(index, space);
				ApplyState(preview);
			}

			private void UpdateValues(int index, InteractionSpace space)
			{
				name = $"Target {index + 1}";

				graphic.EditorUpdate(space, true);

				transition.value = normal;
				transition.duration = duration;
			}

			public void TogglePosition()
			{
				overridePosition = !overridePosition;

				normal.overridePosition = overridePosition;
				hover.overridePosition = overridePosition;
				pressed.overridePosition = overridePosition;
			}

			#endregion

		}

		[Serializable]
		private struct TargetState : ITransitionable<TargetState>
		{
			[HideInInspector]
			public bool overridePosition;

			public Color color;
			[ShowIf(nameof(overridePosition), true)]
			public Vector2 position;
			public Vector2 scale;

			public static TargetState Default => new TargetState(Color.white, Vector2.zero, Vector2.one);

			public TargetState(Color color, Vector2 position, Vector2 scale) : this()
			{
				this.color = color;
				this.position = position;
				this.scale = scale;
			}

			public TargetState Lerp(TargetState a, TargetState b, float t) => new TargetState
			(
				color: Color.LerpUnclamped(a.color, b.color, t),
				position: Vector2.LerpUnclamped(a.position, b.position, t),
				scale: Vector2.LerpUnclamped(a.scale, b.scale, t)
			);

			public bool Equals(TargetState state) => (color, position, scale) == (state.color, state.position, state.scale);
		}

		#endregion

		[Space]
		[SerializeField]
		private InteractionSpace space;
		[SerializeField]
		private TargetInput input;

		[Space]
		[SerializeField]
		[Tooltip("Right-click to toggle position")]
		private List<Target> targets;

		[Space]
		[SerializeField]
		private UnityEvent onClick;

		[Space]
		[SerializeField]
		private InteractionState preview;

		public event Action onHoverEnter;
		public event Action onHoverExit;
		public event Action onPress;
		public event Action onAbort;

		public UnityEvent OnClick => onClick;

		#region Init

		protected override void Init()
		{
			preview = InteractionState.None;
			targets.ForEach(target => target.ApplyState(InteractionState.Normal));
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Interactions

		public override bool Validate(GameTouch touch)
		{
			return interactable && base.Validate(touch);
		}

		public override bool Overlap(Vector2 screenPosition)
		{
			return OverlapInput(screenPosition, space, input);
		}

		public override void ReceiveTouch(GameTouch touch, bool isInitial, bool isCurrent)
		{
			if (isInitial || touch.IsHover)
			{
				switch (touch.state)
				{
					case TouchState.HoverEnter: OnHoverEnter(); break;
					case TouchState.HoverExit: OnHoverExit(); break;
					case TouchState.Press: OnPress(); break;
					case TouchState.Hold: OnHold(); break;
					case TouchState.Release: OnRelease(); break;
					case TouchState.Cancel: OnCancel(); break;
				}
			}

			void OnHoverEnter()
			{
				SetState(InteractionState.Hover);

				onHoverEnter?.Invoke();
			}

			void OnHoverExit()
			{
				SetState(InteractionState.Normal);

				onHoverExit?.Invoke();
			}

			void OnPress()
			{
				SetState(InteractionState.Pressed);

				onPress?.Invoke();
			}

			void OnHold()
			{
				if (!isCurrent)
				{
					SetState(InteractionState.Normal);

					Discard(touch);

					onAbort?.Invoke();
				}
			}

			void OnRelease()
			{
				SetState(InteractionState.Normal);

				if (isCurrent) onClick?.Invoke();
				else onAbort?.Invoke();
			}

			void OnCancel()
			{
				SetState(InteractionState.Normal);
			}

			void SetState(InteractionState state)
			{
				foreach (Target target in targets)
				{
					target.SetState(state);
				}
			}
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Update

		private void Update()
		{
			foreach (Target target in targets)
			{
				target.Update(interactable);
			}
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Editor

#if UNITY_EDITOR

		#region General

		private void Reset()
		{
			ResetInput(out space, out input);

			targets = new List<Target>() { new Target() };

			OnValidate();
		}

		protected override void OnValidate()
		{
			base.OnValidate();

			input.EditorUpdate(space);

			UpdateTargets();
		}

		private void UpdateTargets()
		{
			targets.ForEach((target, index) => target.EditorUpdate(index, space, preview));
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Context Menu

		[InitializeOnLoadMethod]
		private static void InitContextMenu()
		{
			EditorApplication.contextualPropertyMenu += OnContextMenu;
		}

		private static void OnContextMenu(GenericMenu menu, SerializedProperty property)
		{
			if (Validate(property, out Target target))
			{
				menu.AddItem(new GUIContent("Override Position"), target.overridePosition, TogglePosition);
			}

			void TogglePosition() => Button.TogglePosition(property, target);
		}

		private static bool Validate(SerializedProperty property, out Target target)
		{
			target = null;

			bool isValid = true

			&& property.serializedObject.targetObject.GetType() == typeof(Button)
			&& property.type == nameof(Target)
			&& !property.isArray
			&& property.TryGetValueOfType(out target);

			return isValid;
		}

		private static void TogglePosition(SerializedProperty property, Target target)
		{
			target.TogglePosition();

			EditorUtility.SetDirty(property.serializedObject.targetObject);
			ActiveEditorTracker.sharedTracker.ForceRebuild();
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Interaction State

		[CustomPropertyDrawer(typeof(InteractionState))]
		private class InteractionStateDrawer : PropertyDrawer
		{
			public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
			{
				EditorGUI.PropertyField(position, property, label);

				DrawButton(position, property);
			}

			private void DrawButton(Rect position, SerializedProperty property)
			{
				position.x = EditorGUIUtility.labelWidth - 2;
				position.width = 20;

				if (GUI.Button(position, GUIContent.none, GUIStyle.none)) Refresh(property);

				GUIContent content = new GUIContent("↻", "Refresh");
				GUIStyle style = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };

				EditorGUI.LabelField(position, content, style);
			}

			private void Refresh(SerializedProperty property)
			{
				if (property.serializedObject.targetObject is Button button)
				{
					button.OnValidate();

					EditorApplication.QueuePlayerLoopUpdate();
				}
			}
		}

		#endregion

#endif

		#endregion

	}
}