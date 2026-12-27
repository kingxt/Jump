using BlazeRush.Gameplay;
using BlazeRush.Core;
using UnityEngine;
using System.IO;
public partial class Studio
{
    public static void Action(){
        BakeFireSwallow.Bake(); Start();
        var go=new GameObject("Kane");
        var runner=go.AddComponent<KaneRunnerView>();runner.InitializeView();
        var skin=runner.GetComponentInChildren<SkinnedMeshRenderer>();
        var bones=skin.bones;
        var baked=new Mesh();
        var proxy=new GameObject("Baked pose");
        proxy.AddComponent<MeshFilter>().sharedMesh=baked;
        proxy.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;
        skin.enabled=false;
        cam.orthographicSize=.65f;
        var clips=new[]{"Showcase","Ascend","Fall","Backflip","SpinKick","WallLeft","WallRight","JetWings"};
        var triggers=new[]{RunnerActionEvent.None,RunnerActionEvent.None,RunnerActionEvent.None,RunnerActionEvent.BounceGood,RunnerActionEvent.BouncePerfect,RunnerActionEvent.WallKickLeft,RunnerActionEvent.WallKickRight,RunnerActionEvent.JetWingTriggered};
        var frame=new[]{12,15,24,17,19,10,10,22};
        using(var w=new BinaryWriter(File.Open("../motion.bin",FileMode.Create))){
            foreach(string clip in clips){
                int k=System.Array.IndexOf(clips,clip);
                var v=new Vector2(k==5?340:k==6?-340:0,k==2?-530:810);
                runner.ResetPose();
                for(int i=0;i<24;i++)runner.SyncFrame(Vector3.zero,k==3||k==4?Vector2.down*500:v,false,false,1f/60,k==0);
                runner.TriggerAction(triggers[k]);
                int frames= k==0?82:k==3?42:k==4?46:k==5||k==6?31:60;
                w.Write(frames);
                for(int i=0;i<frames;i++){
                    runner.SyncFrame(Vector3.zero,v,k==4,k==7,1f/60,k==0);
                    foreach(var tr in bones){
                        var p=tr.localPosition;var q=tr.localRotation;var s=tr.localScale;
                        w.Write(p.x);w.Write(p.y);w.Write(p.z);w.Write(q.x);w.Write(q.y);w.Write(q.z);w.Write(q.w);w.Write(s.x);w.Write(s.y);w.Write(s.z);
                    }
                    if(i==frame[k]){
                        cam.transform.position=new Vector3(0,bones[0].position.y+.028f,-3);
                        skin.BakeMesh(baked);
                        Capture(clip,k==0?820:510,k==0?920:520);
                    }
                }
            }
        }
    }
}
