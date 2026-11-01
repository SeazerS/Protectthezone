using UnityEngine;

// Karantina gunduz gokyuzu (shader "Karantina/Gokyuzu Gunduz") gunes diskini ve bulut aydinlatmasini sahnedeki gunes
// isiginin yonune gore cizer: GeceGunduzSistemi gunesi dondurdukce gokteki gunes de ayni yerde kalir. Bu bilesen
// yonu her karede (editorde de) shader'a verir.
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
