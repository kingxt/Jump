using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

public static class BakeCloudHopper
{
    const string Dir="Assets/_Game/Resources/";
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    public static void Bake()
    {
        var root=new GameObject("DongdongCloudHopper");
        using(var r=new BinaryReader(File.OpenRead("dong.bin")))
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
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"CloudHopper.asset");
            bool fresh=!mesh;
            if(fresh)mesh=new Mesh();
            else mesh.Clear();
            mesh.name="CloudHopper"; mesh.vertices=verts; mesh.normals=normals; mesh.colors32=colors;
            mesh.SetUVs(0,uv);
            mesh.triangles=indices;mesh.bindposes=bind;mesh.boneWeights=weights; mesh.RecalculateBounds();
            if(fresh)AssetDatabase.CreateAsset(mesh,Dir+"CloudHopper.asset");
            else EditorUtility.SetDirty(mesh);
            // Only pack the face region of the original concept sheet.
            // Its UV origin and extent match face_uv() in sculpt.py.
            var sheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!sheet.LoadImage(File.ReadAllBytes("DongdongConcept.png")) || sheet.width!=1536 || sheet.height!=1024)
                throw new InvalidDataException("Expected 1536x1024 Dongdong sheet");
            var face=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"CloudHopperFace.asset");
            bool createFace=!face;
            if(createFace) face=new Texture2D(256,288,TextureFormat.RGBA32,true);
            else if(face.width!=256 || face.height!=288 || face.mipmapCount<2)
                face.Reinitialize(256,288,TextureFormat.RGBA32,true);
            face.name="CloudHopperFace";
            face.wrapMode=TextureWrapMode.Clamp;
            face.filterMode=FilterMode.Trilinear;
            face.SetPixels(sheet.GetPixels(734,sheet.height-162-288,256,288));
            face.Apply(true);
            Object.DestroyImmediate(sheet);
            if(createFace) AssetDatabase.CreateAsset(face,Dir+"CloudHopperFace.asset");
            else EditorUtility.SetDirty(face);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"CloudHopper.mat");
            if(!mat)
            {
                mat=new Material(Shader.Find("BlazeRush/FireSwallow"));
                AssetDatabase.CreateAsset(mat,Dir+"CloudHopper.mat");
            }
            AssetDatabase.SaveAssets();
            face=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"CloudHopperFace.asset");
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
                if(joint.name.StartsWith("Puff")) joint.localScale=Vector3.one*.001f;
                if(joint.name=="Tail") joint.localRotation=Quaternion.Euler(0,-51,0);
                if(joint.name=="Needle") joint.localRotation=Quaternion.Euler(0,0,-38);
                if(joint.name.StartsWith("Foot"))
                    joint.localRotation=Quaternion.Euler(0,joint.name.EndsWith("R") ? 10 : -10,0);
            }
            AssetDatabase.SaveAssets();
            PrefabUtility.SaveAsPrefabAsset(root,Dir+"DongdongCloudHopper.prefab");
            Debug.Log("Baked "+mesh.vertexCount+" vertices");
            Object.DestroyImmediate(root);
        }
    }
}
