using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Gelistirme araci (sadece kopyada): Play modunda ayarlar panelini acar, her slider icin imlecin altindaki
// ilk UI nesnesini (EventSystem.RaycastAll) bulur ve gercek tikla-surukle olaylarini gonderip degerin degisip degismedigini olcer.
// -kdOut <dosya.txt> -kdSahne <yol> -kdYol pause|dogrudan
public static class KaydiriciTest
{
    static string cikti, sahne, yol;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-kdOut");
        sahne = Arg("-kdSahne");
        yol = Arg("-kdYol") ?? "pause";
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur != LogType.Log) sb.AppendLine($"[{tur}] {m.Split('\n')[0]}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) => sb.AppendLine($"[k{kare}] {s}");

    static void Bitir(int kod)
    {
        File.WriteAllText(cikti, sb.ToString());
        EditorApplication.Exit(kod);
    }

    static string Yol(Transform t)
    {
        var p = new List<string>();
        for (; t != null; t = t.parent) p.Add(t.name);
        p.Reverse();
        return string.Join("/", p);
    }

    // EventSystem.RaycastAll'dan bagimsiz: kayitli tum Graphic'ler arasinda noktayi iceren, raycastTarget acik olanlarin en ustteki (derinlik buyuk) hali.
    // Batchmode'da overlay Canvas hic cizilmiyor -> Graphic.depth hep -1 ve EventSystem hicbir sey bulamiyor. Bu yuzden
    // cizim sirasi = hiyerarsi sirasi (sonraki ustte), tek Canvas varsayimiyla kendi isabet hesabim.
    static Graphic UstGraphic(Vector2 p, Camera cam)
    {
        Graphic en = null;
        foreach (var canvas in Object.FindObjectsOfType<Canvas>(false))
        {
            if (!canvas.isRootCanvas) continue;
            foreach (var g in canvas.GetComponentsInChildren<Graphic>(false))
            {
                if (!g.raycastTarget || !g.isActiveAndEnabled) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, p, cam)) continue;
                if (!g.Raycast(p, cam)) continue;
                en = g;
            }
        }
        return en;
    }

    static string Ust(Vector2 p, Camera cam)
    {
        var g = UstGraphic(p, cam);
        return g != null ? Yol(g.transform) : "HICBIR SEY";
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 60; return; }
            if (kare != 40) return;

            var gm = Object.FindObjectOfType<GameManager>();
            var menu = Object.FindObjectOfType<AnaMenu>();
            if (gm != null)
            {
                gm.StopAllCoroutines();
                if (yol == "pause") typeof(GameManager).GetMethod("PauseGame", Ozel).Invoke(gm, null);
                gm.Settings();
                L("GameManager: ayarlar acildi (" + yol + ") panel aktif=" + gm.SettingsPanel.activeInHierarchy + " timeScale=" + Time.timeScale);
            }
            else if (menu != null)
            {
                menu.Ayarlar();
                L("AnaMenu: ayarlar acildi, panel aktif=" + menu.ayarlarPanel.activeInHierarchy);
            }
            else { L("ne GameManager ne AnaMenu var"); Bitir(2); return; }

            var es = EventSystem.current;
            L("EventSystem " + (es != null ? es.name + " modul=" + (es.currentInputModule != null ? es.currentInputModule.GetType().Name : "yok") : "YOK") + $" ekran {Screen.width}x{Screen.height}");

            // Kontrol: Kaydet dugmesinin ustunde ne var (hem EventSystem hem kendi hesabim)
            foreach (var b in Object.FindObjectsOfType<Button>(false))
            {
                if (!(b.name == "Save" || b.name == "Close")) continue;
                var brt = (RectTransform)b.transform;
                var c = brt.GetComponentInParent<Canvas>().rootCanvas;
                Camera bcam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
                var bk = new Vector3[4]; brt.GetWorldCorners(bk);
                Vector2 bp = RectTransformUtility.WorldToScreenPoint(bcam, (bk[0] + bk[2]) * 0.5f);
                var bped = new PointerEventData(es) { position = bp };
                var bl = new List<RaycastResult>(); es.RaycastAll(bped, bl);
                L($"KONTROL dugme {Yol(b.transform)} merkez {bp}: EventSystem -> {(bl.Count > 0 ? Yol(bl[0].gameObject.transform) : "HICBIR SEY")}; kendi hesabim -> {Ust(bp, bcam)}");
            }
            L($"Canvas'lar: " + string.Join(", ", Object.FindObjectsOfType<Canvas>().Select(c => $"{c.name}[{c.renderMode},raycaster={(c.GetComponent<GraphicRaycaster>() != null && c.GetComponent<GraphicRaycaster>().enabled)}]")));

            int sorun = 0, toplam = 0;
            foreach (var s in Object.FindObjectsOfType<Slider>(false))
            {
                toplam++;
                var rt = (RectTransform)s.transform;
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                var canvas = s.GetComponentInParent<Canvas>().rootCanvas;
                Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                Vector2 Ekran(Vector3 w) => RectTransformUtility.WorldToScreenPoint(cam, w);
                Vector2 sol = Ekran((corners[0] + corners[1]) * 0.5f), sag = Ekran((corners[2] + corners[3]) * 0.5f);
                L($"== {Yol(s.transform)} deger={s.value:F2} interactable={s.interactable} ekran sol={sol} sag={sag} handle={(s.handleRect != null ? s.handleRect.rect.size.ToString() : "yok")} fill={(s.fillRect != null ? s.fillRect.rect.size.ToString() : "yok")}");

                bool sliderdan(GameObject g) => g != null && g.transform.IsChildOf(s.transform);
                bool tamam = true;
                foreach (float oran in new[] { 0.5f, 0.2f, 0.8f })
                {
                    Vector2 p = Vector2.Lerp(sol, sag, oran);
                    var ped = new PointerEventData(es) { position = p, button = PointerEventData.InputButton.Left };
                    var ust = UstGraphic(p, cam);
                    var liste = new List<RaycastResult>();
                    if (ust != null) liste.Add(new RaycastResult { gameObject = ust.gameObject, screenPosition = p });
                    string ilk = ust != null ? Yol(ust.transform) : "HICBIR SEY";
                    bool vurdu = ust != null && sliderdan(ust.gameObject);
                    s.SetValueWithoutNotify(0.5f);
                    float onceki = s.value, sonra = onceki;
                    if (vurdu)
                    {
                        ped.pointerCurrentRaycast = ped.pointerPressRaycast = liste[0];
                        ped.pressPosition = p;
                        ExecuteEvents.ExecuteHierarchy(liste[0].gameObject, ped, ExecuteEvents.pointerDownHandler);
                        ped.pointerDrag = s.gameObject;
                        ExecuteEvents.Execute(s.gameObject, ped, ExecuteEvents.initializePotentialDrag);
                        ExecuteEvents.Execute(s.gameObject, ped, ExecuteEvents.beginDragHandler);
                        ped.position = Vector2.Lerp(sol, sag, 0.9f); ped.delta = new Vector2(10f, 0f);
                        ExecuteEvents.Execute(s.gameObject, ped, ExecuteEvents.dragHandler);
                        ExecuteEvents.Execute(s.gameObject, ped, ExecuteEvents.endDragHandler);
                        ExecuteEvents.Execute(s.gameObject, ped, ExecuteEvents.pointerUpHandler);
                        sonra = s.value;
                    }
                    bool calisti = vurdu && Mathf.Abs(sonra - onceki) > 0.05f;
                    if (!calisti) tamam = false;
                    L($"   oran {oran:F1}: ustteki = {ilk}  slider'a ulasti={vurdu}  deger {onceki:F2} -> {sonra:F2}  {(calisti ? "CALISIYOR" : "CALISMIYOR")}");
                }
                if (!tamam) sorun++;
            }
            L($"SONUC: {toplam} slider, {sorun} tanesi tam calismiyor");
            Bitir(sorun == 0 && toplam > 0 ? 0 : 1);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); Bitir(3); }
    }
}
