using UnityEngine;

public class MidasShaderController : MonoBehaviour
{
    private static readonly int MidasID = Shader.PropertyToID("_MidasPosition");

    void Update()
    {
        Shader.SetGlobalVector(
            MidasID,
            transform.position);
    }
}