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
			[HideInInspector]
			public bool enableHover;
			[HideInInspector]
			public bool enablePosition;

			[SerializeField]
			private TargetGraphic graphic;
			[SerializeField]
			private TargetState normal;
			[SerializeField]
			[ShowIf(nameof(enableHover), true)]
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
				enableHover = true;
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
				if (ValidateState(state))
				{
					TargetState target = GetTarget(state);

					if (transition.Start(target, true))
					{
						Apply(graphic, target);
					}
				}
			}

			public void ApplyState(InteractionState state)
			{
				if (ValidateState(state))
				{
					TargetState target = GetTarget(state);

					Apply(graphic, target);
				}
			}

			private bool ValidateState(InteractionState state)
			{
				return state != InteractionState.Hover || enableHover;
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

				if (enablePosition)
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

			public void ToggleHover()
			{
				enableHover = !enableHover;
			}

			public void TogglePosition()
			{
				enablePosition = !enablePosition;

				normal.enablePosition = enablePosition;
				hover.enablePosition = enablePosition;
				pressed.enablePosition = enablePosition;
			}

			#endregion

		}

		[Serializable]
		private struct TargetState : ITransitionable<TargetState>
		{
			[HideInInspector]
			public bool enablePosition;

			public Color color;
			[ShowIf(nameof(enablePosition), true)]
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
		[Tooltip("Responsive components of the button\n\nUI colors multiply with Graphic.color instead of replacing it. This can avoid calling Graphic.Rebuild(), which is expensive")]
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
		public event Action onEnd;
		public event Action onRelease;
		public event Action onCancel;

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

					onEnd?.Invoke();
					onCancel?.Invoke();
				}
			}

			void OnRelease()
			{
				SetState(InteractionState.Normal);

				onEnd?.Invoke();
				onRelease?.Invoke();

				if (isCurrent) onClick?.Invoke();
				else onCancel?.Invoke();
			}

			void OnCancel()
			{
				SetState(InteractionState.Normal);

				onEnd?.Invoke();
				onCancel?.Invoke();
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
		private static void InitContextMenu() => EditorUtilities.InitContextMenu<Button, Target>(OnContextMenu);

		private static void OnContextMenu(GenericMenu menu, SerializedProperty property, Button button, Target target)
		{
			menu.AddItem(new GUIContent("Enable Hover"), target.enableHover, ToggleHover);
			menu.AddItem(new GUIContent("Enable Position"), target.enablePosition, TogglePosition);

			void ToggleHover() => Record(target.ToggleHover, "Toggle Hover");
			
			void TogglePosition() => Record(target.TogglePosition, "Toggle Position");

			void Record(Action action, string description)
			{
				CoreUtilities.RecordUndo(button, action + Update, description);

				void Update()
				{
					EditorUtility.SetDirty(property.serializedObject.targetObject);
					ActiveEditorTracker.sharedTracker.ForceRebuild();
				}
			}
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

		// ----------------------------------------------------------------------------------------------------

		#region Target

		[CustomPropertyDrawer(typeof(Target))]
		private class TargetDrawer : PropertyDrawer
		{
			public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
			{
				return EditorGUI.GetPropertyHeight(property, true);
			}

			public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
			{
				label.tooltip = "Right-click to toggle hover & position";

				EditorGUI.PropertyField(position, property, label, true);
			}
		}

		#endregion

#endif

		#endregion

	}
}