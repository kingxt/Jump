using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

public static class BakeFireSwallow
{
    const string Dir="Assets/_Game/Resources/";
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    public static void Bake()
    {
        var root=new GameObject("KaneFireSwallow");
        using(var r=new BinaryReader(File.OpenRead("fire.bin")))
        {
            int count=r.ReadInt32(), n=r.ReadInt32(), length=r.ReadInt32();
            var bones=new Transform[count];
            var bind=new Matrix4x4[count];
            for(int i=0;i<count;i++)
            {
                var tr=bones[i]=new GameObject(r.ReadString()).transform;
                int parent=r.ReadInt32();
                tr.SetParent(parent<0 ? root.transform : bones[parent],false);
                tr.position=V(r);
                bind[i]=tr.worldToLocalMatrix;
            }
            var verts=new Vector3[n]; var normals=new Vector3[n]; var colors=new Color32[n];
            var weights=new BoneWeight[n]; var indices=new int[length];
            for(int i=0;i<n;i++)
            {
                verts[i]=V(r); normals[i]=V(r);
                colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                int a=r.ReadByte(),b=r.ReadByte();float w=r.ReadSingle();
                if(w>.5f) { int tmp=a; a=b; b=tmp; w=1f-w; }
                weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-w,weight1=w};
            }
            var uv=new List<Vector3>(n);
            for(int i=0;i<n;i++) uv.Add(V(r));
            for(int j=0;j<length;j++)indices[j]=r.ReadInt32();
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"FireSwallow.asset");
            bool fresh=!mesh;
            if(fresh)mesh=new Mesh();
            else mesh.Clear();
            mesh.name="FireSwallow"; mesh.vertices=verts; mesh.normals=normals; mesh.colors32=colors;
            mesh.SetUVs(0,uv);
            mesh.triangles=indices;mesh.bindposes=bind;mesh.boneWeights=weights; mesh.RecalculateBounds();
            if(fresh)AssetDatabase.CreateAsset(mesh,Dir+"FireSwallow.asset");
            else EditorUtility.SetDirty(mesh);
            // Only pack the face region of the original concept sheet.
            // Its UV origin and extent match face_uv() in sculpt.py.
            var sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!sheet.LoadImage(File.ReadAllBytes("KaneConcept.png")) || sheet.width!=1536 || sheet.height!=1024)
                throw new InvalidDataException("Expected 1536x1024 Kane sheet");
            var face=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"FireSwallowFace.asset");
            bool createFace=!face;
            if(createFace) face=new Texture2D(128,128,TextureFormat.RGBA32,true);
            face.name="FireSwallowFace";
            face.wrapMode=TextureWrapMode.Clamp;
            face.filterMode=FilterMode.Trilinear;
            face.SetPixels(sheet.GetPixels(817,sheet.height-94-128,128,128));
            face.Apply(true);
            File.WriteAllBytes("../KaneFace.png",face.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            if(createFace) AssetDatabase.CreateAsset(face,Dir+"FireSwallowFace.asset");
            else EditorUtility.SetDirty(face);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"FireSwallow.mat");
            if(!mat)
            {
                mat=new Material(Shader.Find("BlazeRush/FireSwallow"));
                AssetDatabase.CreateAsset(mat,Dir+"FireSwallow.mat");
            }
            AssetDatabase.SaveAssets();
            face=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"FireSwallowFace.asset");
            if(!face) throw new InvalidDataException("Missing baked face texture");
            mat.SetTexture("_FaceMap",face);
            EditorUtility.SetDirty(mat);
            var skin=root.AddComponent<SkinnedMeshRenderer>();
            skin.rootBone=bones[0];skin.bones=bones;skin.sharedMesh=mesh;skin.sharedMaterial=mat;
            skin.localBounds=new Bounds(Vector3.zero,Vector3.one*1.6f);
            skin.quality=SkinQuality.Bone2;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows=false;
            foreach (var joint in bones)
            {
                if(joint.name.StartsWith("Wing")) joint.localScale=Vector3.one*.001f;
                if(joint.name.StartsWith("UpperArm"))
                    joint.localRotation=Quaternion.Euler(0,0,joint.name.EndsWith("R") ? -12 : 12);
                if(joint.name.StartsWith("Thigh"))
                    joint.localRotation=Quaternion.Euler(0,0,joint.name.EndsWith("R") ? -3.8f : 3.8f);
                if(joint.name=="Scarf0_0") joint.localRotation=Quaternion.Euler(0,-7,6);
                if(joint.name=="Scarf1_0") joint.localRotation=Quaternion.Euler(0,-7,-12);
                if(joint.name.StartsWith("Scarf") && !joint.name.EndsWith("_0"))
                    joint.localRotation=Quaternion.Euler(0,0,-5);
            }
            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAsset(root,Dir+"KaneFireSwallow.prefab");
            Debug.Log("Baked "+mesh.vertexCount+" vertices");
            Object.DestroyImmediate(root);
        }
    }
}
