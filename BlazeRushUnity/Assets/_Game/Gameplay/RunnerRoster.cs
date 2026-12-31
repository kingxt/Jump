using System;
using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    // Display order is independent of the IDs in existing saves.
    public readonly struct RunnerEntry
    {
        public readonly RunnerId Id;
        public readonly string Prefab, Portrait;
        public readonly Color Accent;
        public readonly Func<PanelText, (string name,string title)> Labels;

        public AudioClip LoadCombo(int step) => Resources.Load<AudioClip>($"Combo/{Id}-{step}");
        public AudioClip LoadWingRush() => Resources.Load<AudioClip>($"Wings/{Id}");
        public AudioClip LoadNitro() => Resources.Load<AudioClip>($"Nitro/{Id}");

        internal RunnerEntry(RunnerId id,string prefab,Color32 accent,Func<PanelText,(string,string)> labels)
        {
            Id=id;
            Prefab=prefab;
            Portrait="Portrait-"+id;
            Accent=accent;
            Labels=labels;
        }
    }

    public static class RunnerRoster
    {
        static readonly RunnerEntry[] entries =
        {
            new(RunnerId.Kane,"KaneFireSwallow",new Color32(255,186,71,255),t=>(t.kane,t.fireSwallow)),
            new(RunnerId.Mio,"MioEchoBat",new Color32(98,240,221,255),t=>(t.mio,t.echoBat)),
            new(RunnerId.Saku,"SakuMoonCrow",new Color32(206,244,73,255),t=>(t.saku,t.moonCrow)),
            new(RunnerId.Dongdong,"DongdongCloudHopper",new Color32(108,202,255,255),t=>(t.dongdong,t.cloudHopper)),
            new(RunnerId.Akari,"AkariGoldfishLantern",new Color32(255,120,93,255),t=>(t.akari,t.goldfishLantern))
        };

        public static int Count => entries.Length;
        public static RunnerEntry At(int index) => entries[index];

        public static int IndexOf(RunnerId id)
        {
            for(int i=0;i<entries.Length;i++)
                if(entries[i].Id==id) return i;
            return -1;
        }
    }
}
