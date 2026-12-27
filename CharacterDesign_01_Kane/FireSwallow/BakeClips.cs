using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Collections.Generic;

public static class BakeClips
{
    const string Dir="Assets/_Game/FireSwallowClips";
    const int Rate=60;
    static readonly string[] Fields = {
        "m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z",
        "m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w",
        "m_LocalScale.x","m_LocalScale.y","m_LocalScale.z"
    };
    public static void Bake()
    {
        var go=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("KaneFireSwallow"));
        var bones=go.GetComponent<SkinnedMeshRenderer>().bones;
        if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets/_Game","FireSwallowClips");
        using (var input = new BinaryReader(File.OpenRead("../motion.bin")))
        foreach(var name in new[]{"Showcase","Ascend","Fall","Backflip","SpinKick","WallLeft","WallRight","JetWings"})
        {
            int frames=input.ReadInt32();
            var sample=new float[frames,bones.Length,10];
            for(int i=0;i<frames;i++)
            for(int b=0;b<bones.Length;b++)
            {
                for(int k=0;k<10;k++) sample[i,b,k]=input.ReadSingle();
                float dot=0;
                if(i>0) for(int k=3;k<7;k++)dot+=sample[i,b,k]*sample[i-1,b,k];
                if(dot<0) for(int k=3;k<7;k++)sample[i,b,k]*=-1;
            }
            string path=Dir+"/"+name+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool fresh=clip==null;
            if(fresh)clip=new AnimationClip();
            else clip.ClearCurves();
            clip.name=name;clip.frameRate=Rate;
            var curves=new List<AnimationCurve>();
            var bindings=new List<EditorCurveBinding>();
            for(int b=0;b<bones.Length;b++)
            {
                string joint=AnimationUtility.CalculateTransformPath(bones[b],go.transform);
                for(int k=0;k<10;k++)
                {
                    if(k<3 && b!=0)continue;
                    if(k>=7 && !(bones[b].name.StartsWith("Wing")||bones[b].name=="Core"))continue;
                    var keys=new List<Keyframe>();
                    for(int i=0;i<frames;i++)
                    {
                        int a=Math.Max(i-1,0),c=Math.Min(i+1,frames-1);
                        float tangent=(sample[c,b,k]-sample[a,b,k])*Rate/(c-a);
                        keys.Add(new Keyframe((float)i/Rate,sample[i,b,k],tangent,tangent));
                    }
                    curves.Add(new AnimationCurve(keys.ToArray()));
                    bindings.Add(EditorCurveBinding.FloatCurve(joint,typeof(Transform),Fields[k]));
                }
            }
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
            clip.EnsureQuaternionContinuity();
            if(fresh)AssetDatabase.CreateAsset(clip,path);
            EditorUtility.SetDirty(clip);
            for(int i=0;i<frames;i++)
            {
                clip.SampleAnimation(go,(float)i/Rate);
                for(int b=0;b<bones.Length;b++)
                {
                    var q=new Quaternion(sample[i,b,3],sample[i,b,4],sample[i,b,5],sample[i,b,6]);
                    if(Mathf.Abs(Quaternion.Dot(q,bones[b].localRotation))<.9999f ||
                       Vector3.Distance(bones[b].localPosition,new Vector3(sample[i,b,0],sample[i,b,1],sample[i,b,2]))>.0001f ||
                       Vector3.Distance(bones[b].localScale,new Vector3(sample[i,b,7],sample[i,b,8],sample[i,b,9]))>.0001f)
                        throw new InvalidDataException(name+" at frame "+i+" "+bones[b].name);
                }
            }
            Debug.Log("Verified clip "+name+" with "+frames+" samples");
        }
        AssetDatabase.SaveAssets();
        UnityEngine.Object.DestroyImmediate(go);
    }
}
