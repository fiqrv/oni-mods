using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ObjectCloner;
using ProcGen;

namespace GiantPlanet
{
    /// <summary>
    /// Adds one Classic style start with every planet on its star map: Marinea plus the 28 planets that are
    /// not starts, at their normal sizes, one of every harvestable space POI, and the Demolior impact.
    /// </summary>
    public static class GrandTour
    {
        public const string ClusterId = "dlc5::clusters/GiantPlanetMarineaGrandTour";

        private const string SourceCluster = "dlc5::clusters/AquaticClassicCluster";
        private const string StartWorld = "dlc5::worlds/AquaticClassicAsteroid";
        private const string TeleporterWorld = "expansion1::worlds/MediumSwampy";
        private const string CopyPrefix = "GiantPlanetTour";
        private const string StringKey = "STRINGS.CLUSTER_NAMES.GIANT_PLANET_MARINEA_TOUR.";

        private const int Rings = 14;
        private const int TeleporterRing = 3;
        private const int FirstOuterRing = 4;

        private static readonly string[] Dlcs = { "EXPANSION1_ID", "DLC2_ID", "DLC4_ID", "DLC5_ID" };

        // AquaticCluster and the Minnow tag come with the source. DemoliorImperative shows the impact difficulty
        // setting and the goal of destroying it. The other two lock the DLC fragment options, which are all included already.
        private static readonly string[] ExtraTags = { "DemoliorImperative", "PrehistoricCluster", "CeresCluster" };

        private static readonly string[] OtherWorlds =
        {
            "expansion1::worlds/MediumForestyRadioactiveVanillaWarpPlanet",
            "expansion1::worlds/MediumForestyWasteland",
            "expansion1::worlds/MediumRadioactiveVanillaWarpPlanet",
            "expansion1::worlds/MediumSandyRadioactiveVanillaWarpPlanet",
            "expansion1::worlds/MediumSandySwamp",
            "expansion1::worlds/IdealLandingSite",
            "expansion1::worlds/MetalHeavyLandingSite",
            "expansion1::worlds/SwampyLandingSite",
            "expansion1::worlds/OilRichWarpTarget",
            "expansion1::worlds/WarpOilySandySwamp",
            "expansion1::worlds/WarpOilySwamp",
            "expansion1::worlds/MiniBadlands",
            "expansion1::worlds/MiniFlipped",
            "expansion1::worlds/MiniForestFrozen",
            "expansion1::worlds/MiniMetallicSwampy",
            "expansion1::worlds/MiniRadioactiveOcean",
            "expansion1::worlds/TundraMoonlet",
            "expansion1::worlds/MarshyMoonlet",
            "expansion1::worlds/NiobiumMoonlet",
            "expansion1::worlds/MooMoonlet",
            "expansion1::worlds/WaterMoonlet",
            "expansion1::worlds/RegolithMoonlet",
            "dlc2::worlds/MiniShatteredGeoAsteroid",
            "dlc2::worlds/MiniShatteredWarpAsteroid",
            "dlc2::worlds/MixingCeresAsteroid",
            "dlc4::worlds/MixingPrehistoricAsteroid",
            "dlc5::worlds/MixingAquaticAsteroid",
        };

        private static readonly string[] Harvestables =
        {
            "CarbonAsteroidField", "MetallicAsteroidField", "SatelliteField", "RockyAsteroidField", "InterstellarIceField",
            "OrganicMassField", "IceAsteroidField", "GasGiantCloud", "ChlorineCloud", "GildedAsteroidField",
            "GlimmeringAsteroidField", "HeliumCloud", "OilyAsteroidField", "OxidizedAsteroidField", "SaltyAsteroidField",
            "FrozenOreField", "ForestyOreField", "SwampyOreField", "SandyOreField", "RadioactiveGasCloud",
            "RadioactiveAsteroidField", "OxygenRichAsteroidField", "InterstellarOcean", "DLC2CeresField", "DLC2CeresOreField",
            "DLC4PrehistoricMixingField", "DLC4PrehistoricOreField", "DLC5AquaticMixingField", "DLC5AquaticOreField",
        };

        /// <summary>Call before any planet is resized: the copies keep the normal sizes.</summary>
        public static bool CopyWorlds()
        {
            Dictionary<string, ProcGen.World> cache = SettingsCache.worlds.worldCache;
            List<string> needed = OtherWorlds.Append(TeleporterWorld).Append(StartWorld).ToList();
            List<string> missing = needed.Where(w => !cache.ContainsKey(w)).ToList();
            if (missing.Count > 0 || !SettingsCache.clusterLayouts.clusterCache.ContainsKey(SourceCluster))
            {
                Debug.Log($"[GiantPlanet] The 29 planet start needs Spaced Out! and the Frosty, Prehistoric and Aquatic packs; not adding it. Missing: {string.Join(", ", missing)}");
                return false;
            }

            foreach (string name in needed)
            {
                ProcGen.World copy = SerializingCloner.Copy(cache[name]);
                copy.filePath = CopyName(name);
                if (name == StartWorld)
                    copy.seasons.Add("LargeImpactor");
                else if (name != TeleporterWorld)
                    RemoveTeleporters(copy);
                cache[copy.filePath] = copy;
            }
            return true;
        }

        /// <summary>Call after resizing, so the sizer never sees this star map.</summary>
        public static void AddCluster()
        {
            ClusterLayout cluster = SerializingCloner.Copy(SettingsCache.clusterLayouts.clusterCache[SourceCluster]);
            Strings.Add(StringKey + "NAME", "Marinea Grand Tour");
            Strings.Add(StringKey + "DESCRIPTION", "Start on Marinea with 28 other planets to reach, one of every harvestable space field, and Demolior on its way.\n\n<i>Added by Giant Planet. Keep the mod on to play this colony.</i>");
            cluster.filePath = ClusterId;
            cluster.name = StringKey + "NAME";
            cluster.description = StringKey + "DESCRIPTION";
            cluster.requiredDlcIds = Dlcs;
            cluster.menuOrder = 100;
            cluster.numRings = Rings;
            cluster.clusterTags.AddRange(ExtraTags);
            Traverse.Create(cluster).Property("coordinatePrefix").SetValue("V-TOUR-C");

            WorldPlacement start = cluster.worldPlacements[cluster.startWorldIndex];
            start.world = CopyName(StartWorld);
            start.buffer = 1;
            cluster.worldPlacements = new List<WorldPlacement> { start, Place(TeleporterWorld, TeleporterRing, TeleporterRing) };
            cluster.worldPlacements[1].locationType = WorldPlacement.LocationType.InnerCluster;
            cluster.worldPlacements.AddRange(OtherWorlds.Select(w => Place(w, FirstOuterRing, Rings - 1)));
            cluster.startWorldIndex = 0;

            // Keep the source's artifact sites and Temporal Tear, where Demolior comes from.
            cluster.poiPlacements.RemoveAll(p => p.pois.Any(poi => poi.StartsWith("HarvestableSpacePOI_")));
            foreach (string poi in Harvestables)
            {
                var placement = new SpaceMapPOIPlacement { numToSpawn = 1, guarantee = true, allowedRings = new MinMaxI(2, Rings - 1) };
                Traverse.Create(placement).Property("pois").SetValue(new List<string> { "HarvestableSpacePOI_" + poi });
                cluster.poiPlacements.Add(placement);
            }

            SettingsCache.clusterLayouts.clusterCache[ClusterId] = cluster;
            Debug.Log($"[GiantPlanet] Added the Marinea Grand Tour start with {cluster.worldPlacements.Count} planets");
        }

        /// <summary>"dlc2::worlds/Name" becomes "dlc2::worlds/GiantPlanetTourName", so the game still finds the DLC it belongs to.</summary>
        private static string CopyName(string world) => world.Replace("worlds/", "worlds/" + CopyPrefix);

        public static bool IsTourWorld(string world) => world != null && world.Contains("worlds/" + CopyPrefix);

        private static WorldPlacement Place(string world, int minRing, int maxRing) => new WorldPlacement
        {
            world = CopyName(world),
            worldMixing = new WorldPlacement.WorldMixing(),
            allowedRings = new MinMaxI(minRing, maxRing),
            buffer = 1,
        };

        /// <summary>
        /// A teleporter goes to whichever other planet with a receiver the game finds first, so only one planet
        /// besides the start may have them, as in the game's own maps.
        /// </summary>
        private static void RemoveTeleporters(ProcGen.World world)
        {
            foreach (ProcGen.World.TemplateSpawnRules rule in world.worldTemplateRules)
                rule.names?.RemoveAll(n => n.Contains("poi/warp/"));
            world.worldTemplateRules.RemoveAll(r => r.names != null && r.names.Count == 0);
        }
    }
}
