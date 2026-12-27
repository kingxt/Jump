using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BlazeRush.Configs
{
    [Serializable]
    public class GameConfigRoot
    {
        public float schemaVersion;
        public string gameTitle;
        public List<RunnerConfig> runnersRoster;
        public PhysicsConstants physicsConstants;
        public List<LevelConfig> levels;
    }

    [Serializable]
    public class RunnerConfig
    {
        public string id;
        public string name;
        public string title;
        public string unlock;
        public string perk;
    }

    [Serializable]
    public class PhysicsConstants
    {
        public float canvasWidthU = 360f;
        public float canvasHeightU = 640f;
        public float gravityU = 1400f;
        public float terminalFallSpeedU = 1150f;
        public float baseBounceSpeedU = 860f;
        public float minCordLengthU = 44f;
        public float defaultMaxCordLengthU = 180f;
        public float maxTiltDeg = 35f;
        public float sweetSpotRatio = 0.08f; // Per side, measured along the cord.
        public float sweetSpotMinHalfWidthU = 5f;
        public float sweetSpotMaxHalfWidthU = 10f;
        public float perfectSpeedMultiplier = 1.30f;
        public float shortLineMaxBonus = 0.25f;
        public float wallKickRestitution = 0.65f;
        public float jetWingSupernovaSpeedU = 2200f;
        public float jetWingSupernovaDurationSec = 1.80f;
        public float overdriveSpeedU = 2000f;
        public float overdriveDurationSec = 2.50f;
        public float chaserMaxRubberbandLagU = 1100f;
    }

    [Serializable]
    public class LevelConfig
    {
        public int id;
        public int chapter;
        public string name;
        public string difficultyStars;
        public string trackArchetype;
        public string trackArchetypeLabel;
        public float minCorridorWidthU = 324f;
        public float maxCordLengthU = 180f;
        public float targetHeightU = 18000f;
        public int targetHeightMeters = 1800;
        public float chaserBaseSpeedU = 160f;
        public float midCheckpointY = 0f;
        public int domeArmorLayers = 2;
        public float sssTimeLimitSec = 24f;
        public string signatureHazards;
        public string designFocus;
        public List<float> brittleRockLayersY;
        public List<WindZoneConfig> windZones;
        public List<HazardConfig> hazards;
    }

    [Serializable]
    public class WindZoneConfig
    {
        public float yStart;
        public float yEnd;
        public float vxWind;
        public float updraftMultiplier = 1.0f;
    }

    [Serializable]
    public class HazardConfig
    {
        public string id;
        public float y;
        public float x;
        public string type;
        public string label;
        public bool smashableOnPerfect = true;
    }

    /// <summary>
    /// Loads StreamingAssets/level_config.json (or falls back to Level 1 defaults if missing).
    /// </summary>
    public static class ConfigLoader
    {
        public const float U_TO_WORLD = 0.02f; // 1 Unity Meter = 50 logical units u (360u -> 7.2m width)
        public const float WORLD_TO_U = 50.0f;

        public static Vector3 LogicalToWorld(Vector2 posU)
        {
            // Center X=180u maps to World X=0f
            return new Vector3((posU.x - 180f) * U_TO_WORLD, posU.y * U_TO_WORLD, 0f);
        }

        public static Vector2 WorldToLogical(Vector3 worldPos)
        {
            return new Vector2(worldPos.x * WORLD_TO_U + 180f, worldPos.y * WORLD_TO_U);
        }

        public static GameConfigRoot LoadFromStreamingAssets()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "level_config.json");
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                GameConfigRoot parsed = JsonUtility.FromJson<GameConfigRoot>(json);
                if (parsed != null && parsed.levels != null && parsed.levels.Count > 0)
                {
                    return parsed;
                }
            }
            return CreateFallbackPhase1Config();
        }

        public static GameConfigRoot CreateFallbackPhase1Config()
        {
            return new GameConfigRoot
            {
                schemaVersion = 2.1f,
                gameTitle = "赤焰冲顶 (Blaze Rush)",
                physicsConstants = new PhysicsConstants(),
                runnersRoster = new List<RunnerConfig>
                {
                    new RunnerConfig
                    {
                        id = "kane",
                        name = "凯恩 (Kane)",
                        title = "遗迹夺宝客",
                        unlock = "默认初始角色",
                        perk = "全能均衡标准手感"
                    }
                },
                levels = new List<LevelConfig>
                {
                    new LevelConfig
                    {
                        id = 1,
                        chapter = 1,
                        name = "古庙惊魂",
                        difficultyStars = "★☆☆☆☆",
                        trackArchetype = "WIDE_STRAIGHT",
                        trackArchetypeLabel = "宽谷直道 (324u)",
                        minCorridorWidthU = 324f,
                        maxCordLengthU = 180f,
                        targetHeightU = 18000f,
                        targetHeightMeters = 1800,
                        chaserBaseSpeedU = 160f,
                        midCheckpointY = 0f,
                        domeArmorLayers = 2,
                        sssTimeLimitSec = 22.0f,
                        brittleRockLayersY = new List<float> { 4500f, 9000f, 13500f }
                    }
                }
            };
        }
    }
}
