using System;

// 12.12 oyuncunun nefes modeli: sürüş (I: hız ve ses), oksijen borcu (B), borç hafızası (M), efor (E), ağız / burun (A).
// Unity'siz ve belirlenimci; OyuncuNefesi her kare ses saatiyle adımlar. Python eşi: _Yedek_Kod\Arac_12_12_nefes\nefes_ref.py (N17)
public sealed class NefesModeli
{
    public float I = 0.04f, B, M, E, TepeB, A, Ahedef, SonKosu = -99f;
    public bool Kosu, KukremeYorgunu;
    float dOnceki = 1f;
    bool yOnceki;

    public struct Girdi
    {
        public float saat, dt, D, hareket, F, S, taban;
        public bool Y, kosuyor, onarim, yakin, korkuDurum;
    }

    // bir kare ilerlet; dönen değer: toparlanıyor mu (büyük borç, koşmuyor, yorgun değil)
    public bool Adim(in Girdi g)
    {
        float dt = g.dt;
        float dD = g.D - dOnceki;
        dOnceki = g.D;
        // havada da harcanır; kükremenin bir anda kestiği nefes (0.05'ten büyük düşüş) koşu sayılmaz
        bool harcar = dD < 0f && dD > -0.05f;
        Kosu = g.kosuyor || harcar;
        if (Kosu) SonKosu = g.saat;
        if (harcar) B += 0.075f * (0.5f + (1f - g.D)) * dt;
        else
        {
            float tb = g.hareket > 0.3f ? 13f : 10f;
            B -= B / (tb * (1f + 0.8f * M)) * dt;
        }
        if (g.Y && !yOnceki)
        {
            // kükreme nefesi kesti: borcu kükreme yazar, hırıltı yok
            if (dD < -0.05f) KukremeYorgunu = true;
            else { B += 0.35f; M += 0.35f; }
        }
        if (!g.Y) KukremeYorgunu = false;
        yOnceki = g.Y;
        M -= M / 90f * dt;
        E -= E / 2f * dt;
        B = Kis(B, 0f, 1f);
        M = Kis(M, 0f, 1f);
        E = Kis(E, 0f, 0.5f);
        TepeB = MathF.Max(TepeB, B);

        // geç sprintte (dayanıklılık 0.3 altı) nefes 2:2 adıma geçecek kadar hızlansın (0.40'ta 3:3'te kalıyordu)
        float tAkt = Kosu ? 0.50f + 0.45f * (1f - g.D) : (g.hareket > 0.3f ? 0.14f + 0.08f * g.hareket : 0.04f);
        if (g.onarim) tAkt = MathF.Max(tAkt, 0.30f);
        // B·M: tekrar tekrar tükenen daha geç toparlanır (hafıza terimi)
        float tTop = Kis(1.15f * (1f - g.D) * (0.55f + 0.45f * B) + 0.30f * B * M, 0f, 1f);
        float T = MathF.Max(tAkt, tTop) + E + 0.12f * g.S;
        if (g.Y) T = MathF.Max(T, 0.92f);
        T = Kis(MathF.Max(T, g.taban), 0f, 1f);
        float tau = T > I ? 0.8f : 2.0f;
        I += (T - I) * (1f - MathF.Exp(-dt / tau));

        bool topar = TepeB >= 0.45f && !Kosu && !g.Y;
        if (I >= 0.45f || g.F >= 0.35f || g.Y || topar || g.korkuDurum || g.S > 0.5f) Ahedef = 1f;
        else if (I <= 0.34f && g.F < 0.20f) Ahedef = 0f;
        // zombi dibindeyken çene kenetlenir, burundan sessiz solunur
        if (g.yakin && I < 0.75f && !g.Y && !g.korkuDurum) Ahedef = 0f;
        float ta = Ahedef > A ? 0.8f : 2.5f;
        A += (Ahedef - A) * (1f - MathF.Exp(-dt / ta));
        return topar;
    }

    // vuruş itkileri (efor, borç, hafıza); sınırlar korunur
    public void Ekle(float dE, float dB, float dM = 0f)
    {
        E = Kis(E + dE, 0f, 0.5f);
        B = Kis(B + dB, 0f, 1f);
        M = Kis(M + dM, 0f, 1f);
    }

    // kapalıyken (giriş, zafer, duraklatma) kaçan kenarlar açılışta borç yazmasın
    public void Esitle(float D, bool Y)
    {
        dOnceki = D;
        yOnceki = Y;
    }

    public bool RahatlamaHakki(float saat, float D, bool Y, float sonRah, float sonIc, bool vurusVar)
    {
        return TepeB >= 0.45f && D >= 0.95f && B <= 0.40f && !Kosu && saat - SonKosu >= 1.0f && !Y
               && I < 0.45f && saat - sonRah > 20f && saat - sonIc > 6f && !vurusVar;
    }

    public void Rahatla()
    {
        I = MathF.Min(I, 0.25f);
        TepeB = 0f;
        B = MathF.Max(0f, B - 0.12f);
    }

    public static float Hiz(float I) => 14f + 44f * I;

    static float Kis(float x, float a, float b) => x < a ? a : x > b ? b : x;
}
