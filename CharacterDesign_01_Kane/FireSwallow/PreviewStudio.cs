using UnityEngine;
using UnityEditor;
using System.IO;
using BlazeRush.Gameplay;
using BlazeRush.Core;

public partial class Studio
{
    public static void Preview()
    {
        Action();
        Start();
        var runner=new GameObject("Actor").AddComponent<KaneRunnerView>();
        runner.InitializeView();
        var skin=runner.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh=new Mesh();
        skin.enabled=false;
        var model=new GameObject("Preview");
        model.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mr=model.AddComponent<MeshRenderer>();
        mr.sharedMaterial=skin.sharedMaterial;
        var props=new MaterialPropertyBlock();
        cam.orthographicSize=.712f;
        Directory.CreateDirectory("../frames");
        int frames=0;
        void Draw()
        {
            skin.BakeMesh(mesh);
            skin.GetPropertyBlock(props);mr.SetPropertyBlock(props);
            cam.transform.position=new Vector3(0,skin.rootBone.position.y+.024f,-3);
            Capture("frames/k"+(frames++).ToString("D4"),800,900);
        }
        for(int i=0;i<96;i++)
        {
            model.transform.rotation=Quaternion.Euler(0,Mathf.SmoothStep(0,-360,i/95f),0);
            Draw();
            if(i==0 || i==47) Capture(i==0?"Front":"Back",800,960);
        }
        model.transform.rotation=Quaternion.identity;
        void Pose(int length, float x,float y,float finish,bool wings=false,bool home=false,RunnerActionEvent evt=RunnerActionEvent.None,float speed=.52f)
        {
            if(evt!=RunnerActionEvent.None)runner.TriggerAction(evt);
            for(int j=0;j<length;j++){
                var v=new Vector2(x,Mathf.Lerp(y,finish,(float)j/length));
                for(int k=0;k<2;k++)runner.SyncFrame(Vector3.zero,v,evt==RunnerActionEvent.BouncePerfect,wings,speed/60f,home);
                Draw();
            }
        }
        Pose(50,0,0,0,false,true,RunnerActionEvent.None,1);
        Pose(32,0,600,-650);
        Pose(43,0,870,55,false,false,RunnerActionEvent.BounceGood);
        Pose(21,0,55,-560);
        Pose(46,150,910,100,false,false,RunnerActionEvent.BouncePerfect);
        Pose(26,-380,470,190,false,false,RunnerActionEvent.WallKickRight);
        Pose(26,370,570,130,false,false,RunnerActionEvent.WallKickLeft);
        Pose(20,0,60,-600);
        Pose(44,0,1640,1640,true,false,RunnerActionEvent.JetWingTriggered);
        Pose(24,0,600,90);
        Debug.Log("Rendered "+frames+" frames");
    }
}
