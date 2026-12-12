#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace Nile
{
    /// <summary>Runs deterministic, isolated CombatBridge checks without changing scenes or saved progress.</summary>
    public static class CombatBridgeDiagnostics
    {
        [MenuItem("Tools/Guardians of the Nile/Diagnostics/Validate Combat Bridge")]
        private static void ValidateCombatBridge()
        {
            try
            {
                CombatSnapshot empty = CombatBridge.BuildSnapshot(new GameSaveData());
                Require(empty.TotalTroops == 0 && empty.armyAttack == 0 && empty.armyDefence == 0,
                    "An empty save must produce an empty army.");
                Require(empty.watchtowerLevel == 0 && empty.towerDamageMultiplier == 1.0,
                    "An empty save must not invent tower or hero bonuses.");

                var sample = new GameSaveData
                {
                    buildings = new[]
                    {
                        new BuildingSave { type = BuildingType.CityWall, level = 2 },
                        new BuildingSave { type = BuildingType.Watchtower, level = 1 }
                    },
                    troops = new[]
                    {
                        new TroopSave { type = TroopType.TempleSpears, tier = 1, count = 10, wounded = 4 }
                    },
                    heroes = new[]
                    {
                        new HeroSave { id = "hero_01", level = 20, recruited = true, assignedToArmy = true, assignedToWall = true }
                    },
                    research = new[]
                    {
                        new ResearchSave { id = "spear_drill", level = 1 },
                        new ResearchSave { id = "wall_masonry", level = 2 }
                    }
                };
                CombatSnapshot snapshot = CombatBridge.BuildSnapshot(sample);
                Require(snapshot.TotalTroops == 10 && snapshot.troops.Count == 1,
                    "The army snapshot must include living troops and exclude wounded troops.");
                RequireNear(snapshot.armyAttack, 1247.75, 0.01, "Spear attack must include tier, research, and assigned-hero bonuses.");
                RequireNear(snapshot.armyDefence, 1890.0, 0.01, "Spear defence must include the unlocked hero skill.");
                RequireNear(snapshot.armyHealth, 8500.0, 0.01, "Spear health must use the selected tier and living count.");
                RequireNear(snapshot.wallDamageReduction, 0.28, 0.0001, "Wall mitigation must combine wall, masonry, and hero bonuses.");
                RequireNear(snapshot.towerDamageMultiplier, 1.05, 0.0001, "A wall-assigned hero must strengthen tower damage.");

                var capped = new GameSaveData
                {
                    buildings = new[] { new BuildingSave { type = BuildingType.CityWall, level = 100 } },
                    research = new[] { new ResearchSave { id = "wall_masonry", level = 100 } }
                };
                RequireNear(CombatBridge.BuildSnapshot(capped).wallDamageReduction, 0.80, 0.0001,
                    "Wall mitigation must respect its configured safety cap.");

                Debug.Log("CombatBridge diagnostics passed: empty-state, army stats, assignments, research, and caps.");
                EditorUtility.DisplayDialog("Combat Bridge checks passed",
                    "All isolated CombatBridge checks passed. This does not replace a full game Play Mode test.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Combat Bridge checks failed", exception.Message, "OK");
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void RequireNear(double actual, double expected, double tolerance, string message)
        {
            if (Math.Abs(actual - expected) > tolerance)
                throw new InvalidOperationException(message + " Expected " + expected + ", got " + actual + ".");
        }
    }
}
#endif
