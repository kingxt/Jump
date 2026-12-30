using BlazeRush.Core;
using UnityEngine;

namespace BlazeRush.Gameplay
{
    public partial class ClimbSession
    {
        // Render the live menu skin separately. The iPhone gameplay camera can
        // keep its existing quality tier and its full-screen buffer.
        private Camera portraitCamera;
        private RenderTexture portrait;
        private GameObject portraitModel;
        private int modelLayer, originalMask;
        private int previewLayer=-1;
        private Rect portraitRect;
        private bool closeUp=true, wasSelecting;
        private float zoom, selectionAge;

        private void ReleasePortrait()
        {
            if(portraitModel) portraitModel.layer=modelLayer;
            portraitModel=null;
            if(portraitCamera)
            {
                if(_mainCam) _mainCam.cullingMask=originalMask;
                portraitCamera.enabled=false;
                portraitCamera.targetTexture=null;
                Destroy(portraitCamera.gameObject);
                portraitCamera=null;
            }
            if(portrait) Destroy(portrait);
            portrait=null;
            wasSelecting=false;
        }

        private bool PreparePortrait(int width,int height)
        {
            if(portrait && portrait.width==width && portrait.height==height)
                return portrait.IsCreated() || portrait.Create();

            if(portrait) Destroy(portrait);
            var desc=new RenderTextureDescriptor(width,height,RenderTextureFormat.ARGB32,24)
            {
                msaaSamples=4, useMipMap=false, autoGenerateMips=false
            };
            desc.msaaSamples=SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc);
            portrait=new RenderTexture(desc) { name="Runner portrait", filterMode=FilterMode.Bilinear };
            if(!portrait.Create()) return false;
            portraitCamera.targetTexture=portrait;
            portraitCamera.aspect=(float)width/height;
            return true;
        }

        private void UpdatePortrait(bool menu,float dt)
        {
            var model=_kaneView.PreviewModel;
            if(!menu || !model || U<=0)
            {
                if(portraitCamera) ReleasePortrait();
                return;
            }
            if(previewLayer<0) previewLayer=LayerMask.NameToLayer("RunnerPreview");
            if(previewLayer<0) return;
            if(!portraitCamera)
            {
                originalMask=_mainCam.cullingMask;
                _mainCam.cullingMask&=~(1<<previewLayer);
                portraitCamera=new GameObject("Menu portrait").AddComponent<Camera>();
                portraitCamera.transform.SetParent(transform,false);
                portraitCamera.orthographic=true;
                portraitCamera.cullingMask=1<<previewLayer;
                portraitCamera.clearFlags=CameraClearFlags.SolidColor;
                portraitCamera.backgroundColor=Color.clear;
                portraitCamera.allowHDR=false;
                portraitCamera.allowMSAA=true;
                portraitCamera.useOcclusionCulling=false;
                portraitCamera.farClipPlane=24;
            }
            bool selecting=page==Page.Characters;
            if(model!=portraitModel || selecting!=wasSelecting)
            {
                if(portraitModel) portraitModel.layer=modelLayer;
                portraitModel=model;
                modelLayer=model.layer;
                model.layer=previewLayer;
                wasSelecting=selecting;
                selectionAge=zoom=0;
                closeUp=true;
            }

            bool hopper=_kaneView.Current==RunnerId.Dongdong;
            bool lantern=_kaneView.Current==RunnerId.Akari;
            float top, bottom, width, scale, pelvis;
            if(selecting)
            {
                selectionAge+=dt;
                float zoomDelay=lantern ? FireSwallowMotion.LanternTurnEnd : .55f;
                zoom=Mathf.MoveTowards(zoom,closeUp && selectionAge>zoomDelay ? 1:0,dt*2.45f);
                float t=Mathf.SmoothStep(0,1,zoom);
                top=CharacterTitleY+31;
                bottom=CharacterTrayY+5;
                width=360;
                float full=(bottom-top-64)/1.1f;
                float framing=hopper ? .68f : lantern ? .47f : .435f;
                float bust=Mathf.Min(675,(bottom-top-16)/framing);
                scale=Mathf.Lerp(full,bust,t);
                pelvis=Mathf.Lerp(bottom-40-.51f*full,top+12+(lantern ? .617f : .59f)*bust,t);
            }
            else
            {
                float half=(Bottom-Top)/U*.5f;
                top=Mathf.Max(-243,89-half)+94;
                bottom=HomeTrayY-6;
                width=272;
                scale=Mathf.Min(199,(bottom-top-19)/(hopper ? 1.08f : .99f));
                pelvis=(top+bottom)*.5f+(hopper ? .028f : .055f)*scale+Mathf.Sin(sceneClock*2)*4;
            }
            portraitRect=R(-width*.5f,top,width,bottom-top);
            // Supersample smaller screens while bounding the size of the MSAA target.
            float density=Mathf.Clamp(U,2.5f,3.75f);
            if(!PreparePortrait(Mathf.CeilToInt(width*density),Mathf.CeilToInt((bottom-top)*density)))
            {
                ReleasePortrait();
                return;
            }
            float worldPerUnit=_kaneView.transform.lossyScale.y/scale;
            portraitCamera.orthographicSize=(bottom-top)*.5f*worldPerUnit;
            portraitCamera.transform.position=_kaneView.transform.position+
                new Vector3(0,(pelvis-(top+bottom)*.5f)*worldPerUnit,-10);
        }

        private void DrawPortrait(bool selecting)
        {
            if(!portrait || selecting!=wasSelecting) return;
            if(Event.current.type==EventType.Repaint)
                GUI.DrawTexture(portraitRect,portrait,ScaleMode.StretchToFill,true);
            if(!selecting) return;

            float x=140,y=CharacterTitleY;
            var toggle=At(x,y,46,46);
            bool button=ClickArea(toggle);
            if(ClickArea(portraitRect) || button)
            {
                closeUp=!closeUp;
                selectionAge=FireSwallowMotion.LanternTurnEnd;
            }
            PanelArt.Draw("Button-Tile",At(x,y,44,46),Pressed(toggle));
            PanelArt.Draw("Icon-zoom",At(x,y,30,30));
            if(!closeUp) Panel(At(x-2.35f,y-2.35f,2.35f,10),new Color32(151,255,244,255),1);
        }
    }
}
