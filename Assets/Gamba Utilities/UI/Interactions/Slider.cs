using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEditor;

namespace GambaUtilities.UI
{
	using Editor;

	[ExecuteAlways]
	public class Slider : InteractiveGraphic
	{

		#region Structures

		#region Target Group

		[Flags]
		private enum TargetSelection
		{
			Track = 1,
			Fill = 2,
			Handle = 4
		}

		[Serializable]
		private struct TargetGroup
		{
			[SerializeField, HideInInspector]
			private Preview preview;

			[SerializeField]
			private TargetSelection selection;
			[SerializeField]
			private Target track;
			[SerializeField]
			private Target fill;
			[SerializeField]
			private Target handle;

			private bool interactions;

			#region Default

			public static TargetGroup Default
			{
				get
				{
					TargetGroup group = new TargetGroup()
					{
						track = Target.Default,
						fill = Target.Default,
						handle = Target.Default,
						interactions = true
					};

					return group;
				}
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region States

			public void SetState(InteractionState state)
			{
				track.SetState(state);
				fill.SetState(state);
				handle.SetState(state);
			}

			public void ApplyState(InteractionState state)
			{
				track.ApplyState(state);
				fill.ApplyState(state);
				handle.ApplyState(state);
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Update

			public void Update(bool interactions)
			{
				UpdateInteractions(interactions);
				UpdateTargets();
			}

			private void UpdateInteractions(bool interactions)
			{
				if (!interactions && this.interactions)
				{
					SetState(InteractionState.Normal);
				}

				this.interactions = interactions;
			}

			private void UpdateTargets()
			{
				track.Update();
				fill.Update();
				handle.Update();
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Editor

			public void EditorUpdate(TargetGraphic track, TargetGraphic fill, TargetGraphic handle, Preview preview)
			{
				this.track.EditorUpdate(track, selection, TargetSelection.Track);
				this.fill.EditorUpdate(fill, selection, TargetSelection.Fill);
				this.handle.EditorUpdate(handle, selection, TargetSelection.Handle);
				this.preview.Update(preview, ApplyState);
			}

			#endregion

		}

		[Serializable]
		private struct Target
		{
			[SerializeField, HideInInspector]
			private TargetGraphic graphic;
			[SerializeField, HideInInspector]
			private TargetSelection selection;
			[SerializeField, HideInInspector]
			private TargetSelection key;
			[SerializeField, HideInInspector]
			private bool enableHover;

			[SerializeField]
			private Color normal;
			[SerializeField]
			[ShowIf(nameof(enableHover), true)]
			private Color hover;
			[SerializeField]
			private Color pressed;
			[SerializeField]
			[Min(0)]
			private float duration;

			[SerializeField, HideInInspector]
			private Transition<Color> transition;

			public const string enableHoverName = nameof(enableHover);

			public bool IsSelected => selection.HasFlagNonAlloc(key);

			#region Default

			public static Target Default => new Target()
			{
				enableHover = true,
				normal = Color.white,
				hover = Color.white,
				pressed = Color.white,
				duration = 0.1f,
				transition = new Transition<Color>()
			};

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region States

			public void SetState(InteractionState state)
			{
				if (ValidateState(state))
				{
					Color color = GetColor(state);

					if (transition.Start(color))
					{
						graphic.SetColor(color);
					}
				}
			}

			public void ApplyState(InteractionState state)
			{
				if (ValidateState(state))
				{
					Color color = GetColor(state);

					graphic.SetColor(color);
				}
			}

			private bool ValidateState(InteractionState state)
			{
				return IsSelected && (state != InteractionState.Hover || enableHover);
			}

			private Color GetColor(InteractionState state)
			{
				return state switch
				{
					InteractionState.None => normal,
					InteractionState.Normal => normal,
					InteractionState.Hover => hover,
					InteractionState.Pressed => pressed,
					_ => throw new InvalidCastException()
				};
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Update

			public void Update()
			{
				if (IsSelected && transition.Update(out Color color))
				{
					graphic.SetColor(color);
				}
			}

			#endregion

			// ----------------------------------------------------------------------------------------------------

			#region Editor

			public void EditorUpdate(TargetGraphic graphic, TargetSelection selection, TargetSelection key)
			{
				this.graphic = graphic;
				this.selection = selection;
				this.key = key;

				transition.value = normal;
				transition.duration = duration;
			}

			#endregion

		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Slider State

		private struct SliderState
		{
			private float value;
			private float length;
			private float pivot;
			private float width;

			public SliderState(InteractionSpace space, float value, float length, float pivot, RectTransform rectTransform) : this()
			{
				HasChanged(space, value, length, pivot, rectTransform);
			}

			public bool HasChanged(InteractionSpace space, float value, float length, float pivot, RectTransform rectTransform)
			{
				bool hasChanged = false;

				hasChanged |= HasChanged(ref this.value, value);
				hasChanged |= space == InteractionSpace.World && (HasChanged(ref this.length, length) | HasChanged(ref this.pivot, pivot));
				hasChanged |= rectTransform && HasChanged(ref width, rectTransform.rect.width);

				return hasChanged;
			}

			private bool HasChanged<T>(ref T oldValue, T newValue)
			{
				bool hasChanged = !CoreUtilities.Equals(oldValue, newValue);

				if (hasChanged) oldValue = newValue;

				return hasChanged;
			}
		}

		#endregion

		#endregion

		[Space]
		[SerializeField]
		private InteractionSpace space;
		[SerializeField]
		private TargetInput input;

		[Space]
		[SerializeField]
		private TargetGraphic track;
		[SerializeField]
		private TargetGraphic fill;
		[SerializeField]
		private TargetGraphic handle;

		[Space]
		[SerializeField]
		[Tooltip("Color states configuration for slider targets\n\nUI colors multiply with Graphic.color instead of replacing it. This can avoid calling Graphic.Rebuild(), which is expensive")]
		private TargetGroup targets = TargetGroup.Default;

		[Space]
		[SerializeField]
		[Range(0, 1)]
		private float value;
		[SerializeField]
		[ShowIf(nameof(space), InteractionSpace.World)]
		private float length = 5;
		[SerializeField]
		[ShowIf(nameof(space), InteractionSpace.World)]
		private float pivot = 0.5f;

		[Space]
		[SerializeField]
		private UnityEvent<float> onChange;

		[Space]
		[SerializeField]
		private Preview preview;

		private RectTransform rectTransform;
		private SliderState sliderState;

		private event Action onHoverEnter;
		private event Action onHoverExit;
		private event Action onPress;
		private event Action onEnd;
		private event Action onCancel;
		private event Action onRelease;

		public UnityEvent<float> OnChange => onChange;

		public float Value { get => value; set => SetValue(value); }

		public float Length { get => length; set => SetLength(value); }

		public float Pivot { get => pivot; set => SetPivot(value); }

		#region Init

		protected override void Init()
		{
			InitState();
			InitTargets();
			UpdateSlider();
		}

		private void InitState()
		{
			rectTransform = transform as RectTransform;
			sliderState = new SliderState(space, value, length, pivot, rectTransform);
		}

		private void InitTargets()
		{
			preview.Init();
			targets.ApplyState(InteractionState.Normal);
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Interactions

		public override bool Validate(GameTouch touch)
		{
			return interactable && ValidateUI() && base.Validate(touch);

			bool ValidateUI() => space != InteractionSpace.UI || rectTransform;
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
				targets.SetState(InteractionState.Hover);

				onHoverEnter?.Invoke();
			}

			void OnHoverExit()
			{
				targets.SetState(InteractionState.Normal);

				onHoverExit?.Invoke();
			}

			void OnPress()
			{
				targets.SetState(InteractionState.Pressed);

				ProcessInput(touch.screenPosition);

				onPress?.Invoke();
			}

			void OnHold()
			{
				ProcessInput(touch.screenPosition);
			}

			void OnRelease()
			{
				targets.SetState(InteractionState.Normal);

				onEnd?.Invoke();
				onRelease?.Invoke();
			}

			void OnCancel()
			{
				targets.SetState(InteractionState.Normal);

				onEnd?.Invoke();
				onCancel?.Invoke();
			}
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Processing

		private void ProcessInput(Vector2 screenPosition)
		{
			switch (space)
			{
				case InteractionSpace.UI: ProcessUI(); break;
				case InteractionSpace.World: ProcessWorld(); break;
			}

			void ProcessUI()
			{
				Vector3 position = canvas.ScreenToCanvasPoint(screenPosition);
				float width = rectTransform.rect.width;
				float pivot = rectTransform.pivot.x;

				ProcessValue(position, width, pivot);
			}

			void ProcessWorld()
			{
				Vector3 position = Camera.main.ScreenToWorldPoint(screenPosition);

				ProcessValue(position, length, pivot);
			}
		}

		private void ProcessValue(Vector3 position, float width, float pivot)
		{
			if (width > 0)
			{
				Transform camera = Camera.main.transform;

				Vector3 relativePosition = position - transform.position;
				Vector2 localPosition = camera.InverseTransformVector(relativePosition);
				Vector2 direction = camera.InverseTransformVector(transform.right * transform.lossyScale.x);

				if (direction != Vector2.zero)
				{
					float distance = Vector2.Dot(localPosition, direction) / direction.sqrMagnitude + width * pivot;

					Value = distance / width;
				}
			}
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Values

		private void SetValue(float value) => Set(ref this.value, Mathf.Clamp01(value));

		private void SetLength(float length) => Set(ref this.length, MathUtilities.Ramp(length));

		private void SetPivot(float pivot) => Set(ref this.pivot, Mathf.Clamp01(pivot));

		private void Set(ref float target, float value)
		{
			target = value;

			UpdateChanges();
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Update

		private void LateUpdate()
		{
			if (!Application.isPlaying) UpdateEditor();
			else UpdatePlaymode();
		}

		private void UpdateEditor()
		{
			rectTransform = transform as RectTransform;

			UpdateSlider();
		}

		private void UpdatePlaymode()
		{
			UpdateChanges();

			targets.Update(interactable);
		}

		private void UpdateChanges()
		{
			if (sliderState.HasChanged(space, value, length, pivot, rectTransform))
			{
				UpdateSlider();

				onChange?.Invoke(value);
			}
		}

		private void UpdateSlider()
		{
			switch (space)
			{
				case InteractionSpace.UI: UpdateSliderUI(); break;
				case InteractionSpace.World: UpdateSliderWorld(); break;
			}
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Slider

		#region UI

		private void UpdateSliderUI()
		{
			float width = rectTransform.rect.width;
			float distance = width * value;

			SetLineGraphicUI(track, width);
			SetLineGraphicUI(fill, distance);
			SetPointGraphicUI(handle, distance);
		}

		private void SetLineGraphicUI(TargetGraphic graphic, float distance)
		{
			if (graphic.TryGetTransform(out RectTransform rectTransform))
			{
				SetHorizontalPositionUI(rectTransform, 0, true);
				SetHorizontalSizeUI(rectTransform, distance);
			}
		}

		private void SetPointGraphicUI(TargetGraphic graphic, float distance)
		{
			if (graphic.TryGetTransform(out RectTransform rectTransform))
			{
				SetHorizontalPositionUI(rectTransform, distance, false);
			}
		}

		private void SetHorizontalPositionUI(RectTransform rectTransform, float value, bool setPivot)
		{
			rectTransform.pivot = setPivot ? Vector2.up * rectTransform.pivot.y : rectTransform.pivot;
			rectTransform.anchorMin = Vector2.up * rectTransform.anchorMin.y;
			rectTransform.anchorMax = Vector2.up * rectTransform.anchorMax.y;
			rectTransform.anchoredPosition = new Vector2(value, rectTransform.anchoredPosition.y);
		}

		private void SetHorizontalSizeUI(RectTransform rectTransform, float value)
		{
			rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, value);
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region World

		private void UpdateSliderWorld()
		{
			float distance = length * value;
			float offset = -length * pivot;

			SetLineGraphicWorld(track, length, offset);
			SetLineGraphicWorld(fill, distance, offset);
			SetPointGraphicWorld(handle, distance);
		}

		private void SetLineGraphicWorld(TargetGraphic graphic, float distance, float offset)
		{
			if (graphic.TryGetComponent(out SpriteRenderer sprite))
			{
				SetHorizontalPositionWorld(sprite.transform, distance / 2 + offset);
				SetHorizontalSizeWorld(sprite, sprite.transform, distance);
			}
		}

		private void SetPointGraphicWorld(TargetGraphic graphic, float distance)
		{
			if (graphic.TryGetTransform(out Transform transform))
			{
				SetHorizontalPositionWorld(transform, distance);
			}
		}

		private void SetHorizontalPositionWorld(Transform transform, float value)
		{
			transform.localPosition = new Vector3(value, transform.localPosition.y, transform.localPosition.z);
		}

		private void SetHorizontalSizeWorld(SpriteRenderer sprite, Transform transform, float value)
		{
			transform.localScale = sprite.drawMode == SpriteDrawMode.Simple ? new Vector3(value, transform.localScale.y, 1) : Vector3.one;
			sprite.size = new Vector2(value, sprite.size.y);
		}

		#endregion

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Editor

#if UNITY_EDITOR

		#region General

		private void Reset()
		{
			ResetInput(out space, out input);

			OnValidate();
		}

		protected override void OnValidate()
		{
			base.OnValidate();

			input.EditorUpdate(space);
			track.EditorUpdate(space);
			fill.EditorUpdate(space);
			handle.EditorUpdate(space);

			targets.EditorUpdate(track, fill, handle, preview);

			length = MathUtilities.Ramp(length);
			pivot = Mathf.Clamp01(pivot);
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Context Menu

		[InitializeOnLoadMethod]
		private static void InitContextMenu() => EditorUtilities.InitContextMenu<Slider, Target>(OnContextMenu);

		private static void OnContextMenu(GenericMenu menu, SerializedProperty property)
		{
			SerializedProperty enableHover = property.FindPropertyRelative(Target.enableHoverName);

			menu.AddItem(new GUIContent("Enable Hover"), enableHover.boolValue, ToggleHover);

			void ToggleHover()
			{
				enableHover.boolValue = !enableHover.boolValue;
				enableHover.serializedObject.ApplyModifiedProperties();
			}
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Target Input

		[CustomPropertyDrawer(typeof(TargetInput))]
		private class TargetInputDrawer : DynamicDrawer<InteractionSpace>
		{
			protected override string EnumPropertyName => nameof(TargetInput.space);

			protected override string GetPropertyName(InteractionSpace space) => space switch
			{
				InteractionSpace.UI => nameof(TargetInput.rectTransform),
				InteractionSpace.World => nameof(TargetInput.collider),
				_ => null
			};
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Target

		[CustomPropertyDrawer(typeof(Target))]
		private class TargetDrawer : PropertyDrawer
		{
			public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
			{
				return Validate(property) ? EditorGUI.GetPropertyHeight(property, label, true) : -EditorGUIUtility.standardVerticalSpacing;
			}

			public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
			{
				label.tooltip = "Right-click to toggle hover";

				if (Validate(property)) EditorGUI.PropertyField(position, property, label, true);
			}

			private bool Validate(SerializedProperty property)
			{
				return property.TryGetValueOfType(out Target colorTarget) && colorTarget.IsSelected;
			}
		}

		#endregion

#endif

		#endregion

	}
}