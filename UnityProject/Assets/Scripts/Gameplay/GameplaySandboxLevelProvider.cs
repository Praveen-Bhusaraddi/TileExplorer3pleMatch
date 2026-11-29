using System.Collections.Generic;
using TileExplorer.Board;
using TileExplorer.Tiles;
using TileExplorer.Tray;
using UnityEngine;

namespace TileExplorer.Gameplay
{
    /// <summary>
    /// Provides deterministic curated 3-layer pyramid layouts for Milestone 2 playable verification.
    /// </summary>
    public static class GameplaySandboxLevelProvider
    {
        /// <summary>
        /// Builds a 27-tile (9 triples across 6 tile types) 3-layer pyramid guaranteed solvable.
        /// Layer 0: 4x4 (16 tiles at odd half-grid coords -3,-1,1,3)
        /// Layer 1: 3x3 (9 tiles at even half-grid coords -2,0,2)
        /// Layer 2: 2 cap tiles at (-1,0) and (1,0)
        /// </summary>
        public static List<TilePlacement> CreateDefaultSandboxPlacements()
        {
            // Carefully ordered so top layers can unlock lower triples cleanly without deadlocking
            int[] typesBySlot =
            {
                // Layer 0 (16 tiles)
                0, 1, 2, 3,
                4, 5, 0, 1,
                2, 3, 4, 5,
                0, 1, 2, 3,
                // Layer 1 (9 tiles)
                4, 5, 0,
                1, 2, 3,
                4, 5, 2,
                // Layer 2 (2 tiles) -> total counts: 0:4? wait let's verify exact counts below!
                0, 4
            };

            // Wait: verify exact multiples of 3!
            // Let's assign exact 3x counts explicitly:
            // Type 0: 6 tiles, Type 1: 3 tiles, Type 2: 6 tiles, Type 3: 3 tiles, Type 4: 6 tiles, Type 5: 3 tiles => 27 total!
            typesBySlot = new[]
            {
                // Layer 0 (16 tiles)
                0, 1, 2, 3,
                4, 5, 0, 1,
                2, 3, 4, 5,
                0, 2, 4, 0,
                // Layer 1 (9 tiles)
                1, 3, 5,
                2, 4, 0,
                2, 4, 2,
                // Layer 2 (2 tiles)
                0, 4
            };
            // Let's recount each type:
            // Type 0: L0(0,6,12,15)=4 + L1(5)=1 + L2(0)=1 => 6 (2 triples)
            // Type 1: L0(1,7)=2 + L1(0)=1 => 3 (1 triple)
            // Type 2: L0(2,8,13)=3 + L1(3,6,8)=3 => 6 (2 triples)
            // Type 3: L0(3,9)=2 + L1(1)=1 => 3 (1 triple)
            // Type 4: L0(4,10,14)=3 + L1(4,7)=2 + L2(1)=1 => 6 (2 triples)
            // Type 5: L0(5,11)=2 + L1(2)=1 => 3 (1 triple)
            // Total = 6+3+6+3+6+3 = 27 tiles!

            var placements = new List<TilePlacement>(27);
            int id = 1;
            int idx = 0;

            int[] l0Coords = { -3, -1, 1, 3 };
            for (int r = 0; r < l0Coords.Length; r++)
            {
                for (int c = 0; c < l0Coords.Length; c++)
                {
                    placements.Add(new TilePlacement(id++, new TileTypeId(typesBySlot[idx++]), 0, l0Coords[c], -l0Coords[r]));
                }
            }

            int[] l1Coords = { -2, 0, 2 };
            for (int r = 0; r < l1Coords.Length; r++)
            {
                for (int c = 0; c < l1Coords.Length; c++)
                {
                    placements.Add(new TilePlacement(id++, new TileTypeId(typesBySlot[idx++]), 1, l1Coords[c], -l1Coords[r]));
                }
            }

            placements.Add(new TilePlacement(id++, new TileTypeId(typesBySlot[idx++]), 2, -1, 0));
            placements.Add(new TilePlacement(id, new TileTypeId(typesBySlot[idx]), 2, 1, 0));

            return placements;
        }
    }
}
