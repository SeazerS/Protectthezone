using UnityEngine;

// Play dışında (düzenleyicideki menü önizlemesi) Destroy çalışmaz, DestroyImmediate gerekir
public static class UiYardim
{
    public static void Yok(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }
}
