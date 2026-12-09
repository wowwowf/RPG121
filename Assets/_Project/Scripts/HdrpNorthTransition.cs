using UnityEngine;
using UnityEngine.Rendering;
public sealed class HdrpNorthTransition : MonoBehaviour
{
    public Volume north;
    public float startZ=98f;
    public float endZ=163f;
    void LateUpdate()
    {
        if(north)north.weight=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(startZ,endZ,transform.position.z));
    }
}
