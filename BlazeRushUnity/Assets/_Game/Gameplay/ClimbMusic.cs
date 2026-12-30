using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        const string MusicPreference="Blaze.Music.Enabled";
        AudioSource music;
        AudioLowPassFilter musicFilter;
        bool musicEnabled,musicSuspended,musicStarted;
        float musicDuck;

        void SetupMusic()
        {
            var clip=Resources.Load<AudioClip>("MagmaRise");
            if(!clip) return;
            // A separate object keeps the menu filter and loop pitch off the gameplay cues.
            var track=new GameObject("Magma Rise");
            track.transform.SetParent(transform,false);
            music=track.AddComponent<AudioSource>();
            music.playOnAwake=false;
            music.loop=true;
            music.spatialBlend=0;
            music.volume=0;
            music.clip=clip;
            musicFilter=track.AddComponent<AudioLowPassFilter>();
            musicFilter.cutoffFrequency=1900;
            musicEnabled=PlayerPrefs.GetInt(MusicPreference,1)!=0;
        }

        // Keep a single playhead across retries. Use unscaled time for menu transitions.
        void LateUpdate()
        {
            if(!music || musicSuspended) return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
            bool running=page==Page.Running;
            bool rush=running && _engine.IsInvincibleRush;
            bool silent=!musicEnabled || page==Page.Paused;
            float target=silent ? 0 : running ? (rush ? .31f : .25f) : (page==Page.Results || page==Page.Revive) ? .09f : .13f;
            float cutoff=running ? (rush ? 21000 : 15500) : page==Page.Countdown ? 3600 : 1900;
            musicDuck=Mathf.Max(0,musicDuck-dt);
            if(musicDuck>0) target*=Mathf.Lerp(1,.70f,Mathf.Clamp01(musicDuck/.16f));
            if(!silent && !music.isPlaying)
            {
                if(musicStarted) music.UnPause();
                else { music.Play(); musicStarted=true; }
            }
            float rate=silent ? 1.8f : music.volume>target ? 1.6f : .36f;
            music.volume=Mathf.MoveTowards(music.volume,target,dt*rate);
            if(silent && music.volume==0 && music.isPlaying) music.Pause();
            if(Mathf.Abs(musicFilter.cutoffFrequency-cutoff)>1)
                musicFilter.cutoffFrequency=Mathf.MoveTowards(musicFilter.cutoffFrequency,cutoff,dt*31000);
        }

        void MusicButton(Rect rect)
        {
            if(!music) return;
            if(ClickArea(rect))
            {
                musicEnabled=!musicEnabled;
                PlayerPrefs.SetInt(MusicPreference,musicEnabled?1:0);
                PlayerPrefs.Save();
            }
            Vector2 c=rect.center;
            float u=U;
            Rect Part(float x,float y,float w,float h) => new Rect(c.x+x*u,c.y+y*u,w*u,h*u);
            PanelArt.Draw("Button-Tile",Part(-20,-20,40,40),Pressed(rect));
            PanelArt.Draw("Icon-music",Part(-16,-16,32,32));
            if(!musicEnabled)
            {
                var saved=GUI.matrix;
                GUIUtility.RotateAroundPivot(45,c);
                Panel(Part(-15,-3,30,6),Tile,3);
                Panel(Part(-15,-1.3f,30,2.6f),Red,2);
                GUI.matrix=saved;
            }
        }
    }
}
