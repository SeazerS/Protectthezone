using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 24.11 Ayarlar > TUŞLAR: tuş düğmesine tıkla, sonraki tuş o eyleme atanır (başka eylemdeyse yer değiştirir). ESC vazgeçer; hareket / ateş /
// silah seçimi / menü tuşları atanamaz ("OLMAZ"). Beklerken ESC menüyü kapatmasın diye GameManager / AnaMenu Mesgul'e bakar
public class TusAtama : MonoBehaviour
{
    public Tuslar.Eylem eylem;
    public TextMeshProUGUI yazi;
    public Image cerceve;

    static TusAtama bekleyen;
    static int sonKare = -10;
    static KeyCode[] hepsi;
    float olmazBitis = -1f;

    // beklerken ya da az önce bir tuş yuttuysa (aynı karede ESC menüyü kapatmasın)
    public static bool Mesgul => bekleyen != null || Time.frameCount - sonKare <= 1;

    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF), Kizil = new Color32(0xDE, 0x48, 0x38, 0xFF);

    void Awake()
    {
        var b = GetComponent<Button>();
        if (b != null) b.onClick.AddListener(Bekle);
    }

    void OnDisable()
    {
        if (bekleyen == this) { bekleyen = null; Goster(); }
    }

    public void Bekle()
    {
        if (bekleyen != null && bekleyen != this) bekleyen.Birak();
        bekleyen = this;
        sonKare = Time.frameCount;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) es.SetSelectedGameObject(null);
        Goster();
    }

    void Birak() { if (bekleyen == this) bekleyen = null; Goster(); }

    void Update()
    {
        if (olmazBitis > 0f && Time.unscaledTime > olmazBitis) { olmazBitis = -1f; Goster(); }
        if (bekleyen != this)
        {
            if (olmazBitis < 0f && yazi != null && cerceve != null) cerceve.color = new Color(Amber.r, Amber.g, Amber.b, 0.85f);
            return;
        }
        // tıklandığı karenin fare tuşunu sayma
        if (Time.frameCount == sonKare) { Nabiz(); return; }
        Nabiz();
        if (!Input.anyKeyDown) return;
        if (hepsi == null) hepsi = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        foreach (var k in hepsi)
        {
            if (k == KeyCode.None || k >= KeyCode.JoystickButton0 || !Input.GetKeyDown(k)) continue;
            sonKare = Time.frameCount;
            if (k == KeyCode.Escape) { Birak(); return; }
            // sol tık başka yere: vazgeç
            if (k == KeyCode.Mouse0 || k == KeyCode.Mouse1) { Birak(); return; }
            if (Tuslar.Ata(eylem, k)) { Birak(); return; }
            // atanamaz tuş
            bekleyen = null;
            olmazBitis = Time.unscaledTime + 0.8f;
            if (yazi != null) { yazi.text = Dil.T("OLMAZ"); yazi.color = Kizil; }
            if (cerceve != null) cerceve.color = Kizil;
            return;
        }
    }

    void Nabiz()
    {
        if (cerceve == null) return;
        float a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
        cerceve.color = new Color(1f, 1f, 1f, a);
    }

    void Goster()
    {
        if (yazi == null) return;
        var rozet = yazi.GetComponent<TusRozeti>();
        if (bekleyen == this)
        {
            if (rozet != null) rozet.enabled = false;
            yazi.text = Dil.T("TUŞA BAS");
            yazi.color = Color.white;
        }
        else
        {
            yazi.color = Amber;
            if (rozet != null) { rozet.enabled = false; rozet.enabled = true; }
            else yazi.text = Tuslar.Ad(eylem);
        }
    }
}
