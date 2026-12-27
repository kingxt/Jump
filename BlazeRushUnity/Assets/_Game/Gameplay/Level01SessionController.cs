using System.Collections.Generic;
using BlazeRush.Configs;
using BlazeRush.Core;
using BlazeRush.NativeIOS;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BlazeRush.Gameplay
{
    /// <summary>
    /// Phase 1 Main Gameplay Controller: Level 01 (古庙惊魂) + Character 01 (凯恩 Kane).
    /// Runs 120Hz deterministic fixed step with render interpolation, 45ms Hitstop,
    /// chord-climbing procedural synth audio, plasma cord LineRenderer, and 0.3s hot reset.
    /// </summary>
    public class Level01SessionController : MonoBehaviour
    {
        [Header("Optional Assignable Prefabs")]
        public GameObject kaneHumanoidPrefab;

        private GameConfigRoot _config;
        private LevelConfig _level01;
        private BlazePhysicsEngine _engine;
        private KaneRunnerView _kaneView;
        private Camera _mainCam;

        // Visual scene objects (pooled, 0 runtime GC)
        private ElasticBandView _band;
        private Transform _chaserVisual;
        private Transform _leftWallVisual;
        private Transform _rightWallVisual;
        private Transform _domeVisual;
        private readonly List<GameObject> _rockVisuals = new List<GameObject>();
        private readonly List<GameObject> _crystalVisuals = new List<GameObject>();

        // Input state
        private bool _isDragging;
        private Vector2 _dragStartU;
        private Vector2 _dragCurrU;

        // Timing, Hitstop & Camera Juice
        private float _accumulator;
        private float _hitstopTimer;
        private float _shakeTimer;
        private float _shakeIntensity;
        private float _camBaseZ = -13.5f;
        private float _heartbeatCooldown;
        private string _bannerPopup = "";
        private float _bannerTimer;

        // Procedural Synth Audio (C4 -> E4 -> G4 -> C5)
        private AudioSource _sfxSource;
        private AudioClip _baseToneClip;
        private static readonly int[] ComboSemitones = { 0, 4, 7, 12 };

        [Tooltip("Run the original one-level character preview instead of the v3 game.")]
        public bool previewLevelOnly;

        private void Awake()
        {
            if (!previewLevelOnly)
            {
                enabled = false;
                if (!GetComponent<ClimbSession>()) gameObject.AddComponent<ClimbSession>();
                return;
            }
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;
            Time.fixedDeltaTime = BlazePhysicsEngine.FIXED_DT;

            _config = ConfigLoader.Load();
            _level01 = _config.levels[0];
            _engine = new BlazePhysicsEngine(_config.physicsConstants);
            _engine.OnActionEvent += HandlePhysicsActionEvent;

            SetupCamera();
            SetupSynthAudio();
            SetupArenaVisuals();
            StartOrResetRun();
        }

        private void SetupCamera()
        {
            _mainCam = Camera.main;
            if (_mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                _mainCam = camObj.AddComponent<Camera>();
            }
            _mainCam.clearFlags = CameraClearFlags.SolidColor;
            _mainCam.backgroundColor = new Color(0.05f, 0.07f, 0.12f);
            _mainCam.fieldOfView = 42f; // 42-deg perspective FOV for strong 3D parallax depth!
            _mainCam.transform.position = new Vector3(0f, 5f, _camBaseZ);
            _mainCam.transform.rotation = Quaternion.Euler(-3f, 0f, 0f);

            // Volumetric 3D Three-Point Lighting (Key Light with Soft Shadows + Cool Fill + Warm Lava Bottom Rim!)
            Light existing = FindFirstObjectByType<Light>();
            if (existing != null) Destroy(existing.gameObject);

            GameObject keyObj = new GameObject("3D_KeyLight_WarmSun");
            Light keyLight = keyObj.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.93f, 0.84f);
            keyLight.intensity = 1.45f;
            keyLight.shadows = LightShadows.Soft;
            keyObj.transform.rotation = Quaternion.Euler(36f, -34f, 0f);

            GameObject fillObj = new GameObject("3D_FillLight_CoolTemple");
            Light fillLight = fillObj.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.32f, 0.52f, 0.85f);
            fillLight.intensity = 0.65f;
            fillLight.shadows = LightShadows.None;
            fillObj.transform.rotation = Quaternion.Euler(-20f, 145f, 0f);

            RenderSettings.ambientLight = new Color(0.18f, 0.22f, 0.32f);
        }

        private void SetupSynthAudio()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            // Generate a punchy 140ms synth pluck clip at C4 (261.63 Hz) in memory (zero external wav needed!)
            int sampleRate = 44100;
            int samples = Mathf.RoundToInt(sampleRate * 0.14f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 24f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 261.63f * t) * 0.65f * env
                        + Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.35f * env;
            }
            _baseToneClip = AudioClip.Create("PlasmaPluck", samples, 1, sampleRate, false);
            _baseToneClip.SetData(data, 0);
        }

        private void SetupArenaVisuals()
        {

            // 1. Kane Runner View
            GameObject kaneObj = new GameObject("Runner_01_Kane");
            _kaneView = kaneObj.AddComponent<KaneRunnerView>();
            _kaneView.humanoidModelPrefab = kaneHumanoidPrefab;
            _kaneView.InitializeView();

            // 2. Corridor 3D Stone Walls + Recessed 3D Parallax Temple Pillars (Z-depth parallax!)
            Material wallMat = KaneRunnerView.CreateSafeLitMaterial(new Color(0.15f, 0.19f, 0.28f), 0.1f, 0.35f);
            _leftWallVisual = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _leftWallVisual.name = "TempleWall_Left";
            Destroy(_leftWallVisual.GetComponent<Collider>());
            _leftWallVisual.GetComponent<Renderer>().sharedMaterial = wallMat;

            _rightWallVisual = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            _rightWallVisual.name = "TempleWall_Right";
            Destroy(_rightWallVisual.GetComponent<Collider>());
            _rightWallVisual.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Spawn 3D architectural stone columns & cross-beams in background Z=+1.6m..+2.8m for true 3D depth!
            Transform bgRoot = new GameObject("Temple_3D_DepthArchitecture").transform;
            Material pillarMat = KaneRunnerView.CreateSafeLitMaterial(new Color(0.11f, 0.14f, 0.22f), 0.08f, 0.3f);
            Material brazierMat = KaneRunnerView.CreateSafeLitMaterial(new Color(1.0f, 0.48f, 0.12f), 0.2f, 0.8f, new Color(1.6f, 0.6f, 0.1f));
            for (float py = 4f; py < 365f; py += 9f)
            {
                GameObject pL = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(pL.GetComponent<Collider>());
                pL.transform.SetParent(bgRoot, false);
                pL.transform.position = new Vector3(-2.6f, py, 1.8f);
                pL.transform.localScale = new Vector3(0.85f, 7.2f, 1.1f);
                pL.GetComponent<Renderer>().sharedMaterial = pillarMat;

                GameObject pR = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(pR.GetComponent<Collider>());
                pR.transform.SetParent(bgRoot, false);
                pR.transform.position = new Vector3(2.6f, py, 1.8f);
                pR.transform.localScale = new Vector3(0.85f, 7.2f, 1.1f);
                pR.GetComponent<Renderer>().sharedMaterial = pillarMat;

                GameObject arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(arch.GetComponent<Collider>());
                arch.transform.SetParent(bgRoot, false);
                arch.transform.position = new Vector3(0f, py + 3.6f, 2.2f);
                arch.transform.localScale = new Vector3(6.8f, 0.65f, 0.9f);
                arch.GetComponent<Renderer>().sharedMaterial = pillarMat;

                GameObject torch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(torch.GetComponent<Collider>());
                torch.transform.SetParent(bgRoot, false);
                torch.transform.position = new Vector3((Mathf.RoundToInt(py) % 2 == 0) ? -2.1f : 2.1f, py + 1.2f, 1.2f);
                torch.transform.localScale = Vector3.one * 0.28f;
                torch.GetComponent<Renderer>().sharedMaterial = brazierMat;
            }

            // 3. 3D Guardian Mechanical Chaser Jaws + Glowing Molten Core Light at bottom
            GameObject chaserObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chaserObj.name = "Guardian_ChaserJaws";
            Destroy(chaserObj.GetComponent<Collider>());
            chaserObj.transform.localScale = new Vector3(7.2f, 1.4f, 1.4f);
            chaserObj.GetComponent<Renderer>().sharedMaterial = KaneRunnerView.CreateSafeLitMaterial(new Color(0.78f, 0.14f, 0.14f), 0.45f, 0.65f);
            _chaserVisual = chaserObj.transform;

            GameObject lavaLightObj = new GameObject("Chaser_LavaUpLight");
            lavaLightObj.transform.SetParent(_chaserVisual, false);
            lavaLightObj.transform.localPosition = new Vector3(0f, 1.2f, -0.5f);
            Light lavaLight = lavaLightObj.AddComponent<Light>();
            lavaLight.type = LightType.Point;
            lavaLight.color = new Color(1.0f, 0.28f, 0.08f);
            lavaLight.range = 9.0f;
            lavaLight.intensity = 3.2f;

            // 4. Summit Armored Dome Gate
            GameObject domeObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            domeObj.name = "Summit_ArmoredDome";
            Destroy(domeObj.GetComponent<Collider>());
            domeObj.transform.localScale = new Vector3(6.6f, 0.45f, 0.6f);
            domeObj.GetComponent<Renderer>().sharedMaterial = KaneRunnerView.CreateSafeLitMaterial(new Color(1.0f, 0.72f, 0.12f), 0.75f, 0.8f);
            _domeVisual = domeObj.transform;

            _band = new GameObject("Elastic band").AddComponent<ElasticBandView>();
            _band.transform.SetParent(transform,false);
        }

        public void StartOrResetRun()
        {
            _engine.ResetForLevel(_level01);
            _accumulator = 0f;
            _hitstopTimer = 0f;
            _shakeTimer = 0f;
            _isDragging = false;
            _band.Clear();
            _kaneView.ResetPose();
            _bannerPopup = "01 古庙惊魂 · 在凯恩脚下划短线瞄准金色靶心!";
            _bannerTimer = 2.5f;

            float totalWorldH = _level01.targetHeightU * ConfigLoader.U_TO_WORLD;
            _engine.GetCorridorBounds(0f, out float lx, out float rx);
            _leftWallVisual.position = new Vector3((lx - 180f) * ConfigLoader.U_TO_WORLD - 0.35f, totalWorldH * 0.5f, 0f);
            _leftWallVisual.localScale = new Vector3(0.7f, totalWorldH + 20f, 1.0f);

            _rightWallVisual.position = new Vector3((rx - 180f) * ConfigLoader.U_TO_WORLD + 0.35f, totalWorldH * 0.5f, 0f);
            _rightWallVisual.localScale = new Vector3(0.7f, totalWorldH + 20f, 1.0f);

            _domeVisual.position = ConfigLoader.LogicalToWorld(new Vector2(180f, _level01.targetHeightU));
            _domeVisual.gameObject.SetActive(true);

            RebuildPoolVisuals();
        }

        private void RebuildPoolVisuals()
        {
            Material rockMat = KaneRunnerView.CreateSafeLitMaterial(new Color(0.38f, 0.44f, 0.54f), 0.15f, 0.4f);

            while (_rockVisuals.Count < _engine.RockPlates.Count)
            {
                GameObject r = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(r.GetComponent<Collider>());
                r.GetComponent<Renderer>().sharedMaterial = rockMat;
                _rockVisuals.Add(r);
            }
            for (int i = 0; i < _rockVisuals.Count; i++)
            {
                if (i < _engine.RockPlates.Count)
                {
                    BrittleRockPlate p = _engine.RockPlates[i];
                    _rockVisuals[i].SetActive(true);
                    float slabCenterU = p.GapCenterX < 180f
                        ? (p.GapCenterX + p.GapHalfWidth + 342f) * 0.5f
                        : (18f + p.GapCenterX - p.GapHalfWidth) * 0.5f;
                    float slabWidthU = p.GapCenterX < 180f
                        ? (342f - (p.GapCenterX + p.GapHalfWidth))
                        : ((p.GapCenterX - p.GapHalfWidth) - 18f);
                    _rockVisuals[i].transform.position = ConfigLoader.LogicalToWorld(new Vector2(slabCenterU, p.Y));
                    _rockVisuals[i].transform.localScale = new Vector3(slabWidthU * ConfigLoader.U_TO_WORLD, 0.28f, 0.5f);
                }
                else
                {
                    _rockVisuals[i].SetActive(false);
                }
            }

            Material crysMat = KaneRunnerView.CreateSafeLitMaterial(new Color(1.0f, 0.68f, 0.10f), 0.6f, 0.85f, new Color(0.6f, 0.35f, 0.02f));
            while (_crystalVisuals.Count < _engine.Crystals.Count)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                c.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
                c.GetComponent<Renderer>().sharedMaterial = crysMat;
                _crystalVisuals.Add(c);
            }
            for (int i = 0; i < _crystalVisuals.Count; i++)
            {
                bool active = i < _engine.Crystals.Count;
                _crystalVisuals[i].SetActive(active);
                if (active)
                {
                    _crystalVisuals[i].transform.position = ConfigLoader.LogicalToWorld(_engine.Crystals[i].PosU);
                }
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_bannerTimer > 0f) _bannerTimer -= dt;

            HandlePointerInput();

            // Instant 0.3s hot-reset on tap when ended
            if (_engine.State != RunState.Playing)
            {
                if (WasTapPressedThisFrame())
                {
                    StartOrResetRun();
                }
                return;
            }

            // Local Hitstop (freezes kinematics for 45ms on PERFECT / Smash while keeping camera shake alive!)
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer -= dt;
            }
            else
            {
                _accumulator += dt;
                while (_accumulator >= BlazePhysicsEngine.FIXED_DT)
                {
                    _engine.StepFixed();
                    _accumulator -= BlazePhysicsEngine.FIXED_DT;
                }
            }

            // Guardian close-range heartbeat haptic alert (< 220u)
            if (_engine.PosU.y - _engine.ChaserYU < 220f)
            {
                _heartbeatCooldown -= dt;
                if (_heartbeatCooldown <= 0f)
                {
                    _heartbeatCooldown = 0.65f;
                    iOSHapticsBridge.Play(HapticPreset.GuardianHeartbeat);
                }
            }

            // Interpolate visual position between 120Hz steps for buttery ProMotion rendering
            float alpha = Mathf.Clamp01(_accumulator / BlazePhysicsEngine.FIXED_DT);
            Vector2 interpU = Vector2.Lerp(_engine.PrevPosU, _engine.PosU, alpha);
            Vector3 runnerWorld = ConfigLoader.LogicalToWorld(interpU);

            _kaneView.SyncFrame(runnerWorld, _engine.VelU, _engine.ArmorPierceTimer > 0f, _engine.IsInvincibleRush, dt, false, _engine.OnCord, _engine.CordLoad);
            SyncArenaVisuals(runnerWorld, dt);
        }

        private void HandlePointerInput()
        {
            if (_engine.State != RunState.Playing || _engine.OnCord || _engine.IsInvincibleRush) return;

            bool pressed = false;
            bool held = false;
            bool released = false;
            Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
                held = true;
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                released = true;
            }
            else if (Mouse.current != null)
            {
                screenPos = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.wasPressedThisFrame;
                held = Mouse.current.leftButton.isPressed;
                released = Mouse.current.leftButton.wasReleasedThisFrame;
            }
#else
            screenPos = Input.mousePosition;
            pressed = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
            released = Input.GetMouseButtonUp(0);
#endif

            // Ignore touches on bottom-right Overdrive button area
            if (pressed && screenPos.x > Screen.width * 0.72f && screenPos.y < Screen.height * 0.20f)
            {
                if (_engine.TryTriggerOverdrive()) return;
            }

            if (pressed)
            {
                _isDragging = true;
                _dragStartU = ScreenToLogicalU(screenPos);
                _dragCurrU = _dragStartU;
            }
            else if (held && _isDragging)
            {
                _dragCurrU = ScreenToLogicalU(screenPos);
                // Live responsive cord update (120ms pre-catch feel while finger is dragging!)
                _engine.SetOrUpdateCord(_dragStartU, _dragCurrU);
            }
            else if (released && _isDragging)
            {
                _dragCurrU = ScreenToLogicalU(screenPos);
                _engine.SetOrUpdateCord(_dragStartU, _dragCurrU);
                _isDragging = false;
            }
        }

        private bool WasTapPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            return false;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        private Vector2 ScreenToLogicalU(Vector2 screenPos)
        {
            Ray ray = _mainCam.ScreenPointToRay(screenPos);
            Plane zPlane = new Plane(Vector3.back, Vector3.zero);
            if (zPlane.Raycast(ray, out float enter))
            {
                return ConfigLoader.WorldToLogical(ray.GetPoint(enter));
            }
            return new Vector2(180f, _engine.PosU.y);
        }

        private void SyncArenaVisuals(Vector3 runnerWorld, float dt)
        {
            _band.Draw(_engine,dt,Mathf.Clamp01(_accumulator / BlazePhysicsEngine.FIXED_DT),
                _isDragging,_dragStartU,_dragCurrU);

            // Chaser, Rocks & Crystals sync
            _chaserVisual.position = ConfigLoader.LogicalToWorld(new Vector2(180f, _engine.ChaserYU - 35f));

            for (int i = 0; i < _engine.RockPlates.Count; i++)
            {
                _rockVisuals[i].SetActive(!_engine.RockPlates[i].IsSmashed);
            }
            for (int i = 0; i < _engine.Crystals.Count; i++)
            {
                bool vis = !_engine.Crystals[i].Collected;
                _crystalVisuals[i].SetActive(vis);
                if (vis) _crystalVisuals[i].transform.position = ConfigLoader.LogicalToWorld(_engine.Crystals[i].PosU);
            }

            // Dynamic Camera Follow + Jet-Wing Zoom Out + Screen Shake
            float targetCamY = Mathf.Max(4.5f, runnerWorld.y + 1.8f);
            float targetCamZ = _engine.IsInvincibleRush ? _camBaseZ - 2.4f : _camBaseZ;
            Vector3 nextCam = new Vector3(
                0f,
                Mathf.Lerp(_mainCam.transform.position.y, targetCamY, dt * 10f),
                Mathf.Lerp(_mainCam.transform.position.z, targetCamZ, dt * 6f));

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                nextCam += (Vector3)(Random.insideUnitCircle * _shakeIntensity);
            }
            _mainCam.transform.position = nextCam;
        }

        private void HandlePhysicsActionEvent(RunnerActionEvent evt, Vector2 posU, int param)
        {
            _kaneView.TriggerAction(evt);
            if (evt == RunnerActionEvent.BounceGood || evt == RunnerActionEvent.BouncePerfect)
                _band.Release(_engine);

            switch (evt)
            {
                case RunnerActionEvent.CordLoaded:
                    _isDragging=false;
                    iOSHapticsBridge.Play(HapticPreset.CordCompression);
                    break;

                case RunnerActionEvent.BounceGood:
                    PlayChordTone(0, 0.55f);
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    break;

                case RunnerActionEvent.BouncePerfect:
                    _shakeTimer = 0.12f;
                    _shakeIntensity = 0.10f;
                    int idx = Mathf.Clamp(param, 1, 3);
                    PlayChordTone(ComboSemitones[idx], 0.95f);
                    iOSHapticsBridge.Play(HapticPreset.PerfectArmorSmash);
                    _bannerPopup = $"PERFECT! 靶心暴击 ({param}/3) · 破甲刚体!";
                    _bannerTimer = 1.0f;
                    break;

                case RunnerActionEvent.JetWingTriggered:
                    _shakeTimer = 0.35f;
                    _shakeIntensity = 0.22f;
                    PlayChordTone(12, 1.0f);
                    iOSHapticsBridge.Play(HapticPreset.JetWingRoar);
                    _bannerPopup = "三连超新星! 喷气翼装 2200 u/s 无敌破障!";
                    _bannerTimer = 1.8f;
                    break;

                case RunnerActionEvent.OverdriveTriggered:
                    _shakeTimer = 0.35f;
                    _shakeIntensity = 0.20f;
                    PlayChordTone(12, 1.0f);
                    iOSHapticsBridge.Play(HapticPreset.JetWingRoar);
                    _bannerPopup = "氮气过载爆发! 狂飙 500 米!";
                    _bannerTimer = 2.0f;
                    break;

                case RunnerActionEvent.BrittleRockSmashed:
                    _hitstopTimer = 0.045f;
                    _shakeTimer = 0.18f;
                    _shakeIntensity = 0.18f;
                    PlayChordTone(7, 0.9f);
                    _bannerPopup = "破甲碎岩! 炎晶 +5";
                    _bannerTimer = 0.9f;
                    break;

                case RunnerActionEvent.WallKickLeft:
                case RunnerActionEvent.WallKickRight:
                    PlayChordTone(2, 0.5f);
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    break;

                case RunnerActionEvent.DomeSmashedClear:
                    _domeVisual.gameObject.SetActive(false);
                    _shakeTimer = 0.40f;
                    _shakeIntensity = 0.28f;
                    PlayChordTone(12, 1.0f);
                    break;
            }
        }

        private void PlayChordTone(int semitoneOffset, float vol)
        {
            if (_sfxSource == null || _baseToneClip == null) return;
            _sfxSource.pitch = Mathf.Pow(1.059463f, semitoneOffset);
            _sfxSource.PlayOneShot(_baseToneClip, vol);
        }

        private void OnGUI()
        {
            int pad = 20;
            GUIStyle hudStyle = new GUIStyle(GUI.skin.box)
            {
                font = HudFonts.Get(false),
                fontSize = Mathf.Max(18, Screen.width / 26),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            int curMeters = Mathf.Max(0, Mathf.RoundToInt(_engine.PosU.y / 10f));
            GUI.Box(new Rect(pad, pad, Screen.width - pad * 2, 56),
                $"01 {_level01.name} ({_level01.difficultyStars})   |   {curMeters} / {_level01.targetHeightMeters}m   |   三连蓄力: {_engine.RocketStack}/3",
                hudStyle);

            // Danger distance warning
            float chaserGapM = (_engine.PosU.y - _engine.ChaserYU) / 10f;
            if (chaserGapM < 28f && _engine.State == RunState.Playing)
            {
                GUI.color = new Color(1f, 0.3f, 0.25f);
                GUI.Box(new Rect(pad, 84, Screen.width - pad * 2, 42), $"警告: 熔岩距脚底仅 {chaserGapM:F0}m!", hudStyle);
                GUI.color = Color.white;
            }
            else if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerPopup))
            {
                GUI.color = new Color(1f, 0.85f, 0.25f);
                GUI.Box(new Rect(pad, 84, Screen.width - pad * 2, 42), _bannerPopup, hudStyle);
                GUI.color = Color.white;
            }

            // Bottom-Right Overdrive Button
            bool odReady = _engine.OverdriveGauge >= 100f;
            GUI.color = odReady ? new Color(1f, 0.72f, 0.1f) : new Color(0.5f, 0.6f, 0.7f, 0.75f);
            var boostRect = new Rect(Screen.width - 170, Screen.height - 120, 150, 96);
            bool boost = GUI.Button(boostRect, odReady ? "氮气满!\n点击爆发" : $"氮气\n{_engine.OverdriveGauge:F0}%", hudStyle);
#if UNITY_ANDROID && !UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            boost = AndroidPlatform.ButtonTouch(boostRect, true);
#endif
            if (boost)
            {
                _engine.TryTriggerOverdrive();
            }
            GUI.color = Color.white;

            // End-of-Run Overlay (0.3s Instant Retry!)
            if (_engine.State == RunState.DefeatedByChaser || _engine.State == RunState.FellIntoLava)
            {
                int remM = Mathf.Max(1, _level01.targetHeightMeters - curMeters);
                GUI.Box(new Rect(40, Screen.height * 0.34f, Screen.width - 80, 190),
                    $"坠入熔岩！\n距冲破穹顶仅差 {remM} 米 (最高连击 {_engine.MaxComboInRun})\n\n[ 点击屏幕任意处 0.3s 秒重开 ]",
                    hudStyle);
            }
            else if (_engine.State == RunState.StageCleared)
            {
                GUI.color = new Color(1f, 0.88f, 0.25f);
                GUI.Box(new Rect(40, Screen.height * 0.32f, Screen.width - 80, 220),
                    $"穹顶轰穿! 评级: {_engine.ClearRank} (击碎 {_engine.SmashedDomeLayers} 层装甲)\n" +
                    $"用时: {_engine.ElapsedSec:F1}s  |  炎晶: {_engine.CrystalsCollected}  |  最高连击: {_engine.MaxComboInRun}\n\n" +
                    "[ 点击屏幕再来一把刷 SSS ]",
                    hudStyle);
                GUI.color = Color.white;
            }
        }
    }
}
