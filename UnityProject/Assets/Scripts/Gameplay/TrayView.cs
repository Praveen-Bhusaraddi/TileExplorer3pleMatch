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
        private Vector3 trayTileScale = new Vector3(0.68f, 0.68f, 0.68f);

        private readonly Dictionary<int, TileView> viewsById = new Dictionary<int, TileView>(TrayModel.Capacity);

        public Vector3 TrayTileScale => trayTileScale;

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
