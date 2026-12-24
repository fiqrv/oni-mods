using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlueprintMod
{
    internal struct PasteResult
    {
        public int Placed, Existing, Blocked, NotResearched, Unknown;

        public override string ToString()
        {
            var parts = new List<string> { "Placed " + Placed };
            if (Existing > 0) parts.Add(Existing + " already there");
            if (Blocked > 0) parts.Add(Blocked + " blocked");
            if (NotResearched > 0) parts.Add(NotResearched + " not researched");
            if (Unknown > 0) parts.Add(Unknown + " not in this game");
            return string.Join(" · ", parts);
        }
    }

    internal static class BlueprintOps
    {
        /// <summary>Reads every player building whose origin cell is inside the box. Null if there are none.</summary>
        public static Blueprint Capture(int minX, int minY, int maxX, int maxY)
        {
            var bp = new Blueprint();
            foreach (var building in Components.BuildingCompletes.Items)
            {
                if (building == null)
                    continue;
                int cell = Grid.PosToCell(building);
                if (!Grid.IsValidCell(cell) || Grid.WorldIdx[cell] != ClusterManager.Instance.activeWorldId)
                    continue;
                Grid.CellToXY(cell, out int x, out int y);
                if (x < minX || x > maxX || y < minY || y > maxY)
                    continue;
                var def = building.Def;
                var parts = building.GetComponent<Deconstructable>();
                // Ruins and other things the player can't build have no place in a blueprint.
                if (def == null || !def.ShowInBuildMenu || def.Deprecated || parts == null || parts.constructionElements == null)
                    continue;

                var rotatable = building.GetComponent<Rotatable>();
                var facade = building.GetComponent<BuildingFacade>();
                var network = building.GetComponent<IHaveUtilityNetworkMgr>();
                bp.Buildings.Add(new BlueprintBuilding
                {
                    Id = def.PrefabID,
                    X = x - minX,
                    Y = y - minY,
                    Orientation = rotatable != null ? (int)rotatable.GetOrientation() : 0,
                    Materials = parts.constructionElements.Select(t => t.Name).ToList(),
                    Skin = facade != null && !facade.IsOriginal ? facade.CurrentFacade : null,
                    Connections = network != null && building.GetComponent<KAnimGraphTileVisualizer>() != null
                        ? (int)network.GetNetworkManager().GetConnections(cell, true)
                        : (int?)null,
                });
            }
            if (bp.Buildings.Count == 0)
                return null;

            // Trim empty edges.
            int left = bp.Buildings.Min(b => b.X), bottom = bp.Buildings.Min(b => b.Y);
            foreach (var b in bp.Buildings)
            {
                b.X -= left;
                b.Y -= bottom;
            }
            bp.Width = bp.Buildings.Max(b => b.X) + 1;
            bp.Height = bp.Buildings.Max(b => b.Y) + 1;
            return bp;
        }

        /// <summary>Places build orders with the blueprint's bottom left corner at a cell.</summary>
        public static PasteResult Paste(Blueprint bp, int x0, int y0, List<MaterialGroup> groups)
        {
            var result = new PasteResult();
            var priority = Priority();
            foreach (var b in bp.Buildings)
            {
                var def = Assets.GetBuildingDef(b.Id);
                if (def == null)
                {
                    result.Unknown++;
                    continue;
                }
                if (!IsResearched(def))
                {
                    result.NotResearched++;
                    continue;
                }
                int x = x0 + b.X, y = y0 + b.Y, cell = Grid.XYToCell(x, y);
                if (x < 0 || y < 0 || x >= Grid.WidthInCells || y >= Grid.HeightInCells || !Grid.IsValidCell(cell)
                    || Grid.WorldIdx[cell] != ClusterManager.Instance.activeWorldId || !Grid.IsVisible(cell))
                {
                    result.Blocked++;
                    continue;
                }
                if (IsSameThere(def, cell))
                {
                    result.Existing++;
                    continue;
                }

                var orientation = (Orientation)b.Orientation;
                var pos = Grid.CellToPosCBC(cell, def.SceneLayer);
                var order = def.IsValidPlaceLocation(def.BuildingPreview, cell, orientation, out _)
                    ? def.TryPlace(def.BuildingPreview, pos, orientation, MaterialPlan.MaterialsFor(b, def, groups),
                        string.IsNullOrEmpty(b.Skin) ? "DEFAULT_FACADE" : b.Skin)
                    : null;
                if (order == null)
                {
                    result.Blocked++;
                    continue;
                }
                result.Placed++;
                order.GetComponent<Prioritizable>()?.SetMasterPriority(priority);
                if (b.Connections.HasValue)
                {
                    var graph = order.GetComponent<KAnimGraphTileVisualizer>();
                    if (graph != null)
                    {
                        graph.UpdateConnections((UtilityConnections)b.Connections.Value);
                        graph.Refresh();
                    }
                }
            }
            return result;
        }

        private static bool IsSameThere(BuildingDef def, int cell)
        {
            var there = Grid.Objects[cell, (int)def.ObjectLayer];
            var building = there != null ? there.GetComponent<Building>() : null;
            return building != null && building.Def == def && Grid.PosToCell(there) == cell;
        }

        private static bool IsResearched(BuildingDef def) =>
            DebugHandler.InstantBuildMode || Game.Instance.SandboxModeActive || Db.Get().Techs.IsTechItemComplete(def.PrefabID);

        /// <summary>
        /// The build menu can't report its priority until it has been opened once, so fall back to
        /// the tool bar's, then to the game's default.
        /// </summary>
        private static PrioritySetting Priority()
        {
            try
            {
                if (PlanScreen.Instance != null)
                    return PlanScreen.Instance.GetBuildingPriority();
            }
            catch (System.Exception) { }
            try
            {
                if (ToolMenu.Instance != null)
                    return ToolMenu.Instance.PriorityScreen.GetLastSelectedPriority();
            }
            catch (System.Exception) { }
            return new PrioritySetting(PriorityScreen.PriorityClass.basic, 5);
        }
    }
}
