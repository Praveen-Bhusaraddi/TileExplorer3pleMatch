using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TileExplorer.Tiles
{
    /// <summary>
    /// Handles cross-platform touch and mouse pointer taps on 3D prototype tiles via Unity Input System.
    /// </summary>
    public sealed class PrototypeTileTapInput : MonoBehaviour
    {
        [SerializeField]
        private Camera targetCamera;

        [SerializeField]
        private LayerMask tileLayerMask = ~0;

        [SerializeField]
        private TMP_Text statusLabel;

        private readonly RaycastHit[] raycastBuffer = new RaycastHit[1];
        private InputAction pointerPressAction;
        private InputAction pointerPositionAction;
        private int totalTapCount;

        public event Action<TileVisualPrototype, int> TileTapped;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            pointerPressAction = new InputAction("TileTapPress", InputActionType.Button, "<Pointer>/press");
            pointerPositionAction = new InputAction("TileTapPosition", InputActionType.Value, "<Pointer>/position");
        }

        private void OnEnable()
        {
            pointerPressAction?.Enable();
            pointerPositionAction?.Enable();
        }

        private void OnDisable()
        {
            pointerPressAction?.Disable();
            pointerPositionAction?.Disable();
        }

        private void Update()
        {
            if (pointerPressAction != null && pointerPressAction.WasPressedThisFrame())
            {
                HandlePointerPressed();
            }
        }

        private void OnDestroy()
        {
            pointerPressAction?.Dispose();
            pointerPositionAction?.Dispose();
        }

        private void HandlePointerPressed()
        {
            if (targetCamera == null || pointerPositionAction == null)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector2 screenPosition = pointerPositionAction.ReadValue<Vector2>();
            Ray ray = targetCamera.ScreenPointToRay(screenPosition);

            int hitCount = Physics.RaycastNonAlloc(ray, raycastBuffer, 100f, tileLayerMask, QueryTriggerInteraction.Ignore);
            if (hitCount == 0)
            {
                return;
            }

            TileVisualPrototype tile = raycastBuffer[0].collider.GetComponentInParent<TileVisualPrototype>();
            if (tile == null)
            {
                return;
            }

            totalTapCount++;
            tile.TriggerTapFeedback();
            TileTapped?.Invoke(tile, totalTapCount);

            if (statusLabel != null)
            {
                statusLabel.text = $"Tapped tile [{tile.TileCode}]  |  Total taps: {totalTapCount}";
            }
        }
    }
}
