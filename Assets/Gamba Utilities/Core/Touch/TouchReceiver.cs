using System.Collections.Generic;
using UnityEngine;

namespace GambaUtilities
{
	using Internal;

	/// <summary> Base class for detection of mouse or touch interactions. </summary>
	public abstract class TouchReceiver : MonoBehaviour
	{
		[SerializeField, HideInInspector]
		protected Canvas canvas;

		private sbyte? currentTouch;
		private HashSet<sbyte> discarded;

		/// <summary> Allow multiple touches to interact with this object simultaneously. </summary>
		/// <remarks> For single-touch systems such as buttons, it is recommended to leave this as default. </remarks>
		protected virtual bool MultiTouch => false;

		#region Init

		private void Start()
		{
			InitDiscarded();
			Init();
		}

		private void InitDiscarded()
		{
			int capacity = TouchManager.MaxTouches;

			discarded = new HashSet<sbyte>(new sbyte[capacity]);
			discarded.Clear();
		}

		protected virtual void Init() { }

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Registration

		private void OnEnable() => TouchManager.Register(this);

		private void OnDisable() => TouchManager.Unregister(this);

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Interactions

		public void PreValidate(GameTouch touch)
		{
			if (touch.IsFinished)
			{
				discarded.Remove(touch);
			}
		}

		/// <summary> Checks if the object is currently available for interactions. </summary>
		/// <remarks> Default implementation contains single-touch and discard validations. </remarks>
		public virtual bool Validate(GameTouch touch)
		{
			return ValidateSingleTouch() && ValidateDiscard();

			bool ValidateSingleTouch() => MultiTouch || !currentTouch.HasValue || currentTouch == touch;

			bool ValidateDiscard() => !discarded.Contains(touch);
		}

		/// <summary> Checks if the object is overlapped by <paramref name="screenPosition"/>. </summary>
		public abstract bool Overlap(Vector2 screenPosition);

		public void PreReceiveTouch(GameTouch touch)
		{
			currentTouch = !touch.IsFinished ? touch : (sbyte?)null;
		}

		/// <summary> Receives an update of a <paramref name="touch"/> that is currently or has interacted with this object. </summary>
		/// <param name="isInitial"> Indicates whether this object was overlapped by the <paramref name="touch"/> when it was initially pressed (if it has been). </param>
		/// <param name="isCurrent"> Indicates whether this object is currently being overlapped by the <paramref name="touch"/>. </param>
		public abstract void ReceiveTouch(GameTouch touch, bool isInitial, bool isCurrent);

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Utilities

		#region Overlap

		/// <summary> Checks if <paramref name="collider"/> is overlapped by the world-converted <paramref name="screenPosition"/>. </summary>
		protected bool Overlap2D(Vector2 screenPosition, Collider2D collider) => Overlap2D(screenPosition, collider, Camera.main);

		/// <summary> Checks if <paramref name="collider"/> is overlapped by the world-converted <paramref name="screenPosition"/>. </summary>
		/// <param name="camera"> Custom world-conversion camera. </param>
		protected bool Overlap2D(Vector2 screenPosition, Collider2D collider, Camera camera)
		{
			Vector3 worldPosition = camera.ScreenToWorldPoint(screenPosition);

			return collider.OverlapPoint(worldPosition);
		}

		/// <summary> Checks if <paramref name="collider"/> is overlapped by the 2D-world-converted <paramref name="screenPosition"/> at the <paramref name="collider"/>'s plane. </summary>
		/// <remarks> This method is very similar to <see cref="Overlap2D(Vector2, Collider2D)"/> and is still highly efficient while being able to detect <see cref="Collider2D"/>s from a rotated camera perspective. </remarks>
		protected bool Overlap3D(Vector2 screenPosition, Collider2D collider) => Overlap3D(screenPosition, collider, Camera.main);

		/// <summary> Checks if <paramref name="collider"/> is overlapped by the 2D-world-converted <paramref name="screenPosition"/> at the <paramref name="collider"/>'s plane. </summary>
		/// <param name="camera"> Custom world-conversion camera. </param>
		/// <remarks> This method is very similar to <see cref="Overlap2D(Vector2, Collider2D, Camera)"/> and is still highly efficient while being able to detect <see cref="Collider2D"/>s from a rotated camera perspective. </remarks>
		protected bool Overlap3D(Vector2 screenPosition, Collider2D collider, Camera camera)
		{
			Ray ray = camera.ScreenPointToRay(screenPosition);

			float depth = collider.transform.position.z - ray.origin.z;
			float distance = depth / ray.direction.z;

			if (distance >= 0)
			{
				Vector2 position = ray.GetPoint(distance);

				return collider.OverlapPoint(position);
			}

			return false;
		}

		/// <summary> Checks if <paramref name="collider"/> is intersected by the ray-converted <paramref name="screenPosition"/>. </summary>
		protected bool Overlap3D(Vector2 screenPosition, Collider collider) => Overlap3D(screenPosition, collider, Mathf.Infinity, Camera.main);

		/// <summary> Checks if <paramref name="collider"/> is intersected by the ray-converted <paramref name="screenPosition"/>. </summary>
		/// <param name="distance"> Max distance from the camera. </param>
		protected bool Overlap3D(Vector2 screenPosition, Collider collider, float distance) => Overlap3D(screenPosition, collider, distance, Camera.main);

		/// <summary> Checks if <paramref name="collider"/> is intersected by the ray-converted <paramref name="screenPosition"/>. </summary>
		/// <param name="camera"> Custom ray-conversion camera. </param>
		protected bool Overlap3D(Vector2 screenPosition, Collider collider, Camera camera) => Overlap3D(screenPosition, collider, Mathf.Infinity, camera);

		/// <summary> Checks if <paramref name="collider"/> is intersected by the ray-converted <paramref name="screenPosition"/>. </summary>
		/// <param name="distance"> Max distance from the <paramref name="camera"/>. </param>
		/// <param name="camera"> Custom ray-conversion camera. </param>
		protected bool Overlap3D(Vector2 screenPosition, Collider collider, float distance, Camera camera)
		{
			Ray ray = camera.ScreenPointToRay(screenPosition);

			return collider.Raycast(ray, out _, distance);
		}

		/// <summary> Assumes that <see cref="Component.transform"/> is a <see cref="RectTransform"/> and checks if it is overlapped by <paramref name="screenPosition"/>. </summary>
		protected bool OverlapUI(Vector2 screenPosition) => OverlapUI(screenPosition, (RectTransform)transform);

		/// <summary> Assumes that <see cref="Component.transform"/> is a <see cref="RectTransform"/> and checks if it is overlapped by <paramref name="screenPosition"/>. </summary>
		/// <param name="canvas"> Custom canvas to be based on. </param>
		protected bool OverlapUI(Vector2 screenPosition, Canvas canvas) => OverlapUI(screenPosition, (RectTransform)transform, canvas);

		/// <summary> Checks if <paramref name="rectTransform"/> is overlapped by <paramref name="screenPosition"/>. </summary>
		protected bool OverlapUI(Vector2 screenPosition, RectTransform rectTransform) => rectTransform.ContainsScreenPoint(screenPosition);

		/// <summary> Checks if <paramref name="rectTransform"/> is overlapped by <paramref name="screenPosition"/>. </summary>
		/// <param name="canvas"> Custom canvas to be based on. </param>
		protected bool OverlapUI(Vector2 screenPosition, RectTransform rectTransform, Canvas canvas) => rectTransform.ContainsScreenPoint(screenPosition, canvas);

		/// <summary> Checks if <paramref name="collider"/> is overlapped by the canvas-converted <paramref name="screenPosition"/>. </summary>
		/// <remarks> It is not recommended to use this variant for UI detection, unless a custom <paramref name="collider"/> shape is necessary. </remarks>
		protected bool OverlapUI(Vector2 screenPosition, Collider2D collider) => OverlapUI(screenPosition, collider, UIUtilities.Canvas);

		/// <summary> Checks if <paramref name="collider"/> is overlapped by the canvas-converted <paramref name="screenPosition"/>. </summary>
		/// <remarks> It is not recommended to use this variant for UI detection, unless a custom <paramref name="collider"/> shape is necessary. </remarks>
		/// <param name="canvas"> Custom conversion canvas. </param>
		protected bool OverlapUI(Vector2 screenPosition, Collider2D collider, Canvas canvas)
		{
			Vector3 canvasPosition = canvas.ScreenToCanvasPoint(screenPosition);

			return collider.OverlapPoint(canvasPosition);
		}

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Other

		protected void Discard(GameTouch touch)
		{
			if (!touch.IsHover)
			{
				discarded.Add(touch);
			}
		}

		#endregion

		#endregion

		// ----------------------------------------------------------------------------------------------------

		#region Editor

#if UNITY_EDITOR

		/// <remarks> Default implementation contains parent <see cref="Canvas"/> caching. </remarks>
		protected virtual void OnValidate()
		{
			UpdateCanvas();
		}

		protected void UpdateCanvas()
		{
			if (IsRectTransform() && !IsCached()) canvas = GetComponentInParent<Canvas>();

			bool IsRectTransform() => transform is RectTransform;

			bool IsCached() => canvas && transform.IsChildOf(canvas.transform);
		}

#endif

		#endregion

	}
}