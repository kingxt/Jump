using UnityEditor;
using UnityEngine;
using System.IO;
public partial class Studio
{
    public static Camera cam;
    public static void Start(){
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        cam=new GameObject("Portrait").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=.61f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.132f,.098f,.177f);cam.transform.position=new Vector3(0,.04f,-3);
    }
    public static void Capture(string name,int w=600,int h=920)
    {
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        cam.targetTexture=rt;cam.aspect=(float)w/h;
        cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        File.WriteAllBytes("../"+name+".png",tex.EncodeToPNG());
        RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
    }
    public static void Inspect(){
        BakeFireSwallow.Bake();Start();
        var go=Object.Instantiate(Resources.Load<GameObject>("KaneFireSwallow"));
        foreach(var b in go.GetComponent<SkinnedMeshRenderer>().bones){
            if(b.name.StartsWith("Wing"))b.localScale=Vector3.one*.005f;
            if(b.name.StartsWith("UpperArm"))b.localRotation=Quaternion.Euler(0,0,b.name.EndsWith("R")?-13:13);
            if(b.name=="Scarf1_0")b.localRotation=Quaternion.Euler(0,0,-25);
        }
        foreach(int a in new[]{0,-38,180,90}){go.transform.rotation=Quaternion.Euler(0,a,0);Capture("view"+a);}
    }
}
