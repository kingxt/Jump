using System;
using BlazeRush.Configs;
using BlazeRush.Core;
using BlazeRush.NativeIOS;
using UnityEngine;
using Random = UnityEngine.Random;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BlazeRush.Gameplay
{
    [DisallowMultipleComponent]
    public partial class ClimbSession : MonoBehaviour
    {
        public GameObject kaneHumanoidPrefab;
        private enum Page { Home, Running, Results, Paused, Countdown, Characters, Board, Revive, Menu, Shop }
        private Page page;
        private GameConfigRoot _config;
        private BlazePhysicsEngine _engine;
        private KaneRunnerView _kaneView;
        private const float GameplayRunnerScale = 1.2f;
        private Camera _mainCam;
        private ClimbArena arena;
        private ElasticBandView band;
        private Vector2 dragStart, dragTip;
        private bool drewValid, limitTick;
        private bool _isDragging, exceeded, newBest;
        private bool practice => _engine.Practicing;
        private float practiceRetryUntil;
        private string rival;
        private float nextWeekCheck;
        private float _accumulator, _hitstopTimer, _shakeTimer, _shakeIntensity, _heartbeatCooldown;
        private float countdown, cameraY, sceneClock;
        private float traversalZoom;
        private const float SplashDuration = .83f;
        private float lavaAge;
        private bool InLava => _engine.State == RunState.FellIntoLava;
        private bool Splashing => InLava && lavaAge < SplashDuration;
        private string _bannerPopup = "";
        private float _bannerTimer;
        private static readonly string SaveKey = "Blaze.Climb.v" + ClimbRoute.Version;
        private HeightRecords records;
        private RunRewards rewards;
        private int goal, startWeek;
        private bool friendGoal;
        private int Today => HeightChallenge.WeekOf(DateTime.UtcNow);
        private AudioSource _sfxSource;
        private AudioSource _buttonSource;
        private AudioClip _baseToneClip;
        private AudioSource wallAudio;
        private AudioClip wallStep,wallLeap,hammerThud,crystalBurst;
        private AudioClip ventRumble,ventRush,echoPluck;
        private AudioClip spiritCall,spiritLeap;
        private AudioSource vortexAudio;
        private AudioClip vortexPull,vortexJet;
        private AudioSource _rushSource;
        private AudioClip _nitroJet, _wingRush;
        private bool _rushPaused;
        private RunnerId? audioRunner;
        private readonly AudioClip[] comboClips=new AudioClip[3];
        private static readonly int[] ComboSemitones = { 0,4,7,12 };

        private void Awake()
        {
            useGUILayout=false; // All controls use explicit pixel rectangles.
            UpdateHudLayout();
            var legacy=GetComponent<Level01SessionController>();
            if(legacy && !kaneHumanoidPrefab) kaneHumanoidPrefab=legacy.kaneHumanoidPrefab;
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;
            _config = ConfigLoader.Load();
            _engine = new BlazePhysicsEngine(_config.physicsConstants);
            _engine.OnActionEvent += HandlePhysicsActionEvent;
            _engine.ResetEndless();
            records = new HeightRecords();
            if(PlayerPrefs.HasKey(SaveKey)) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(SaveKey), records);
            else
            {
                // Keep each course's scores in its own slot. Carry over the
                // runner, tutorial and preferences from the newest prior save.
                for(int version=ClimbRoute.Version-1;version>=3;version--)
                {
                    string previous="Blaze.Climb.v"+version;
                    if(!PlayerPrefs.HasKey(previous)) continue;
                    JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(previous),records);
                    break;
                }
                records.best=records.weekly=records.confirmed=0;
                records.otherPlayers=null;
                records.weeklyPlayer=null;
            }
            records.opened = Mathf.Clamp(records.opened,1,_config.levels.Count);
            records.Refresh(Today);
            SetupCamera();
            SetupSynthAudio();
            SetupRunes();
            SetupMusic();
            SetupArenaVisuals();
            cameraY = ClimbRoute.StartY+60;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidPlatform.BindSession(gameObject.name);
#endif
#if UNITY_IOS && !UNITY_EDITOR
            BlazeAuthenticate(gameObject.name, false);
#endif
        }

        private void OnDestroy()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidPlatform.BindSession("");
#endif
            if (_baseToneClip) Destroy(_baseToneClip);
            if(wallStep) Destroy(wallStep);
            if(wallLeap) Destroy(wallLeap);
            if(hammerThud) Destroy(hammerThud);
            if(crystalBurst) Destroy(crystalBurst);
            if(ventRumble) Destroy(ventRumble);
            if(ventRush) Destroy(ventRush);
            if(echoPluck) Destroy(echoPluck);
            if(spiritCall) Destroy(spiritCall);
            if(spiritLeap) Destroy(spiritLeap);
            if(vortexPull) Destroy(vortexPull);
            if(vortexJet) Destroy(vortexJet);
            if(runeSound) Destroy(runeSound);
            if(runeRing) Destroy(runeRing);
            ReleasePortrait();

        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(records));
            PlayerPrefs.Save();
        }

        private void SetupCamera()
        {
            _mainCam = Camera.main;
            if (!_mainCam)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                _mainCam = go.AddComponent<Camera>();
            }
            if (!FindFirstObjectByType<AudioListener>()) _mainCam.gameObject.AddComponent<AudioListener>();
            _mainCam.orthographic = true;
            _mainCam.rect = new Rect(0, 0, 1, 1);
            _mainCam.transform.rotation = Quaternion.identity;
            _mainCam.clearFlags = CameraClearFlags.SolidColor;
            _mainCam.backgroundColor = new Color(.045f,.055f,.11f);
            var key = FindFirstObjectByType<Light>();
            if (!key) key = new GameObject("Warm key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.45f;
            key.color = new Color(1,.92f,.83f);
            key.transform.rotation = Quaternion.Euler(36,-34,0);
            RenderSettings.ambientLight = new Color(.36f,.39f,.5f);
        }

        // Short sole impact and a longer air release. Build once, independently
        // of the pickup source so coins cannot pitch-shift the footsteps.
        static AudioClip WallSound(bool leap)
        {
            const int rate=44100;
            var data=new float[leap ? 11907 : 3969];
            var noise=new System.Random(139);
            float low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,u=i/(float)data.Length;
                float n=(float)noise.NextDouble()*2-1;
                low+=.23f*(n-low);
                float hit=Mathf.Sin(2*Mathf.PI*(195-530*t)*t)*Mathf.Exp(-49*t);
                float grit=(n-low)*Mathf.Exp(-83*t);
                float air=leap ? 1.25f*low*Mathf.Sin(u*Mathf.PI) : .45f*low;
                data[i]=Mathf.Clamp((.67f*hit+.26f*grit+air)*(1-u)*Mathf.Min(1,t*1400),-.9f,.9f);
            }
            var clip=AudioClip.Create(leap?"Wall leap":"Stone step",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        static AudioClip HammerSound()
        {
            const int rate=44100;
            var data=new float[rate*4/10];
            var noise=new System.Random(812);
            float grit=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate;
                grit+=.19f*((float)noise.NextDouble()*2-1-grit);
                float body=Mathf.Sin(2*Mathf.PI*(78*t+.87f*(1-Mathf.Exp(-100*t))));
                float clang=Mathf.Sin(2*Mathf.PI*391*t)+.6f*Mathf.Sin(2*Mathf.PI*876*t);
                data[i]=Mathf.Clamp((.62f*body+.12f*clang+grit*1.7f*Mathf.Exp(-24*t))*
                    Mathf.Exp(-14*t)*Mathf.Min(1,t*1800),-.95f,.95f);
            }
            var clip=AudioClip.Create("Hammer impact",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        static AudioClip CrystalBurstSound()
        {
            const int rate=44100;
            var data=new float[rate/2];
            var noise=new System.Random(607);
            float low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate;
                float n=(float)noise.NextDouble()*2-1;
                low+=.12f*(n-low);
                float crack=.56f*n*Mathf.Exp(-53*t)+1.5f*low*Mathf.Exp(-8*t);
                float bass=Mathf.Sin(2*Mathf.PI*(69*t+1.7f*(1-Mathf.Exp(-65*t))));
                float glass=Mathf.Sin(2*Mathf.PI*1650*t)+Mathf.Sin(2*Mathf.PI*2281*t);
                data[i]=Mathf.Clamp((crack+.59f*bass*Mathf.Exp(-13*t)+.09f*glass*Mathf.Exp(-16*t))*
                    Mathf.Min(1,t*2100)*(1-2*t),-.95f,.95f);
            }
            var clip=AudioClip.Create("Crystal burst",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        // Filtered steam noise over a low pressure rumble, synthesized once.
        static AudioClip VentSound(bool erupt)
        {
            const int rate=22050;
            var data=new float[rate*3/5];
            var noise=new System.Random(730);
            float bass=0,air=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/data.Length;
                float n=(float)noise.NextDouble()*2-1;
                bass+=.031f*(n-bass);
                air+=Mathf.Lerp(.33f,.08f,t)*(n-air);
                float envelope=erupt ? (1-t)*(1-t) : t*t;
                float pressure=3*bass+(erupt ? 1.05f : .18f)*(air-bass);
                data[i]=Mathf.Clamp(pressure,-1,1)*envelope*Mathf.Clamp01(Mathf.Min(60*t,35*(1-t)));
            }
            var clip=AudioClip.Create(erupt ? "Geyser" : "Vent",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        // A rising rubber snap with three progressively softer reflections.
        // Bake the echoes once, so the pickup source cannot retune the tail.
        static AudioClip EchoSound()
        {
            const int rate=44100;
            var data=new float[Mathf.CeilToInt(.66f*rate)];
            float phase=0;
            for(int i=0;i<rate*.4f;i++)
            {
                float t=(float)i/rate;
                float hz=235+410*(1-Mathf.Exp(-20*t))-107*Mathf.Exp(-16*t)*Mathf.Sin(41*t);
                phase+=2*Mathf.PI*hz/rate;
                float envelope=(1-Mathf.Exp(-820*t))*Mathf.Exp(-13*t)*Mathf.Clamp01((.4f-t)*50);
                float pulse=(.6f*Mathf.Sin(phase)+.16f*Mathf.Sin(2.028f*phase)+.1f*Mathf.Sin(3.04f*phase))*envelope;
                data[i]+=pulse;
                data[i+(int)(.078f*rate)]+=.24f*pulse;
                data[i+(int)(.163f*rate)]+=.18f*pulse;
                data[i+(int)(.256f*rate)]+=.07f*pulse;
            }
            var clip=AudioClip.Create("Echo cord",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        // A fluttering call, then a deeper kick and an upward rush on contact.
        static AudioClip SpiritSound(bool caught)
        {
            const int rate=22050;
            var data=new float[Mathf.RoundToInt(rate*(caught ? .38f : .24f))];
            var noise=new System.Random(137);
            float phase=0,air=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate, u=i/(float)data.Length;
                float hz=caught ? 250+870*(1-Mathf.Exp(-12*t)) :
                    1020+460*u+180*Mathf.Sin(10*u);
                phase+=2*Mathf.PI*hz/rate;
                float sound=.42f*Mathf.Sin(phase)+.09f*Mathf.Sin(2*phase);
                if(caught)
                {
                    air+=.27f*((float)noise.NextDouble()*2-1-air);
                    float kick=Mathf.Sin(2*Mathf.PI*(98*t+1.9f*(1-Mathf.Exp(-40*t))));
                    sound=sound*Mathf.Exp(-8*t)+kick*.48f*Mathf.Exp(-19*t)+air*.55f*(1-u);
                }
                else sound*=Mathf.Sin(Mathf.PI*u)*(.75f+.25f*Mathf.Sin(15*u));
                float envelope=Mathf.Clamp01(Mathf.Min(t*340,(1-u)*6));
                data[i]=Mathf.Clamp(sound*envelope,-.95f,.95f);
            }
            var clip=AudioClip.Create(caught ? "Spirit leap" : "Spirit call",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        // Accelerating air pulses wind up to the gold arc. A perfect release
        // reverses the envelope and adds a short bass hit under the jet.
        static AudioClip VortexSound(bool jet)
        {
            const int rate=22050;
            var data=new float[Mathf.RoundToInt(rate*(jet ? .43f : GravityVortex.GoldStart))];
            var noise=new System.Random(613);
            float air=0,low=0,phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,u=i/(float)data.Length;
                float n=(float)noise.NextDouble()*2-1;
                air+=(jet ? .64f-.55f*u : .12f+.28f*u)*(n-air);
                low+=.06f*(n-low);
                phase+=2*Mathf.PI*(jet ? 150+790*(1-Mathf.Exp(-14*t)) : 104+335*u*u)/rate;
                float sound=.72f*(air-low)+.26f*Mathf.Sin(phase)+.08f*Mathf.Sin(2*phase);
                if(jet)
                {
                    float kick=Mathf.Sin(2*Mathf.PI*(89*t+2.4f*(1-Mathf.Exp(-52*t))));
                    sound=sound*Mathf.Exp(-5*t)+kick*.64f*Mathf.Exp(-16*t);
                }
                else sound*=(.24f+.76f*u)*(.8f+.2f*Mathf.Sin(2*Mathf.PI*(2*u+3*u*u)));
                float fade=Mathf.Clamp01(Mathf.Min(t*230,(1-u)*38));
                data[i]=Mathf.Clamp(sound*fade,-.95f,.95f);
            }
            var clip=AudioClip.Create(jet ? "Vortex jet" : "Vortex pull",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        private void PlayVortex(AudioClip clip,float gain)
        {
            // Replace the pull immediately, even when the player exits early.
            vortexAudio.clip=clip;
            vortexAudio.volume=gain;
            vortexAudio.Play();
        }

        private void SetupSynthAudio()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            wallAudio=gameObject.AddComponent<AudioSource>();
            wallAudio.playOnAwake=false;
            wallStep=WallSound(false);
            wallLeap=WallSound(true);
            hammerThud=HammerSound();
            crystalBurst=CrystalBurstSound();
            ventRumble=VentSound(false);
            ventRush=VentSound(true);
            echoPluck=EchoSound();
            spiritCall=SpiritSound(false);
            spiritLeap=SpiritSound(true);
            vortexAudio=gameObject.AddComponent<AudioSource>();
            vortexAudio.playOnAwake=false;
            vortexPull=VortexSound(false);
            vortexJet=VortexSound(true);

            // UI taps keep a fixed pitch, including while the music or a rush is paused.
            _buttonSource=gameObject.AddComponent<AudioSource>();
            _buttonSource.playOnAwake=false;
            _buttonSource.spatialBlend=0;
            _buttonSource.clip=Resources.Load<AudioClip>("ButtonClick");

            // Pickup and bounce tones change pitch on every hit. Keep the rush independent.
            _rushSource=gameObject.AddComponent<AudioSource>();
            _rushSource.playOnAwake=false;
            _rushSource.loop=false;
            _rushSource.spatialBlend=0;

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
            GameObject kaneObj = new GameObject("Runner");
            _kaneView = kaneObj.AddComponent<KaneRunnerView>();
            _kaneView.humanoidModelPrefab = kaneHumanoidPrefab;
            RestoreRunner();

            arena = new GameObject("Temple canyon").AddComponent<ClimbArena>();
            arena.transform.SetParent(transform,true);
            kaneObj.transform.SetParent(transform,true);
            band = new GameObject("Elastic band").AddComponent<ElasticBandView>();
            band.transform.SetParent(transform,false);
        }

        private void Notice(string message, float duration=2f)
        {
            _bannerPopup=message;
            _bannerTimer=duration;
        }

        private void RestoreRunner()
        {
            _kaneView.SelectRunner(records.PlayableRunner);
            records.runner=_kaneView.Current;
        }

        private void Home()
        {
            RestoreRunner();
            rescueSlow=0;
            traversalZoom=0;
            page=Page.Home;
            rewards=null;
            vortexAudio.Stop();
            arena.ClearStrike();
            ResetNitro();
            band.Clear();
            _engine.ResetEndless();
            cameraY = ClimbRoute.StartY+60;
            _isDragging=false;
            _bannerTimer=_hitstopTimer=_shakeTimer=0;
            records.Refresh(Today);
        }

        public void StartOrResetRun() => StartRun();

        private void StartRun(LevelConfig level=null, bool tutorial=false, bool checkpoint=false)
        {
            RestoreRunner();
            PrepareRunnerAudio(_kaneView.Current);
            iOSHapticsBridge.Prepare();
            rescueSlow=0;
            traversalZoom=0;
            startWeek=Today;
            records.Refresh(startWeek);
            vortexAudio.Stop();
            arena.ClearStrike();
            ResetNitro();
            _kaneView.ResetPose();
            practiceRetryUntil=0;
            lastPerfectStep=-1;
            var target=level==null && !tutorial ? NearestRival() : null;
            friendGoal=target!=null;
            rival=target?.alias;
            goal=target?.score ?? records.best;
            if(tutorial) _engine.ResetPractice();
            else if(!checkpoint || !_engine.RestartCheckpoint()) _engine.ResetForLevel(level,startWeek);
            rewards=_engine.Endless && !practice ? new RunRewards(_engine,records,startWeek) : null;
            page=Page.Running;
            cameraY=_engine.PosU.y+60;
            _accumulator=_hitstopTimer=_shakeTimer=_bannerTimer=_heartbeatCooldown=0;
            newBest=exceeded=_isDragging=false;
            band.Clear();
            if (!tutorial && level==null) MarkTutorialDone();
        }

        private void MarkTutorialDone()
        {
            if (records.tutorialDone) return;
            records.tutorialDone=true;
            Save();
        }

        private void Finish()
        {
            // Record the result immediately. Only presentation waits for the splash.
            page=Page.Results;
            vortexAudio.Stop();
            lavaAge=0;
            if (InLava) band.Clear();
            _isDragging=false;
            _bannerTimer=0;
            if(practice)
            {
                MarkTutorialDone();
                return;
            }
            if(_engine.Endless)
            {
                if(!rewards.SettleFall(Today)) return;
                newBest=rewards.NewBest;
                if(rewards.Offering) page=Page.Revive;
                Save();
                SyncRecord();
            }
            else if (_engine.State == RunState.StageCleared)
            {
                records.opened=Mathf.Max(records.opened,Mathf.Min(_config.levels.Count,_engine.Level.id+1));
                if (_engine.ClearRank=="SSS") records.medals |= 1 << (_engine.Level.id-1);
                Save();
            }
        }

        private void PauseRun()
        {
            if (page != Page.Running && page != Page.Countdown) return;
            if (_engine.WaitingForStroke) _engine.ClearCord();
            boostTap = default;
            _isDragging = false;
            page = Page.Paused;
            vortexAudio.Pause();
            UpdateRushAudio();
        }

        private void ResumeRun()
        {
            page = Page.Countdown;
            countdown = 3;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) { runnerStrip.Cancel(); PauseRun(); }
            else PanelText.RefreshLocale();
        }

        [UnityEngine.Scripting.Preserve]
        private void HandleAndroidBack(string unused)
        {
            switch (page)
            {
                case Page.Revive:
                    SkipRevive();
                    break;
                case Page.Running:
                case Page.Countdown:
                    PauseRun();
                    break;
                case Page.Paused:
                    ResumeRun();
                    break;
                case Page.Home:
                    AndroidPlatform.Background();
                    break;
                default:
                    Home();
                    break;
            }
        }
#endif

        private void OnApplicationPause(bool paused)
        {
            musicSuspended=paused;
            if(paused && music && music.isPlaying) music.Pause();
            if (paused) { runnerStrip.Cancel(); PauseRun(); }
            if (!paused && records!=null)
            {
                records.Refresh(Today);
                SyncRecord();
            }
        }

        private void Update()
        {
            UpdateHudLayout();
            float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
            if(page==Page.Characters) UpdateRunnerStrip(dt);
            if (Time.realtimeSinceStartup >= nextWeekCheck)
            {
                nextWeekCheck=Time.realtimeSinceStartup+1;
                records.Refresh(Today);
            }
            if (Splashing) lavaAge=Mathf.Min(SplashDuration,lavaAge+dt);
            else if(page==Page.Revive && !musicSuspended && Application.isFocused)
            {
                rewards.Tick(dt);
                if(!rewards.Offering) SkipRevive();
            }
            PollBoard();
            _bannerTimer-=dt;
            if (page==Page.Countdown && (countdown-=dt)<=0)
            {
                page=Page.Running;
                vortexAudio.UnPause();
            }
            if(page==Page.Running)
            {
                HandlePointerInput();
                int previousOffset=_engine.OffsetMeters;
                if(_hitstopTimer>0) _hitstopTimer-=dt;
                else
                {
                    _accumulator+=dt*(rescueSlow>0 ? .38f : 1f);
                    rescueSlow=Mathf.Max(0,rescueSlow-dt);
                    while(_accumulator>=BlazePhysicsEngine.FIXED_DT && _engine.State==RunState.Playing)
                    {
                        _engine.StepFixed();
                        _accumulator-=BlazePhysicsEngine.FIXED_DT;
                    }
                }
                cameraY-=(_engine.OffsetMeters-previousOffset)*10;
                UpdateNitro(dt);
                if(_engine.Endless && !practice && !exceeded && _engine.PeakMeters>goal && goal>0)
                {
                    exceeded=true;
                    if(records.markers) Notice(friendGoal ? Copy.passedRival : Copy.newBest);
                    PlayChordTone(12,.85f);
                }
                if(_engine.State!=RunState.Playing || _engine.Lesson==PracticeLesson.Complete) Finish();
                else if(!practice && _engine.FloorClearance<240 && (_heartbeatCooldown-=dt)<=0)
                {
                    _heartbeatCooldown=.65f;
                    iOSHapticsBridge.Play(HapticPreset.GuardianHeartbeat);
                }
            }
            UpdateRushAudio();
            RenderFrame(dt);
        }

        private Page? frozenPage;
        private float frozenAspect;

        private void RenderFrame(float dt)
        {
            bool moving=page==Page.Running;
            bool home=page==Page.Home || page==Page.Characters;
            float aspect=_mainCam.aspect;
            // The camera keeps rendering the last meshes behind the live UI.
            // Rebuild once on entry, after the splash, or when the viewport changes.
            if(moving || home || Splashing)
            {
                frozenPage=null;
                sceneClock+=dt;
            }
            else
            {
                if(frozenPage==page && frozenAspect==aspect) return;
                frozenPage=page;
                frozenAspect=aspect;
            }
            // Wide displays reveal more rock on the sides at the same vertical scale.
            float framing=1+.145f*ClimbArena.FurnaceWeight(_engine);
            bool lifting=_engine.Geyser.Lifting && !_engine.IsInvincibleRush && !InLava;
            if(moving) traversalZoom=Mathf.Lerp(traversalZoom,(_engine.WallRunning || lifting)?1:0,1-Mathf.Exp(-9*dt));
            float baseHalf=Mathf.Max(320,180/aspect)*framing;
            float half=baseHalf*(1+.065f*traversalZoom);
            _mainCam.orthographicSize=half*.02f;
            var pos=Vector2.Lerp(_engine.PrevPosU,_engine.PosU,Mathf.Clamp01(_accumulator/BlazePhysicsEngine.FIXED_DT));
            if(moving)
            {
                // Keep the ring stable on screen while the runner orbits it.
                float wanted=_engine.Vortex.Orbiting ? _engine.Vortex.Center.y+half*.12f : pos.y+half*.22f;
                cameraY=Mathf.Lerp(cameraY,wanted,1-Mathf.Exp(-13*dt));
                cameraY=Mathf.Clamp(cameraY,pos.y-half*.28f,pos.y+half*.5f);
            }
            if(InLava)
            {
                // Fixed physics is stopped. Continue the plunge behind the molten
                // surface while the camera settles on the point of impact.
                float t=Mathf.Min(.48f,lavaAge);
                float speed=Mathf.Clamp(-_engine.VelU.y*.18f,152,212);
                pos=new Vector2(_engine.PosU.x+_engine.VelU.x*.13f*t,
                    _engine.ChaserYU+BlazePhysicsEngine.LavaFootOffset-speed*t-148*t*t);
                if(Splashing)
                    cameraY=Mathf.Lerp(cameraY,_engine.ChaserYU+half*.22f,1-Mathf.Exp(-7*dt));
            }
            var cam=new Vector3(0,cameraY*.02f,-13);
            if((moving || Splashing) && (_shakeTimer-=dt)>0) cam+=(Vector3)Random.insideUnitCircle*(_shakeIntensity*.39f);
            _mainCam.transform.position=cam;
            if(page==Page.Characters && U>0)
            {
                // Both rigs span about 1.1 world units, with the pelvis 0.51 above the soles.
                float unitsPerPixel=2*half/Screen.height;
                float bottom=CharacterTrayY-26;
                float scale=(bottom-CharacterTitleY-55)/1.1f;
                float pelvis=Center+(bottom-.51f*scale)*U;
                pos.y=cameraY+(Screen.height*.5f-pelvis)*unitsPerPixel;
                _kaneView.transform.localScale=Vector3.one*(scale*U*unitsPerPixel*.02f);
                _kaneView.Preview(ConfigLoader.LogicalToWorld(pos),dt);
            }
            else
            {
                if(home) pos.y=cameraY+half*.08f+Mathf.Sin(sceneClock*2)*5;
                _kaneView.transform.localScale = Vector3.one * (home ? 2.85f : GameplayRunnerScale) * framing;
                _kaneView.SyncFrame(ConfigLoader.LogicalToWorld(pos),_engine.VelU,_engine.ArmorPierceTimer>0,
                    _engine.IsInvincibleRush,(moving||home||Splashing)?dt:0,home,_engine.OnCord && !InLava,
                    _engine.CordLoad,_engine.WallInward,_engine.WallDistance,lifting ? _engine.Geyser.Path.Inward : 0,
                    _engine.Vortex,_engine.RocketStack,_engine.JetWingTimer>0);
            }
            UpdatePortrait(home,dt);
            if(moving) _kaneView.CaptureCoinBody(_engine.CoinBody);
            // Keep both drag points under the fingers as the camera scrolls.
            Vector2 start=default,tip=default;
            if (_isDragging && moving) UpdateStroke(out start,out tip);
            if(!InLava) band.Draw(_engine,moving?dt:0,Mathf.Clamp01(_accumulator/BlazePhysicsEngine.FIXED_DT),
                _isDragging,start,tip);
            bool menuBackdrop=home || page==Page.Shop || page==Page.Menu;
            arena.Draw(_engine,cameraY,half,half*aspect,sceneClock,moving && _engine.WaitingForStroke,menuBackdrop,pos,
                band.VisibleSpan,InLava ? lavaAge : -1,2*baseHalf);
        }

        private static bool ReadPointer(out Vector2 screenPos,out bool pressed,out bool held,out bool released)
        {
            pressed = false;
            held = false;
            released = false;
            screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                return false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Touchscreen.current != null && (Touchscreen.current.primaryTouch.press.isPressed || AndroidPlatform.TouchReleased))
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                pressed = AndroidPlatform.TouchPressed;
                held = Touchscreen.current.primaryTouch.press.isPressed;
                released = AndroidPlatform.TouchReleased;
            }
#else
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
                held = true;
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
                released = true;
            }
#endif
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
            return true;
        }

        private void HandlePointerInput()
        {
            if (_engine.State != RunState.Playing || _engine.OnCord || _engine.IsInvincibleRush ||
                (practice && !_engine.WaitingForStroke))
            {
                _isDragging=false;
                return;
            }

            if(!ReadPointer(out var screenPos,out bool pressed,out bool held,out bool released))
            {
                if (_engine.WaitingForStroke) _engine.ClearCord();
                _isDragging = false;
                boostTap = default;
                return;
            }
            Vector2 gui = new Vector2(screenPos.x, Screen.height-screenPos.y);
            if (pressed && ((practice && SkipRect.Contains(gui)) || PauseRect.Contains(gui) || !_mainCam.pixelRect.Contains(screenPos)))
            {
                boostTap=default;
                return;
            }
            // Entry cancels the old stroke. Consume only a new press here,
            // and never feed that gesture to the cord or double-tap detector.
            if(_engine.Vortex.Orbiting)
            {
                if(pressed) _engine.TryReleaseVortex();
                return;
            }
            if (pressed)
            {
                // Only a fresh press can leave the wall. Finishing the stroke
                // that launched us must never count as a jump or a nitro tap.
                if(_engine.TryWallJump()) return;
                if(!practice && _engine.CanBoost) boostTap.Begin(screenPos/U,Time.unscaledTime,OnBoostMeter(gui));
                _isDragging=true;
                dragStart=dragTip=screenPos;
                drewValid=limitTick=false;
            }
            if (_isDragging && (held || released))
            {
                dragTip=screenPos;
                if (practice && released)
                {
                    if (!_engine.TryPracticeStroke(ScreenToLogicalU(dragStart),ScreenToLogicalU(dragTip)))
                        practiceRetryUntil=sceneClock+.45f;
                    _isDragging=false;
                    return;
                }
                if(boostTap.Sample(screenPos/U,Time.unscaledTime,released,released && OnBoostMeter(gui)) && _engine.TryTriggerOverdrive())
                {
                    _isDragging=false;
                    return;
                }
                UpdateStroke(out _,out _);
            }
            if (released || !held) _isDragging=false;
        }

        private void UpdateStroke(out Vector2 a,out Vector2 b)
        {
            a=ScreenToLogicalU(dragStart);
            b=ScreenToLogicalU(dragTip);
            float length=(b-a).magnitude;
            if(length<_engine.Consts.minCordLengthU)
            {
                // A tap must not destroy a previously armed band.
                if(drewValid) _engine.ClearCord();
                return;
            }
            var cord=_engine.SetOrUpdateCord(a,b);
            if(cord.RivetGate!=null)
            {
                // Latch in world space. The follow camera must not drag a snapped
                // band off its sockets while the finger is still on the screen.
                _isDragging=false;
                boostTap=default;
                PlayChordTone(12,.52f);
                iOSHapticsBridge.Play(HapticPreset.CordTensionTick);
                return;
            }
            bool atLimit=length>=_engine.CordLimit;
            if(!drewValid || (atLimit && !limitTick))
                iOSHapticsBridge.Play(HapticPreset.CordTensionTick);
            drewValid=true;
            limitTick|=atLimit;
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

        private void CancelStroke()
        {
            _isDragging=drewValid=limitTick=false;
            boostTap=default;
            band.Clear();
        }

        private void HandlePhysicsActionEvent(RunnerActionEvent evt, Vector2 posU, int param)
        {
            if(evt==RunnerActionEvent.CoinsCollected)
            {
                Pickup(posU,param);
                return;
            }
            if(evt==RunnerActionEvent.RuneTaken || evt==RunnerActionEvent.GuardBroken)
            {
                RuneFeedback(evt==RunnerActionEvent.GuardBroken);
                return;
            }
            if(evt==RunnerActionEvent.SpiritAppeared)
            {
                if(!_engine.IsInvincibleRush) wallAudio.PlayOneShot(spiritCall,.35f);
                return;
            }
            if(evt==RunnerActionEvent.SpiritCaught)
            {
                CancelStroke();
                // Blend out of the current trick without counting a cord catch.
                _kaneView.TriggerAction(RunnerActionEvent.GeyserLift);
                wallAudio.PlayOneShot(spiritLeap,.75f);
                iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                return;
            }
            if(evt==RunnerActionEvent.VortexEntered)
            {
                CancelStroke();
                _kaneView.TriggerAction(evt);
                PlayVortex(vortexPull,.64f);
                iOSHapticsBridge.Play(HapticPreset.CordCompression);
                return;
            }
            if(evt==RunnerActionEvent.VortexGold)
            {
                PlayVortex(runeSound,.44f);
                iOSHapticsBridge.Play(HapticPreset.CordTensionTick);
                return;
            }
            if(evt==RunnerActionEvent.VortexReleased)
            {
                bool perfect=param==1;
                _kaneView.TriggerAction(evt);
                PlayVortex(perfect ? vortexJet : wallLeap,perfect ? .83f : .60f);
                iOSHapticsBridge.Play(perfect ? HapticPreset.PerfectArmorSmash : HapticPreset.GoodBounce);
                if(perfect)
                {
                    _shakeTimer=.10f;
                    _shakeIntensity=.09f;
                }
                return;
            }
            if(evt==RunnerActionEvent.GeyserWarmup || evt==RunnerActionEvent.GeyserErupt)
            {
                if(!_engine.IsInvincibleRush && Mathf.Abs(posU.y-cameraY)<_mainCam.orthographicSize/.02f+64)
                    wallAudio.PlayOneShot(evt==RunnerActionEvent.GeyserErupt ? ventRush : ventRumble,.65f);
                return;
            }
            if(evt==RunnerActionEvent.CrystalPulse || evt==RunnerActionEvent.CrystalBurst)
            {
                if(Mathf.Abs(posU.y-cameraY)<_mainCam.orthographicSize/.02f+BurstCrystal.Radius)
                {
                    if(evt==RunnerActionEvent.CrystalPulse) PlayChordTone(6+param/6,.35f);
                    else wallAudio.PlayOneShot(crystalBurst,.72f);
                }
                return;
            }
            if(evt==RunnerActionEvent.HammerWallImpact)
            {
                if(Mathf.Abs(posU.y-cameraY)<_mainCam.orthographicSize/.02f)
                {
                    wallAudio.PlayOneShot(hammerThud,.46f);
                    if(_shakeTimer<=0) { _shakeTimer=.075f; _shakeIntensity=.065f; }
                }
                return;
            }
            if(evt==RunnerActionEvent.BoulderWarning)
            {
                if(!_engine.IsInvincibleRush) wallAudio.PlayOneShot(ventRumble,.68f);
                return;
            }
            if(evt==RunnerActionEvent.BoulderRelease || evt==RunnerActionEvent.BoulderSplash)
            {
                bool splash=evt==RunnerActionEvent.BoulderSplash;
                if(Mathf.Abs(posU.y-cameraY)<_mainCam.orthographicSize/.02f+(splash ? 100 : 230))
                {
                    wallAudio.PlayOneShot(hammerThud,splash ? .54f : .68f);
                    wallAudio.PlayOneShot(splash ? ventRush : crystalBurst,splash ? .71f : .25f);
                    if(_shakeTimer<=0) { _shakeTimer=splash ? .13f : .08f; _shakeIntensity=splash ? .12f : .065f; }
                }
                return;
            }
            // All airborne obstacle hits use the same recoil.
            bool recoil=evt==RunnerActionEvent.CrystalHit || evt==RunnerActionEvent.BoulderHit;
            _kaneView.TriggerAction(recoil ? RunnerActionEvent.HammerHit : evt);
            if (evt==RunnerActionEvent.BounceGood || evt==RunnerActionEvent.BouncePerfect)
            {
                band.Release(_engine);
                _isDragging=false;
            }

            switch (evt)
            {
                case RunnerActionEvent.WallRunStarted:
                case RunnerActionEvent.WallFootstep:
                    if(evt==RunnerActionEvent.WallRunStarted)
                    {
                        _isDragging=false;
                        boostTap=default;
                        iOSHapticsBridge.Play(HapticPreset.CordCompression);
                    }
                    arena.StepOnWall(posU,param,sceneClock);
                    wallAudio.PlayOneShot(wallStep,evt==RunnerActionEvent.WallRunStarted?.8f:.48f);
                    break;

                case RunnerActionEvent.GeyserLift:
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    PlayChordTone(9,.55f);
                    break;

                case RunnerActionEvent.WallRunEnded:
                    arena.Strike(posU-Vector2.right*(param*(WallRunZone.HipInset-BlazePhysicsEngine.RUNNER_RADIUS_U)),param,sceneClock);
                    wallAudio.PlayOneShot(wallLeap,.8f);
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    _shakeTimer=.09f;
                    _shakeIntensity=.08f;
                    break;

                case RunnerActionEvent.CordLoaded:
                    _isDragging=false;
                    iOSHapticsBridge.Play(_engine.Echo.Returning ? HapticPreset.CordTensionTick : HapticPreset.CordCompression);
                    PlayChordTone(-14, .18f+.15f*Mathf.Clamp01(_engine.CordDepth/32));
                    break;

                case RunnerActionEvent.BounceGood:
                    if(_engine.Echo.Returning)
                    {
                        wallAudio.PlayOneShot(echoPluck,.65f);
                        iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                        break;
                    }
                    if(_engine.ActiveCord.RivetGate!=null)
                    {
                        PlayChordTone(16,.86f);
                        iOSHapticsBridge.Play(HapticPreset.PerfectArmorSmash);
                        break;
                    }
                    PlayChordTone(0, 0.55f);
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    break;

                case RunnerActionEvent.BouncePerfect:
                    _shakeTimer = 0.12f;
                    _shakeIntensity = 0.10f;
                    PlayCombo(param);
                    iOSHapticsBridge.Play(HapticPreset.PerfectArmorSmash);
                    _bannerPopup = "PERFECT   " + param + " / 3";
                    _bannerTimer = 1.0f;
                    break;

                case RunnerActionEvent.JetWingTriggered:
                    _shakeTimer = 0.35f;
                    _shakeIntensity = 0.22f;
                    PlayRush(_wingRush,_engine.Consts.jetWingSupernovaDurationSec);
                    iOSHapticsBridge.Play(HapticPreset.JetWingRoar);
                    _bannerPopup = Copy.wings;
                    _bannerTimer = 1.8f;
                    break;

                case RunnerActionEvent.OverdriveTriggered:
                    _isDragging=false;
                    boostTap=default;
                    displayedFuel=0;
                    _shakeTimer = 0.35f;
                    _shakeIntensity = 0.20f;
                    PlayRush(_nitroJet,_engine.Consts.overdriveDurationSec);
                    iOSHapticsBridge.Play(HapticPreset.JetWingRoar);
                    _bannerPopup = Copy.nitro;
                    _bannerTimer = 2.0f;
                    break;

                case RunnerActionEvent.CrystalShattered:
                    wallAudio.PlayOneShot(crystalBurst,.6f);
                    PlayChordTone(14,.56f);
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    Notice(Copy.crystalBroken,.9f);
                    break;

                case RunnerActionEvent.CrystalHit:
                    iOSHapticsBridge.Play(HapticPreset.PerfectArmorSmash);
                    _hitstopTimer=.055f;
                    _shakeTimer=.15f;
                    _shakeIntensity=.16f;
                    Notice(Copy.crystalHit,.95f);
                    break;

                case RunnerActionEvent.HammerHit:
                case RunnerActionEvent.HammerSmashed:
                case RunnerActionEvent.BoulderHit:
                case RunnerActionEvent.BoulderSmashed:
                    bool fallingRock=evt==RunnerActionEvent.BoulderHit || evt==RunnerActionEvent.BoulderSmashed;
                    bool smashed=evt==RunnerActionEvent.HammerSmashed || evt==RunnerActionEvent.BoulderSmashed;
                    wallAudio.PlayOneShot(hammerThud,.92f);
                    if(fallingRock) wallAudio.PlayOneShot(crystalBurst,.42f);
                    iOSHapticsBridge.Play(HapticPreset.PerfectArmorSmash);
                    _hitstopTimer=smashed ? .035f : .065f;
                    _shakeTimer=.16f;
                    _shakeIntensity=.17f;
                    if(fallingRock) Notice(smashed ? Copy.boulderBroken : Copy.boulderHit,.95f);
                    else Notice(smashed ? Copy.hammerBroken : Copy.hammerHit,.95f);
                    break;

                case RunnerActionEvent.BrittleRockBlocked:
                    _hitstopTimer=.06f;
                    _shakeTimer=.12f;
                    _shakeIntensity=.12f;
                    PlayChordTone(-9,.68f);
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    _bannerPopup=Copy.cracked;
                    _bannerTimer=1.2f;
                    break;

                case RunnerActionEvent.BrittleRockSmashed:
                    iOSHapticsBridge.Play(HapticPreset.PerfectArmorSmash);
                    _hitstopTimer = 0.045f;
                    _shakeTimer = 0.18f;
                    _shakeIntensity = 0.18f;
                    PlayChordTone(7, 0.9f);
                    _bannerPopup = string.Format(Copy.shattered,_engine.TimedRune==RuneKind.Gold ? 10 : 5);
                    _bannerTimer = 0.9f;
                    break;

                case RunnerActionEvent.WallKickLeft:
                case RunnerActionEvent.WallKickRight:
                    if (_engine.InFurnace && !_engine.IsInvincibleRush)
                    {
                        arena.Strike(posU,evt==RunnerActionEvent.WallKickLeft ? 1 : -1,sceneClock);
                        _shakeTimer=.085f;
                        _shakeIntensity=.075f;
                    }
                    PlayChordTone(2, 0.5f);
                    iOSHapticsBridge.Play(HapticPreset.GoodBounce);
                    break;

                case RunnerActionEvent.LavaImpact:
                    _shakeTimer=.16f;
                    _shakeIntensity=.14f;
                    iOSHapticsBridge.Play(HapticPreset.PerfectArmorSmash);
                    PlayChordTone(-22,.82f);
                    break;

                case RunnerActionEvent.DomeSmashedClear:
                    
                    _shakeTimer = 0.40f;
                    _shakeIntensity = 0.28f;
                    PlayChordTone(12, 1.0f);
                    break;
            }
        }

        // Load after restoring the playable runner, never from a locked preview.
        private void PrepareRunnerAudio(RunnerId runner)
        {
            if(audioRunner==runner) return;
            var entry=RunnerRoster.At(RunnerRoster.IndexOf(runner));
            for(int i=0;i<comboClips.Length;i++) comboClips[i]=entry.LoadCombo(i+1);
            // The wing mix leaves the third Perfect impact to PlayCombo.
            _wingRush=entry.LoadWingRush();
            if(!_wingRush) _wingRush=Resources.Load<AudioClip>("WingRush");
            _nitroJet=entry.LoadNitro();
            if(!_nitroJet) _nitroJet=Resources.Load<AudioClip>("NitroJet");
            audioRunner=runner;
        }

        private void PlayCombo(int step)
        {
            step=Mathf.Clamp(step,1,comboClips.Length);
            var clip=comboClips[step-1];
            if(!clip)
            {
                PlayChordTone(ComboSemitones[step],.95f);
                return;
            }
            // Use the fixed-pitch source so pickups cannot bend the tail. The
            // third impact shares its frame with the separate wing rush.
            musicDuck=.24f;
            wallAudio.PlayOneShot(clip,step==3 ? .5f : .56f);
        }

        private void PlayRush(AudioClip clip,float seconds)
        {
            if(!clip || seconds<=0) return;
            musicDuck=.3f;
            _rushPaused=false;
            _rushSource.clip=clip;
            _rushSource.pitch=clip.length/seconds;
            _rushSource.volume=.56f;
            _rushSource.Play();
        }

        private void UpdateRushAudio()
        {
            if(!_rushSource || !_rushSource.clip) return;
            if(!_engine.IsInvincibleRush || (page!=Page.Running && page!=Page.Paused && page!=Page.Countdown))
            {
                _rushSource.Stop();
                _rushSource.clip=null;
                _rushPaused=false;
                return;
            }
            bool paused=page!=Page.Running;
            if(paused==_rushPaused) return;
            if(paused) _rushSource.Pause();
            else _rushSource.UnPause();
            _rushPaused=paused;
        }

        private void PlayChordTone(int semitoneOffset, float vol)
        {
            if (_sfxSource == null || _baseToneClip == null) return;
            if(vol>=.8f) musicDuck=.24f;
            _sfxSource.pitch = Mathf.Pow(1.059463f, semitoneOffset);
            // Keep quiet coin ticks intact and leave headroom for overlapping rushes and impacts.
            _sfxSource.PlayOneShot(_baseToneClip, Mathf.Min(vol,.65f));
        }

    }
}
