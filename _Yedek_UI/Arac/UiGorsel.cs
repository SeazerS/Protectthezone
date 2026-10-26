// Gecici dogrulama araci - SADECE proje KOPYASINDA calisir. UI durumlarini (HUD, Pause, Settings, GameOver, Win)
// gercek sahne kamerasiyla render edip PNG'ye yazar ve UI hiyerarsisini ayrintili dokumler.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class UiGorsel
{
    [Serializable] public class SetText { public string path; public string text; }
    [Serializable] public class SetFill { public string path; public float value; }
    [Serializable] public class State
    {
        public string id;
        public string[] on;      // Canvas altindaki yollar (yalnizca bunlar acik; digerleri (listedeki "kok" cocuklari) kapali)
        public string[] off;
        public SetText[] texts;
        public SetFill[] fills;
        public bool runtimeHud;  // GeriBildirimHUD'u kur: duyuru + boss bari
        public string announce;
        public float bossFill;
        public int hover;        // 0 yok
        public float plane;      // >0: canvas.planeDistance
        public float near;       // >0: cam.nearClipPlane
        public bool hideWeapon;
    }
    [Serializable] public class Config
    {
        public string outDir; public int width = 1920; public int height = 1080;
        public string scene = "Assets/Scenes/SampleScene.unity";
        public string weapon = "FPS-AK47";
        public bool dump = true;
        public State[] states;
        public string applyMethod;   // istege bagli: render oncesi UI duzenleme (Editor sinifi.metot)
    }

    public static void Run()
    {
        string cfgPath = null;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-uiConfig") cfgPath = args[i + 1];
        Config cfg = JsonUtility.FromJson<Config>(File.ReadAllText(cfgPath, Encoding.UTF8));
        Directory.CreateDirectory(cfg.outDir);
        try { Execute(cfg); }
        catch (Exception e) { Debug.LogError("UiGorsel HATA: " + e); EditorApplication.Exit(2); return; }
        EditorApplication.Exit(0);
    }

    static void Execute(Config cfg)
    {
        EditorSceneManager.OpenScene(cfg.scene, OpenSceneMode.Single);

        if (!string.IsNullOrEmpty(cfg.applyMethod))
        {
            string[] p = cfg.applyMethod.Split('.');
            Type t = Type.GetType(p[0]);
            if (t == null) throw new Exception("tip yok: " + p[0]);
            MethodInfo mi = t.GetMethod(p[1], BindingFlags.Public | BindingFlags.Static);
            if (mi == null) throw new Exception("metot yok: " + cfg.applyMethod);
            mi.Invoke(null, null);
        }

        Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>(true).rootCanvas;
        Camera cam = null;
        GameObject weaponGo = null;
        foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
            if (go.name == cfg.weapon && go.GetComponent<Animator>() != null) weaponGo = go;
        if (weaponGo != null) cam = weaponGo.GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;

        // Oyuncunun silah gorunumu: yalnizca secilen silah gorunur
        foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
            if ((go.name == "Magnum" || go.name == "Sniper" || go.name == "Pompalı" || go.name == "FPS-AK47") && go.GetComponent<Animator>() != null)
            {
                go.SetActive(go == weaponGo);
                if (go == weaponGo) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            }

        Debug.Log("UiGorsel canvas: mod=" + canvas.renderMode + " olcek=" + (canvas.GetComponent<CanvasScaler>() != null ? canvas.GetComponent<CanvasScaler>().uiScaleMode + " ref=" + canvas.GetComponent<CanvasScaler>().referenceResolution : "yok"));

        if (cfg.dump) File.WriteAllText(Path.Combine(cfg.outDir, "ui_dump.txt"), Dump(canvas.transform, 0, new StringBuilder()).ToString(), Encoding.UTF8);

        // Kameraya bagla ve render
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 0.11f;     // silah modeli kameraya cok yakin: UI onun onunde kalsin
        cam.nearClipPlane = 0.01f;
        cam.clearFlags = CameraClearFlags.Skybox;
        var rt = new RenderTexture(cfg.width, cfg.height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(cfg.width, cfg.height, TextureFormat.RGB24, false);
        float oldAspect = cam.aspect;

        // Canvas'in dogrudan cocuklari
        var kids = new List<Transform>();
        foreach (Transform c in canvas.transform) kids.Add(c);

        foreach (State st in cfg.states)
        {
            if (st.on != null && st.on.Length > 0)
            {
                var onSet = new HashSet<string>(st.on);
                foreach (Transform c in kids) c.gameObject.SetActive(onSet.Contains(c.name));
            }
            if (st.off != null) foreach (string o in st.off) { var tr = canvas.transform.Find(o); if (tr != null) tr.gameObject.SetActive(false); }
            if (st.texts != null) foreach (var s in st.texts)
                {
                    var tr = canvas.transform.Find(s.path);
                    if (tr == null) { Debug.LogWarning("yazi yolu yok: " + s.path); continue; }
                    var tm = tr.GetComponent<TMP_Text>(); if (tm != null) tm.text = s.text;
                }
            if (st.fills != null) foreach (var s in st.fills)
                {
                    var tr = canvas.transform.Find(s.path);
                    if (tr == null) { Debug.LogWarning("fill yolu yok: " + s.path); continue; }
                    var im = tr.GetComponent<Image>(); if (im != null) im.fillAmount = s.value;
                }
            if (st.runtimeHud)
            {
                var any = canvas.GetComponentInChildren<TextMeshProUGUI>(true);
                var hud = GeriBildirimHUD.Olustur(any);
                if (!string.IsNullOrEmpty(st.announce)) hud.Duyur(st.announce, 100f);
                if (st.bossFill > 0f) { hud.BossBariGoster("ENES BABA"); hud.BossCanGuncelle(st.bossFill); }
            }
            if (st.plane > 0f) canvas.planeDistance = st.plane;
            if (st.near > 0f) cam.nearClipPlane = st.near;
            if (weaponGo != null) foreach (var r in weaponGo.GetComponentsInChildren<Renderer>(true)) r.enabled = !st.hideWeapon;
            Canvas.ForceUpdateCanvases();
            foreach (var tm in canvas.GetComponentsInChildren<TMP_Text>(true)) if (tm.isActiveAndEnabled) tm.ForceMeshUpdate();
            if (st.id == "hud")
            {
                var sbd = new StringBuilder();
                foreach (var tm in canvas.GetComponentsInChildren<TMP_Text>(true))
                {
                    var mesh = tm.canvasRenderer != null ? tm.canvasRenderer.GetMesh() : null;
                    var fa = tm.font;
                    if (tm.name == "Kalan_Mermi" || tm.name == "EnemyCounter" || tm.name == "Etiket")
                    {
                        var cr = tm.canvasRenderer;
                        var mt = cr.GetMaterial();
                        sbd.AppendLine("  [CR] " + tm.name + ": materialCount=" + cr.materialCount + " cull=" + cr.cull + " alpha=" + cr.GetAlpha() + " inheritedAlpha=" + cr.GetInheritedAlpha() +
                                       " mat=" + (mt != null ? mt.name + " shader=" + mt.shader.name + " tex=" + (mt.mainTexture != null) : "null") +
                                       " meshBounds=" + (mesh != null ? mesh.bounds.ToString() : "null") + " lossy=" + tm.rectTransform.lossyScale + " worldPos=" + tm.rectTransform.position +
                                       " canvasScale=" + canvas.scaleFactor + " canvasRect=" + ((RectTransform)canvas.transform).rect + " camNear=" + cam.nearClipPlane + " planeDist=" + canvas.planeDistance);
                    }
                    sbd.AppendLine(tm.name + " | aktif=" + tm.isActiveAndEnabled + " metin='" + tm.text + "' font=" + (fa != null ? fa.name : "null") +
                                   " mod=" + (fa != null ? fa.atlasPopulationMode.ToString() : "-") + " atlas=" + (fa != null && fa.atlasTexture != null ? fa.atlasTexture.name + " " + fa.atlasTexture.width : "YOK") +
                                   " mat=" + (tm.fontSharedMaterial != null ? tm.fontSharedMaterial.name + " tex=" + (tm.fontSharedMaterial.mainTexture != null ? tm.fontSharedMaterial.mainTexture.name : "YOK") : "null") +
                                   " karakter=" + (tm.textInfo != null ? tm.textInfo.characterCount : -1) + " vertex=" + (mesh != null ? mesh.vertexCount : -1) + " renk=" + tm.color + " rect=" + tm.rectTransform.rect.size);
                }
                File.WriteAllText(Path.Combine(cfg.outDir, "tmp_debug.txt"), sbd.ToString(), Encoding.UTF8);
            }
            cam.targetTexture = rt;
            cam.aspect = (float)cfg.width / cfg.height;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, cfg.width, cfg.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(cfg.outDir, st.id + ".png"), tex.EncodeToPNG());
            Debug.Log("UiGorsel tamam: " + st.id);
        }
        cam.aspect = oldAspect;
    }

    static StringBuilder Dump(Transform t, int depth, StringBuilder sb)
    {
        var rt = t as RectTransform;
        string pad = new string(' ', depth * 2);
        sb.Append(pad + t.name + (t.gameObject.activeSelf ? "" : " [OFF]"));
        if (rt != null)
            sb.Append(string.Format(CultureInfo.InvariantCulture, " | a({0:0.##},{1:0.##})-({2:0.##},{3:0.##}) p({4:0.#},{5:0.#}) s({6:0.#},{7:0.#}) pv({8:0.##},{9:0.##})",
                rt.anchorMin.x, rt.anchorMin.y, rt.anchorMax.x, rt.anchorMax.y, rt.anchoredPosition.x, rt.anchoredPosition.y, rt.sizeDelta.x, rt.sizeDelta.y, rt.pivot.x, rt.pivot.y));
        foreach (var im in t.GetComponents<Image>())
            sb.Append(" | IMG sprite=" + (im.sprite != null ? im.sprite.name : "none") + " col=#" + ColorUtility.ToHtmlStringRGBA(im.color) + " type=" + im.type + (im.type == Image.Type.Filled ? " fill=" + im.fillMethod + "/" + im.fillAmount.ToString("0.##") : ""));
        foreach (var tx in t.GetComponents<TMP_Text>())
            sb.Append(" | TXT '" + tx.text.Replace("\n", "\\n") + "' font=" + (tx.font != null ? tx.font.name : "none") + " sz=" + tx.fontSize + " style=" + tx.fontStyle + " col=#" + ColorUtility.ToHtmlStringRGBA(tx.color) + " al=" + tx.alignment + " mat=" + (tx.fontSharedMaterial != null ? tx.fontSharedMaterial.name : "none"));
        foreach (var b in t.GetComponents<Button>())
            sb.Append(" | BTN trans=" + b.transition + " norm=#" + ColorUtility.ToHtmlStringRGBA(b.colors.normalColor) + " hi=#" + ColorUtility.ToHtmlStringRGBA(b.colors.highlightedColor) + " pr=#" + ColorUtility.ToHtmlStringRGBA(b.colors.pressedColor) + (b.spriteState.pressedSprite != null ? " pressedSprite=" + b.spriteState.pressedSprite.name : ""));
        foreach (var s in t.GetComponents<Slider>())
            sb.Append(" | SLIDER min=" + s.minValue + " max=" + s.maxValue + " val=" + s.value);
        foreach (var s in t.GetComponents<Toggle>())
            sb.Append(" | TOGGLE on=" + s.isOn);
        foreach (var mb in t.GetComponents<MonoBehaviour>())
            if (mb != null && !(mb is Image) && !(mb is TMP_Text) && !(mb is Button) && !(mb is Slider) && !(mb is Toggle) && !(mb is CanvasScaler) && !(mb is GraphicRaycaster) && !(mb is Selectable))
                sb.Append(" | MB:" + mb.GetType().Name);
        sb.AppendLine();
        foreach (Transform c in t) Dump(c, depth + 1, sb);
        return sb;
    }
}
