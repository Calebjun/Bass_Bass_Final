using UnityEngine;
using System.Collections.Generic;

namespace RhythmGame.Fishing
{
    /// <summary>
    /// Generates the 5 fish movement patterns at runtime.
    /// No ScriptableObject needed — patterns are built from math.
    /// </summary>
    public static class FishPatternFactory
    {
        public static FishPatternData CreatePattern(FishPatternType type, float startAngle)
        {
            FishPatternData data = ScriptableObject.CreateInstance<FishPatternData>();
            data.patternType = type;
            data.waypoints   = new List<FishWaypoint>();

            switch (type)
            {
                case FishPatternType.Teal:
                    BuildTeal(data, startAngle);
                    break;
                case FishPatternType.Charlie:
                    BuildCharlie(data, startAngle);
                    break;
                case FishPatternType.Butter:
                    BuildButter(data, startAngle);
                    break;
                case FishPatternType.Orange:
                    BuildOrange(data, startAngle);
                    break;
                case FishPatternType.SpeedyMcFast:
                    BuildSpeedyMcFast(data, startAngle);
                    break;
            }

            return data;
        }

        // ── Teal (The Orange Fish): Tutorial fish ────────────────────────────
        // Slow, predictable, gentle arc that rarely changes direction.
        // Straightforward movement — the easiest fish to catch.
        static void BuildTeal(FishPatternData data, float start)
        {
            data.moveSpeed = 100f;
            float step = 25f;
            for (int i = 1; i <= 10; i++)
            {
                data.waypoints.Add(new FishWaypoint
                {
                    angle    = start - step * i,
                    radius   = 1f,
                    duration = 0.7f
                });
            }
        }

        // ── Charlie: Blindfolded maze walker ─────────────────────────────────
        // Slow speed, but sporadic — constantly switching direction like a
        // blindfolded person bumping through a maze.
        static void BuildCharlie(FishPatternData data, float start)
        {
            data.moveSpeed = 140f;
            // Sporadic but with net drift so Charlie actually moves around the circle
            float[] offsets = { -40f, 20f, -55f, 30f, -45f, 15f, -60f, 25f, -50f, 20f, -40f, 35f, -55f, 25f };
            float current = start;
            foreach (float offset in offsets)
            {
                current += offset;
                data.waypoints.Add(new FishWaypoint
                {
                    angle    = current,
                    radius   = 1f,
                    duration = 0.5f
                });
            }
        }

        // ── Butter: Ice-physics slider ───────────────────────────────────────
        // Medium speed, predictable patterns. Smooth long glides with gentle
        // curves — like cold butter sliding in a pan. Slight radius drift
        // adds to the momentum feel.
        static void BuildButter(FishPatternData data, float start)
        {
            data.moveSpeed = 180f;
            float[] angles = { 50f, 100f, 140f, 165f, 175f, 165f, 130f, 80f, 30f, -10f };
            float[] radii  = { 1f, 0.95f, 0.9f, 0.92f, 0.97f, 1f, 0.95f, 0.9f, 0.95f, 1f };
            for (int i = 0; i < angles.Length; i++)
            {
                data.waypoints.Add(new FishWaypoint
                {
                    angle    = start + angles[i],
                    radius   = radii[i],
                    duration = 0.4f
                });
            }
        }

        // ── Orange (The Teal Fish): Anxiety fish ─────────────────────────────
        // Medium speed, extremely sporadic — switches direction constantly.
        // The antithesis of calm; pure nervous energy.
        static void BuildOrange(FishPatternData data, float start)
        {
            data.moveSpeed = 200f;
            float[] offsets = { 20f, -35f, 15f, -25f, 40f, -10f, -30f, 25f, -45f, 35f, -20f, 10f, -40f, 30f };
            float current = start;
            foreach (float offset in offsets)
            {
                current += offset;
                data.waypoints.Add(new FishWaypoint
                {
                    angle    = current,
                    radius   = 1f,
                    duration = 0.3f
                });
            }
        }

        // ── Speedy McFast: Lightning McQueen ─────────────────────────────────
        // Fastest by a LOT. Massive angle jumps with extremely unpredictable
        // direction. Darts wildly across the circle.
        static void BuildSpeedyMcFast(FishPatternData data, float start)
        {
            data.moveSpeed = 350f;
            // Big dashes in one direction then sudden reversal — fast but actually travels
            float[] offsets = { -70f, -50f, 80f, -60f, -40f, 90f, -55f, -65f, 75f, -50f, -45f, 85f };
            float current = start;
            foreach (float offset in offsets)
            {
                current += offset;
                data.waypoints.Add(new FishWaypoint
                {
                    angle    = current,
                    radius   = 1f,
                    duration = 0.25f
                });
            }
        }

        public static FishPatternType GetRandomPattern()
        {
            int count = System.Enum.GetValues(typeof(FishPatternType)).Length;
            return (FishPatternType)Random.Range(0, count);
        }
    }
}
