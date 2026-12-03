using System.Collections.Generic;
using TileExplorer.Tiles;
using TileExplorer.Tray;
using UnityEngine;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Visual controller for the 7-slot 3D bottom tray bar.
    /// </summary>
    public sealed class TrayView : MonoBehaviour
    {
        public const float SlotSpacingX = 0.72f;

        [SerializeField]
        private Transform[] slotAnchors = new Transform[TrayModel.Capacity];

        [SerializeField]
        private RectTransform[] uiSlotRects = new RectTransform[TrayModel.Capacity];

        [SerializeField]
        private Canvas uiDockCanvas;

        [SerializeField]
        private Vector3 trayTileScale = new Vector3(0.68f, 0.68f, 0.68f);

        private readonly Dictionary<int, TileView> viewsById = new Dictionary<int, TileView>(TrayModel.Capacity);
        private int lastScreenW = -1;
        private int lastScreenH = -1;
        private float lastFov = -1f;
        private Vector3 lastCamPos;
        private Vector3 lastSlot0UiPos;

        public Vector3 TrayTileScale
        {
            get
            {
                EnsureAlignedToUiIfNeeded();
                return trayTileScale;
            }
        }

        private void Awake()
        {
            ConfigureDefaultAnchorsIfMissing();
        }

        private void Start()
        {
            SyncSlotAnchorsToUi(Camera.main);
        }

        private void LateUpdate()
        {
            EnsureAlignedToUiIfNeeded();
        }

        public void EnsureAlignedToUiIfNeeded()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 slot0Pos = uiSlotRects != null && uiSlotRects.Length > 0 && uiSlotRects[0] != null
                ? uiSlotRects[0].position
                : Vector3.zero;

            if (lastScreenW == Screen.width
                && lastScreenH == Screen.height
                && Mathf.Approximately(lastFov, cam.fieldOfView)
                && (cam.transform.position - lastCamPos).sqrMagnitude < 0.0001f
                && (slot0Pos - lastSlot0UiPos).sqrMagnitude < 0.0001f)
            {
                return;
            }

            SyncSlotAnchorsToUi(cam);
        }

        public void SyncSlotAnchorsToUi(Camera cam = null)
        {
            ConfigureDefaultAnchorsIfMissing();
            if (cam == null)
            {
                cam = Camera.main;
            }

            if (cam == null || uiSlotRects == null || uiSlotRects.Length < TrayModel.Capacity)
            {
                return;
            }

            if (uiDockCanvas == null && uiSlotRects[0] != null)
            {
                uiDockCanvas = uiSlotRects[0].GetComponentInParent<Canvas>();
            }

            Camera uiCam = null;
            if (uiDockCanvas != null && uiDockCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                uiCam = uiDockCanvas.worldCamera != null ? uiDockCanvas.worldCamera : cam;
            }

            // Align tray orientation straight-on to the camera plane so tray tiles sit upright without trapezoid tilt.
            Quaternion straightTrayRot = Quaternion.LookRotation(cam.transform.up, -cam.transform.forward);
            transform.rotation = straightTrayRot;

            var dockPlane = new Plane(cam.transform.forward, cam.transform.position + cam.transform.forward * 11.5f);
            bool alignedAny = false;
            float measuredWorldWidth = 0f;
            float measuredWorldHeight = 0f;

            for (int i = 0; i < TrayModel.Capacity; i++)
            {
                RectTransform slotRect = uiSlotRects[i];
                if (slotRect == null || !slotRect.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Rect localRect = slotRect.rect;
                Vector3 worldCenter = slotRect.TransformPoint(localRect.center);
                Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(uiCam, worldCenter);
                Ray ray = cam.ScreenPointToRay(screenPt);

                if (dockPlane.Raycast(ray, out float enter) && enter > 0.1f)
                {
                    slotAnchors[i].position = ray.GetPoint(enter);
                    alignedAny = true;

                    if (measuredWorldWidth <= 0f)
                    {
                        Vector3 leftWorld = slotRect.TransformPoint(new Vector3(localRect.xMin, localRect.center.y, 0f));
                        Vector3 rightWorld = slotRect.TransformPoint(new Vector3(localRect.xMax, localRect.center.y, 0f));
                        Vector3 bottomWorld = slotRect.TransformPoint(new Vector3(localRect.center.x, localRect.yMin, 0f));
                        Vector3 topWorld = slotRect.TransformPoint(new Vector3(localRect.center.x, localRect.yMax, 0f));
                        Ray leftRay = cam.ScreenPointToRay(RectTransformUtility.WorldToScreenPoint(uiCam, leftWorld));
                        Ray rightRay = cam.ScreenPointToRay(RectTransformUtility.WorldToScreenPoint(uiCam, rightWorld));
                        Ray bottomRay = cam.ScreenPointToRay(RectTransformUtility.WorldToScreenPoint(uiCam, bottomWorld));
                        Ray topRay = cam.ScreenPointToRay(RectTransformUtility.WorldToScreenPoint(uiCam, topWorld));
                        if (dockPlane.Raycast(leftRay, out float lEnter)
                            && dockPlane.Raycast(rightRay, out float rEnter)
                            && dockPlane.Raycast(bottomRay, out float bEnter)
                            && dockPlane.Raycast(topRay, out float tEnter))
                        {
                            measuredWorldWidth = Vector3.Distance(leftRay.GetPoint(lEnter), rightRay.GetPoint(rEnter));
                            measuredWorldHeight = Vector3.Distance(bottomRay.GetPoint(bEnter), topRay.GetPoint(tEnter));
                        }
                    }
                }
            }

            if (alignedAny)
            {
                if (measuredWorldWidth > 0.05f && measuredWorldHeight > 0.05f)
                {
                    float fitW = measuredWorldWidth / 1.07f;
                    float fitH = measuredWorldHeight / 1.26f;
                    float uniform = Mathf.Clamp(Mathf.Min(fitW, fitH), 0.64f, 0.94f);
                    trayTileScale = new Vector3(uniform, uniform, uniform);
                }

                lastScreenW = Screen.width;
                lastScreenH = Screen.height;
                lastFov = cam.fieldOfView;
                lastCamPos = cam.transform.position;
                lastSlot0UiPos = uiSlotRects[0] != null ? uiSlotRects[0].position : Vector3.zero;

                foreach (TileView tileView in viewsById.Values)
                {
                    if (tileView != null)
                    {
                        tileView.transform.rotation = straightTrayRot;
                        tileView.transform.localScale = trayTileScale;
                    }
                }
            }
        }

        public void ConfigureDefaultAnchorsIfMissing()
        {
            if (slotAnchors == null || slotAnchors.Length != TrayModel.Capacity)
            {
                slotAnchors = new Transform[TrayModel.Capacity];
            }

            for (int i = 0; i < TrayModel.Capacity; i++)
            {
                if (slotAnchors[i] != null)
                {
                    continue;
                }

                var slotGo = new GameObject($"TraySlot_{i:D2}");
                slotGo.transform.SetParent(transform, false);
                float offsetX = (i - (TrayModel.Capacity - 1) * 0.5f) * SlotSpacingX;
                slotGo.transform.localPosition = new Vector3(offsetX, 0.06f, 0f);
                slotAnchors[i] = slotGo.transform;
            }
        }

        public Vector3 GetSlotWorldPosition(int slotIndex)
        {
            EnsureAlignedToUiIfNeeded();
            int clamped = Mathf.Clamp(slotIndex, 0, TrayModel.Capacity - 1);
            if (slotAnchors != null && clamped < slotAnchors.Length && slotAnchors[clamped] != null)
            {
                return slotAnchors[clamped].position;
            }

            float offsetX = (clamped - (TrayModel.Capacity - 1) * 0.5f) * SlotSpacingX;
            return transform.position + new Vector3(offsetX, 0.06f, 0f);
        }

        public void RegisterTileView(TileView view)
        {
            if (view != null)
            {
                viewsById[view.InstanceId] = view;
            }
        }

        public bool TryTakeTileView(int instanceId, out TileView view)
        {
            if (viewsById.TryGetValue(instanceId, out view))
            {
                viewsById.Remove(instanceId);
                return true;
            }

            return false;
        }

        public void SyncAllSlotPositions(IReadOnlyList<TrayEntry> entries, float duration = 0.14f, int skipInstanceId = -1)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                int id = entries[i].InstanceId;
                if (id == skipInstanceId || !viewsById.TryGetValue(id, out TileView view) || view == null)
                {
                    continue;
                }

                view.AnimateMoveTo(
                    GetSlotWorldPosition(i),
                    transform.rotation,
                    trayTileScale,
                    duration,
                    0f);
            }
        }

        public void ClearAll(System.Action<TileView> releaseToPool)
        {
            foreach (TileView view in viewsById.Values)
            {
                if (view != null)
                {
                    releaseToPool?.Invoke(view);
                }
            }

            viewsById.Clear();
        }
    }
}
