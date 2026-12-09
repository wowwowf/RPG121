using UnityEngine;
[RequireComponent(typeof(Camera))]
public sealed class NorthGateForestFinish:MonoBehaviour
{
 public Material finish;
 int previousAA,previousLights;float previousDistance;ShadowResolution previousResolution;
 void OnEnable(){
  GetComponent<Camera>().depthTextureMode|=DepthTextureMode.DepthNormals;
  previousAA=QualitySettings.antiAliasing;previousLights=QualitySettings.pixelLightCount;previousDistance=QualitySettings.shadowDistance;previousResolution=QualitySettings.shadowResolution;
  QualitySettings.antiAliasing=4;QualitySettings.pixelLightCount=8;QualitySettings.shadowDistance=95;QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
 }
 void OnDisable(){QualitySettings.antiAliasing=previousAA;QualitySettings.pixelLightCount=previousLights;QualitySettings.shadowDistance=previousDistance;QualitySettings.shadowResolution=previousResolution;}
 void OnRenderImage(RenderTexture source,RenderTexture destination){
  if(finish)Graphics.Blit(source,destination,finish);else Graphics.Blit(source,destination);
 }
}