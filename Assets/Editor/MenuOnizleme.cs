using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Ana menünün yeni hali (düğmeler, başlık, arka plan, bölüm seç, sicil, rütbe...) oyun başlarken kodla kuruluyor; Play'e basmadan
// Game görünümünde sahnedeki eski hali görünüyordu. Burada AnaMenu sahnesi açıkken menü tuvalinin bir kopyası kurulur, aynı
// kod kopyanın üstünde çalışır ve Game görünümünde asıl tuvalin üstünde durur. Kopya sahneye KAYDEDİLMEZ (DontSave), Play'e girerken
// ve kodlar yeniden derlenirken kaldırılır, Play'den çıkınca yeniden kurulur. Asıl sahne nesnelerine dokunulmaz.
// Menü: Oyun > Menu Onizleme
[InitializeOnLoad]
public static class MenuOnizleme
{
    const string KokAdi = "[ONIZLEME - kaydedilmez] Menu";
    const string MenuAdi = "[ONIZLEME] AnaMenu";
    const string OtoAnahtar = "MenuOnizleme_Oto";
    const string PanelAnahtar = "MenuOnizleme_Panel";

    static GameObject kok, menuGo;
    static AnaMenu menu;
    static bool hata;

    public static bool Acik => kok != null;
    public static bool Otomatik { get => EditorPrefs.GetBool(OtoAnahtar, true); set => EditorPrefs.SetBool(OtoAnahtar, value); }
    public static string SonPanel => EditorPrefs.GetString(PanelAnahtar, "Ana");

    static MenuOnizleme()
    {
        EditorApplication.playModeStateChanged += PlayDegisti;
        AssemblyReloadEvents.beforeAssemblyReload += Kaldir;
        EditorSceneManager.sceneOpened += (s, m) => Sonra();
        EditorSceneManager.sceneClosing += (s, k) => Kaldir();
        Sonra();
    }

    static void PlayDegisti(PlayModeStateChange d)
    {
        if (d == PlayModeStateChange.ExitingEditMode) Kaldir();
        else if (d == PlayModeStateChange.EnteredEditMode) Sonra();
    }

    static void Sonra() => EditorApplication.delayCall += Oto;

    static void Oto()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!Otomatik || hata || kok != null || Orijinal() == null) return;
        Goster(null);
    }

    // sahnedeki asıl AnaMenu (önizlemenin kendi kopyası değil)
    static AnaMenu Orijinal()
    {
        foreach (var a in Object.FindObjectsOfType<AnaMenu>(true))
            if (a != menu && (a.hideFlags & HideFlags.DontSave) == 0 && a.anaPanel != null && a.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(a)) return a;
        return null;
    }

    // panel: "Ana", "Harita", "Sicil", "Ayarlar", "Nasil", "Yukleme" (null = en son bakılan)
    public static void Goster(string panel)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        panel = string.IsNullOrEmpty(panel) ? SonPanel : panel;
        EditorPrefs.SetString(PanelAnahtar, panel);
        if (kok == null) Kur();
        if (kok == null || menu == null) return;
        try
        {
            menu.OnizlemePaneli(panel);
            Oturt();
        }
        catch (Exception e) { Hatali(e); }
    }

    static void Kur()
    {
        Kaldir();
        var asil = Orijinal();
        if (asil == null) return;
        Canvas tuval = asil.anaPanel.GetComponentInParent<Canvas>();
        if (tuval == null) return;
        tuval = tuval.rootCanvas;
        Scene sahne = asil.gameObject.scene;
        try
        {
            kok = Object.Instantiate(tuval.gameObject);
            kok.name = KokAdi;
            SceneManager.MoveGameObjectToScene(kok, sahne);
            kok.GetComponent<Canvas>().sortingOrder = tuval.sortingOrder + 100;

            menuGo = new GameObject(MenuAdi);
            SceneManager.MoveGameObjectToScene(menuGo, sahne);
            menu = menuGo.AddComponent<AnaMenu>();
            EditorUtility.CopySerialized(asil, menu);
            Esle(menu, tuval.transform, kok.transform);

            Canvas.ForceUpdateCanvases();
            menu.ArayuzuKur(true);
            // ayar paneli de oyundaki gibi giyinsin (bölüm başlıkları, değerler, pahlı düğmeler; 21.11)
            if (menu.ayarlarPanel != null) SettingsManager.PaneliGiydir(menu.ayarlarPanel.transform as RectTransform, null);
            // 05.12: dil İngilizceyse sahnede kayıtlı Türkçe yazılar da önizlemede çevrilsin
            if (Dil.Ingilizce) DilTarayici.Cevir(kok, Dil.Kod.EN);
            Oturt();
        }
        catch (Exception e) { Hatali(e); }
    }

    static void Hatali(Exception e)
    {
        hata = true;
        Debug.LogWarning("[Menu onizleme] kurulamadi, otomatik gosterme bu oturumda durdu (Oyun > Menu Onizleme > Yenile ile tekrar dene): " + e);
        Kaldir();
    }

    // zamana bağlı parçalar (düğme girişi, başlık harfleri, arka plan) Play'siz sakin durumda donsun, sonra kaydedilmeyecek işaretle
    static void Oturt()
    {
        if (kok == null) return;
        Canvas.ForceUpdateCanvases();
        foreach (var m in kok.GetComponentsInChildren<MenuDugmesi>(true)) m.SakinDurum();
        foreach (var m in kok.GetComponentsInChildren<MenuBasligi>(true)) m.SakinDurum();
        foreach (var m in kok.GetComponentsInChildren<MenuArkaPlan>(true)) m.SakinDurum();
        foreach (var m in kok.GetComponentsInChildren<HaritaKartiAtmosfer>(true)) m.SakinDurum();
        foreach (var t in kok.GetComponentsInChildren<TMPro.TextMeshProUGUI>(false)) t.ForceMeshUpdate();
        Isaretle(kok);
        Isaretle(menuGo);
        Canvas.ForceUpdateCanvases();
        InternalEditorUtility.RepaintAllViews();
    }

    // sahneye ve prefab'a kaydedilmesin
    static void Isaretle(GameObject g)
    {
        if (g == null) return;
        foreach (var t in g.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.hideFlags = HideFlags.DontSave;
            foreach (var c in t.GetComponents<Component>()) if (c != null) c.hideFlags = HideFlags.DontSave;
        }
    }

    public static void Kaldir()
    {
        Sil(kok);
        Sil(menuGo);
        kok = null; menuGo = null; menu = null;
        // domain yeniden yüklenince statik alanlar boşalır: adıyla kalıntıları da sil (Find yalnız aktif nesneleri bulur, önizleme hep aktif)
        for (int i = 0; i < 4; i++)
        {
            GameObject g = GameObject.Find(KokAdi);
            if (g == null) g = GameObject.Find(MenuAdi);
            if (g == null) break;
            Sil(g);
        }
        InternalEditorUtility.RepaintAllViews();
    }

    static void Sil(GameObject g)
    {
        if (g == null) return;
        foreach (var b in g.GetComponentsInChildren<MenuBasligi>(true)) b.OnizlemeTemizle();
        Object.DestroyImmediate(g);
    }

    // asıl AnaMenu'nün sahne referanslarını (paneller, yazılar) kopyadaki karşılıklarıyla değiştir; ses dosyaları gibi varlıklar kalır
    static void Esle(AnaMenu m, Transform eskiKok, Transform yeniKok)
    {
        foreach (var f in typeof(AnaMenu).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!typeof(Object).IsAssignableFrom(f.FieldType)) continue;
            var yeni = Karsilik(f.GetValue(m) as Object, eskiKok, yeniKok);
            if (yeni != null) f.SetValue(m, yeni);
        }
    }

    static Object Karsilik(Object o, Transform eskiKok, Transform yeniKok)
    {
        Transform t = o is GameObject g ? g.transform : o is Component c ? c.transform : null;
        if (t == null || !t.IsChildOf(eskiKok)) return null;
        var yol = new List<int>();
        for (Transform x = t; x != eskiKok; x = x.parent) yol.Add(x.GetSiblingIndex());
        Transform y = yeniKok;
        for (int i = yol.Count - 1; i >= 0; i--) y = y.GetChild(yol[i]);
        return o is GameObject ? (Object)y.gameObject : y.GetComponent(o.GetType());
    }

    // ------------------------------------------------------------------ menü
    [MenuItem("Oyun/Menu Onizleme/Ana menu", false, 10)] static void Ana() => Goster("Ana");
    [MenuItem("Oyun/Menu Onizleme/Bolum sec", false, 11)] static void Harita() => Goster("Harita");
    [MenuItem("Oyun/Menu Onizleme/Sicil", false, 12)] static void Sicil() => Goster("Sicil");
    [MenuItem("Oyun/Menu Onizleme/Ayarlar", false, 13)] static void Ayarlar() => Goster("Ayarlar");
    [MenuItem("Oyun/Menu Onizleme/Nasil oynanir", false, 14)] static void Nasil() => Goster("Nasil");
    [MenuItem("Oyun/Menu Onizleme/Yukleme ekrani", false, 15)] static void Yukleme() => Goster("Yukleme");

    [MenuItem("Oyun/Menu Onizleme/Yenile", false, 30)]
    static void Yenile()
    {
        hata = false;
        Kaldir();
        if (Orijinal() == null) { EditorUtility.DisplayDialog("Menu onizleme", "Acik sahnede AnaMenu yok. Assets/Scenes/AnaMenu.unity sahnesini ac.", "Tamam"); return; }
        Goster(null);
    }

    [MenuItem("Oyun/Menu Onizleme/Kapat", false, 31)]
    static void KapatMenu() => Kaldir();

    [MenuItem("Oyun/Menu Onizleme/Sahne acilinca otomatik goster", false, 50)]
    static void OtoDegistir()
    {
        Otomatik = !Otomatik;
        if (Otomatik) { hata = false; Oto(); } else Kaldir();
    }

    [MenuItem("Oyun/Menu Onizleme/Sahne acilinca otomatik goster", true)]
    static bool OtoIsaret() { Menu.SetChecked("Oyun/Menu Onizleme/Sahne acilinca otomatik goster", Otomatik); return true; }

    [MenuItem("Oyun/Menu Onizleme/Pencere", false, 60)]
    static void PencereAc() => EditorWindow.GetWindow<MenuOnizlemePenceresi>("Menu Onizleme").Show();
}

// panel düğmeleri; Game görünümünün yanına sabitlenebilir
public class MenuOnizlemePenceresi : EditorWindow
{
    static readonly (string ad, string panel)[] Paneller =
    {
        ("Ana menu", "Ana"), ("Bolum sec", "Harita"), ("Sicil", "Sicil"), ("Ayarlar", "Ayarlar"), ("Nasil oynanir", "Nasil"), ("Yukleme ekrani", "Yukleme"),
    };

    void OnGUI()
    {
        EditorGUILayout.HelpBox("AnaMenu sahnesi acikken Game gorunumunde menunun oyundaki hali gorunur (kaydedilmez). Panel sec:", MessageType.None);
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorGUILayout.LabelField("Play modunda onizleme kapali."); return; }
        string son = MenuOnizleme.Acik ? MenuOnizleme.SonPanel : "";
        foreach (var (ad, panel) in Paneller)
        {
            var eski = GUI.backgroundColor;
            if (panel == son) GUI.backgroundColor = new Color(1f, 0.69f, 0.12f);
            if (GUILayout.Button(ad, GUILayout.Height(26))) MenuOnizleme.Goster(panel);
            GUI.backgroundColor = eski;
        }
        EditorGUILayout.Space();
        if (GUILayout.Button("Yenile (kodu / sahneyi yeniden oku)")) EditorApplication.ExecuteMenuItem("Oyun/Menu Onizleme/Yenile");
        if (GUILayout.Button("Kapat")) MenuOnizleme.Kaldir();
        bool oto = EditorGUILayout.ToggleLeft("Sahne acilinca otomatik goster", MenuOnizleme.Otomatik);
        if (oto != MenuOnizleme.Otomatik) { MenuOnizleme.Otomatik = oto; if (!oto) MenuOnizleme.Kaldir(); else EditorApplication.ExecuteMenuItem("Oyun/Menu Onizleme/Yenile"); }
    }

    void OnInspectorUpdate() => Repaint();
}
