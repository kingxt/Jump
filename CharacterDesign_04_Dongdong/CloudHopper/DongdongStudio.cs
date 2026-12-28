using UnityEngine;

using BlazeRush.Core;
using BlazeRush.Gameplay;
using System.IO;

public class DongdongStudio
{
    public static Camera cam;
    public static void Start(){
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        cam=new GameObject("Portrait").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=.61f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.132f,.098f,.177f);cam.transform.position=new Vector3(0,.04f,-3);
    }
    public static void Capture(string name,int w=920,int h=920)
    {
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        cam.targetTexture=rt;cam.aspect=(float)w/h;
        cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes("../"+name+".png",tex.EncodeToPNG());
        RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
    }
    public static void Render()
    {
        Directory.CreateDirectory("../dong");
        BakeCloudHopper.Bake();
        Start();
        var go=Object.Instantiate(Resources.Load<GameObject>("DongdongCloudHopper"));
        foreach(int a in new[]{0,-38,180,90}){go.transform.rotation=Quaternion.Euler(0,a,0);Capture("dong/view"+a);}
        cam.orthographicSize=.321f;
        cam.transform.position=new Vector3(0,.315f,-3);
        foreach(int a in new[]{0,20,-38,-75,180}){go.transform.rotation=Quaternion.Euler(0,a,0);Capture("dong/head"+a,550,550);}
        go.transform.rotation=Quaternion.Euler(0,-15,0);
        cam.backgroundColor=new Color(.09f,.066f,.17f,0);
        var rt=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        cam.targetTexture=rt;cam.aspect=1;
        cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(256,256,TextureFormat.RGBA32,false);tex.ReadPixels(new Rect(0,0,256,256),0,0);tex.Apply();
        File.WriteAllBytes("../dong/Portrait-Dongdong.png",tex.EncodeToPNG());
        RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
        cam.backgroundColor=new Color(.092f,.053f,.321f);
        go.transform.rotation=Quaternion.identity;
        go.transform.position=new Vector3(0,0,0);
        var side=Object.Instantiate(go);
        side.transform.position=new Vector3(.642f,0,0);side.transform.rotation=Quaternion.Euler(0,-37,0);
        var sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
        sheet.LoadImage(File.ReadAllBytes("DongdongConcept.png"));
        var board=GameObject.CreatePrimitive(PrimitiveType.Quad);
        var mat=new Material(Shader.Find("Unlit/Texture"));mat.mainTexture=sheet;
        board.transform.position=new Vector3(-.642f,.315f,0);
        board.transform.localScale=new Vector3(.642f,.642f,1);
        mat.mainTextureScale=new Vector2(.642f*4f/.006f/sheet.width,.642f*4f/.006f/sheet.height);
        mat.mainTextureOffset=new Vector2(861.5f/sheet.width,1-(326f-((.315f-.006f*49)/.006f*4f))/sheet.height)-mat.mainTextureScale*.5f;
        board.GetComponent<MeshRenderer>().sharedMaterial=mat;
        Capture("dong/Comparison",1800,600);
        Start();
        var view=new GameObject("preview").AddComponent<KaneRunnerView>();
        view.SelectRunner(RunnerId.Dongdong);
        view.Preview(Vector3.zero,1.45f);
        Capture("dong/Select",960,960);
        cam.orthographicSize=.35f;cam.transform.position=new Vector3(0,.277f,-3);
        Capture("dong/Wave",800,710);
        cam.orthographicSize=.68f;cam.transform.position=new Vector3(0,.04f,-3);
        var skin=view.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh=new Mesh();
        var proxy=new GameObject("Pose");
        proxy.AddComponent<MeshFilter>().sharedMesh=mesh;
        var display=proxy.AddComponent<MeshRenderer>();
        display.sharedMaterial=skin.sharedMaterial;
        skin.enabled=false;
        var block=new MaterialPropertyBlock();
        void Draw(string label,int width,int height)
        {
            skin.BakeMesh(mesh);
            skin.GetPropertyBlock(block);
            display.SetPropertyBlock(block);
            Capture("dong/"+label,width,height);
        }
        view.SyncFrame(Vector3.zero,new Vector2(0,810),false,false,.02f,true);
        Draw("Home",920,920);
        view.SyncFrame(Vector3.zero,new Vector2(0,900),true,true,.4f);
        Draw("Fly",920,920);
        Directory.CreateDirectory("../dong/frames");
        view.ResetPose();
        for (int i=0;i<264;i++)
        {
            if(i<110) view.Preview(Vector3.zero,1f/30);
            else
            {
                if(i==159)view.TriggerAction(RunnerActionEvent.BouncePerfect);
                if(i==208)view.TriggerAction(RunnerActionEvent.JetWingTriggered);
                view.SyncFrame(Vector3.zero,new Vector2(0,810),false,i>=208,1f/30,i<158);
            }
            float zoom=Mathf.SmoothStep(0,1,Mathf.Clamp01((i-23)/14f))*
                (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((i-76)/17f)));
            cam.orthographicSize=Mathf.Lerp(.73f,.396f,zoom);
            cam.transform.position=new Vector3(0,Mathf.Lerp(.043f,.25f,zoom),-3);
            Draw("frames/f"+i.ToString("D3"),840,900);
        }
    }
}
