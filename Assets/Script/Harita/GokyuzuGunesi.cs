using UnityEngine;

// gökteki güneş diski ışığın yönünü takip etsin
[ExecuteAlways]
public class GokyuzuGunesi : MonoBehaviour
{
    [Tooltip("Bos = RenderSettings.sun")]
    public Light gunes;

    static readonly int YonId = Shader.PropertyToID("_KarantinaGunesYonu");

    void Update()
    {
        Light l = gunes != null ? gunes : RenderSettings.sun;
        if (l != null) Shader.SetGlobalVector(YonId, -l.transform.forward);
    }
}
