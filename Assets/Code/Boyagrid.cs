// ============================================================================
// DECKORATE · Boyagrid.cs
// Mekanik: Kare kare boyanan savaş alanı: karoların kime ait olduğu sunucuda tutulur ve herkese
//          senkronlanır; blok modlarında dolu satırlar patlar ve puan verir.
// Neden:   Oyunun asıl hedefi alanı kendi rengine boyamak; tek otorite sunucu olsun ki herkes aynı
//          tahtayı görsün.
// ============================================================================

using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// DECKORATE - Kare kare boyanan savaş alanı
// Karoların kime ait olduğu sunucuda tutulur, herkese otomatik senkronlanır.
public class BoyaGrid : NetworkBehaviour
{
    public static BoyaGrid Instance { get; private set; }

    [SerializeField] int genislik = 20;
    [SerializeField] int yukseklik = 30;
    [SerializeField] float hucreBoyutu = 1f;

    [Tooltip("Boş bırakılırsa URP/Lit ile otomatik oluşturulur. İstersen ZeminMat gibi bir materyal sürükle.")]
    [SerializeField] Material karoMateryali;

    NetworkList<byte> hucreler;
    Renderer[] karolar;

    void Awake()
    {
        Instance = this;
        hucreler = new NetworkList<byte>();
        KarolariOlustur();
    }

    // Build'de mor (pembe) görünmesin diye karolara URP uyumlu materyal veriyoruz.
    // CreatePrimitive'in kendi materyali eski "Standard" shader'ı kullanıyor, URP build'inde o yok -> mor çıkar.
    Material KaroMateryali()
    {
        if (karoMateryali != null) return karoMateryali;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Standard"); // URP yoksa (Built-in proje)

        karoMateryali = new Material(shader) { name = "KaroMateryali (otomatik)" };
        return karoMateryali;
    }

    void KarolariOlustur()
    {
        var materyal = KaroMateryali();
        karolar = new Renderer[genislik * yukseklik];
        Vector3 bas = Baslangic();

        for (int z = 0; z < yukseklik; z++)
        for (int x = 0; x < genislik; x++)
        {
            var karo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(karo.GetComponent<Collider>()); // fiziğe gerek yok
            karo.name = $"Karo_{x}_{z}";
            karo.transform.SetParent(transform, false);
            karo.transform.position = bas + new Vector3(x * hucreBoyutu, -0.1f, z * hucreBoyutu);
            karo.transform.localScale = new Vector3(hucreBoyutu * 0.94f, 0.2f, hucreBoyutu * 0.94f);

            var r = karo.GetComponent<Renderer>();
            r.sharedMaterial = materyal;
            karolar[x + z * genislik] = r;
            KaroyuBoya(x + z * genislik, Renkler.BOS, false);
        }

        ZeminVeKenarOlustur(materyal);
    }

    // Arenanın altında koyu bir taban ve etrafında beyaz kenarlık (tahta oyun gibi görünsün)
    void ZeminVeKenarOlustur(Material materyal)
    {
        float w = genislik * hucreBoyutu, h = yukseklik * hucreBoyutu;

        Parca("Taban", new Vector3(0, -0.45f, 0), new Vector3(w + 1.4f, 0.5f, h + 1.4f), new Color(0.16f, 0.19f, 0.33f));

        var kenarRengi = new Color(0.95f, 0.96f, 1f);
        float k = 0.5f, y = -0.08f, ky = 0.3f;
        Parca("KenarSol", new Vector3(-(w + k) / 2f, y, 0), new Vector3(k, ky, h + 2 * k), kenarRengi);
        Parca("KenarSag", new Vector3((w + k) / 2f, y, 0), new Vector3(k, ky, h + 2 * k), kenarRengi);
        Parca("KenarAlt", new Vector3(0, y, -(h + k) / 2f), new Vector3(w, ky, k), kenarRengi);
        Parca("KenarUst", new Vector3(0, y, (h + k) / 2f), new Vector3(w, ky, k), kenarRengi);

        void Parca(string ad, Vector3 konum, Vector3 olcek, Color renk)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = ad;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = konum;
            go.transform.localScale = olcek;
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = materyal;
            rend.material.color = renk;
        }
    }

    // ---------------- Boyanınca karonun "zıplama" animasyonu ----------------
    float[] zipla;                       // her karonun kalan zıplama süresi
    readonly List<int> ziplayanlar = new List<int>();
    const float ZIPLAMA_SURESI = 0.3f;

    void Update()
    {
        EfektleriGuncelle();

        for (int n = ziplayanlar.Count - 1; n >= 0; n--)
        {
            int i = ziplayanlar[n];
            zipla[i] -= Time.deltaTime;
            float t = Mathf.Clamp01(1f - zipla[i] / ZIPLAMA_SURESI);
            float yukseklik = 0.2f * (1f + 2.2f * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f));

            var tr = karolar[i].transform;
            var sc = tr.localScale; sc.y = yukseklik; tr.localScale = sc;
            var p = tr.localPosition; p.y = -0.2f + yukseklik / 2f; tr.localPosition = p;

            if (zipla[i] <= 0f)
            {
                sc.y = 0.2f; tr.localScale = sc;
                p.y = -0.1f; tr.localPosition = p;
                ziplayanlar.RemoveAt(n);
            }
        }
    }

    Vector3 Baslangic() => transform.position + new Vector3(
        -(genislik - 1) * hucreBoyutu / 2f, 0f, -(yukseklik - 1) * hucreBoyutu / 2f);

    public override void OnNetworkSpawn()
    {
        if (IsServer && hucreler.Count == 0)
            for (int i = 0; i < karolar.Length; i++) hucreler.Add(Renkler.BOS);

        hucreler.OnListChanged += Degisti;
        TumunuYenile(); // sonradan katılan herkes mevcut boyayı görsün (zıplamadan)
    }

    public override void OnNetworkDespawn()
    {
        hucreler.OnListChanged -= Degisti;
    }

    void Degisti(NetworkListEvent<byte> e)
    {
        if (e.Type == NetworkListEvent<byte>.EventType.Value ||
            e.Type == NetworkListEvent<byte>.EventType.Add)
            KaroyuBoya(e.Index, e.Value, e.Type == NetworkListEvent<byte>.EventType.Value);
        else
            TumunuYenile();
    }

    void TumunuYenile()
    {
        for (int i = 0; i < hucreler.Count && i < karolar.Length; i++)
            KaroyuBoya(i, hucreler[i], false);
    }

    void KaroyuBoya(int i, byte renk, bool ziplat)
    {
        if (i < 0 || i >= karolar.Length) return;

        // Dama tahtası etkisi: her ikinci karo bir tık koyu
        int x = i % genislik, z = i / genislik;
        Color c = Renkler.Al(renk);
        if ((x + z) % 2 == 1) c = new Color(c.r * 0.9f, c.g * 0.9f, c.b * 0.9f, 1f);
        karolar[i].material.color = c;

        if (ziplat && renk != Renkler.BOS)
        {
            zipla ??= new float[karolar.Length];
            if (zipla[i] <= 0f) ziplayanlar.Add(i);
            zipla[i] = ZIPLAMA_SURESI;
        }
    }

    // SADECE SUNUCU çağırır: merkezin etrafındaki karoları boyar
    // yaricap 1 = 3x3, yaricap 2 = 5x5
    public void Boya(Vector3 merkez, int yaricap, byte renk)
    {
        if (!IsServer) return;

        Vector3 bas = Baslangic();
        int cx = Mathf.RoundToInt((merkez.x - bas.x) / hucreBoyutu);
        int cz = Mathf.RoundToInt((merkez.z - bas.z) / hucreBoyutu);

        for (int dz = -yaricap; dz <= yaricap; dz++)
        for (int dx = -yaricap; dx <= yaricap; dx++)
        {
            int x = cx + dx, z = cz + dz;
            if (x < 0 || x >= genislik || z < 0 || z >= yukseklik) continue;

            int i = x + z * genislik;
            if (hucreler[i] != renk) hucreler[i] = renk;
        }
    }

    public int ToplamKaro => genislik * yukseklik;
    public int Genislik => genislik;
    public int Yukseklik => yukseklik;
    public float HucreBoyutu => hucreBoyutu;
    public Material KaroMateryaliAl() => KaroMateryali();

    // ---------------- Blok Savaşı için yardımcılar ----------------
    public bool IcindeMi(int x, int z) => x >= 0 && x < genislik && z >= 0 && z < yukseklik;

    public byte HucreRengi(int x, int z) => IcindeMi(x, z) && hucreler.Count > 0 ? hucreler[x + z * genislik] : Renkler.BOS;

    public Vector3 HucreDunya(int x, int z) => Baslangic() + new Vector3(x * hucreBoyutu, 0f, z * hucreBoyutu);

    // Dünyadaki bir noktanın hangi kareye denk geldiği (fare ile seçmek için)
    public bool DunyadanHucre(Vector3 nokta, out int x, out int z)
    {
        Vector3 bas = Baslangic();
        x = Mathf.RoundToInt((nokta.x - bas.x) / hucreBoyutu);
        z = Mathf.RoundToInt((nokta.z - bas.z) / hucreBoyutu);
        return IcindeMi(x, z);
    }

    // Normal parça: bütün kareleri tahtada ve BOŞ olmalı
    // Hayalet: en az bir rakip karesine denk gelmeli (tahta dışı kareler sayılmaz)
    public bool KonabilirMi(System.Collections.Generic.List<Vector2Int> parca, byte renk, bool hayalet) =>
        KonabilirMi(parca, renk, hayalet ? BlokParcalari.OzelTur.Hayalet : BlokParcalari.OzelTur.Yok);

    // Parça buraya konabilir mi?
    //  Normal: hepsi tahtada ve boş olmalı      Hayalet: en az 1 rakip karesi
    //  Bomba : en az 1 dolu kare                 Buz: tahtanın içinde olsun yeter
    //  Lazer : en az 1 boş kare (taşan kısmı yok sayılır)
    public bool KonabilirMi(System.Collections.Generic.List<Vector2Int> parca, byte renk, BlokParcalari.OzelTur ozel)
    {
        int say = 0;
        foreach (var h in parca)
        {
            bool icinde = IcindeMi(h.x, h.y);
            byte r = icinde ? HucreRengi(h.x, h.y) : (byte)255;
            switch (ozel)
            {
                case BlokParcalari.OzelTur.Yok:
                    if (!icinde || r != Renkler.BOS) return false;
                    say++; break;
                case BlokParcalari.OzelTur.Hayalet:
                    if (icinde && r != Renkler.BOS && r != renk) say++; break;
                case BlokParcalari.OzelTur.Bomba:
                    if (icinde && r != Renkler.BOS) say++; break;
                case BlokParcalari.OzelTur.Buz:
                    if (icinde) say++; break;
                case BlokParcalari.OzelTur.Lazer:
                    if (icinde && r == Renkler.BOS) say++; break;
            }
        }
        return say > 0;
    }

    // ---------------- Blok Savaşı: dolu sıra patlatma (Tetris gibi) ----------------
    // Sırayı PATLATAN 100 alır. O sırada karesi olan diğerleri kare sayısına göre sıralanır:
    // 75, 50, 25... (25'in altına düşmez, karesi olan herkes en az 25 alır). Eşit kareli olanlar eşit puan alır.
    public const int SATIR_PUANI = 100;
    public const int PUAN_ADIMI = 25;

    // SADECE SUNUCU: verilen sıralardan tamamen dolu olanları patlatır. Patlayan sıra sayısını döndürür.
    public int DoluSatirlariPatlat(IEnumerable<int> satirlar, byte patlatan)
    {
        if (!IsServer) return 0;

        var dolu = new List<int>();
        foreach (int z in satirlar)
        {
            if (z < 0 || z >= yukseklik || dolu.Contains(z)) continue;
            bool tam = true;
            for (int x = 0; x < genislik && tam; x++)
                if (hucreler[x + z * genislik] == Renkler.BOS) tam = false;
            if (tam) dolu.Add(z);
        }

        for (int n = 0; n < dolu.Count; n++)
        {
            int z = dolu[n];
            var anlik = new byte[genislik];
            var sayac = new int[6];
            for (int x = 0; x < genislik; x++)
            {
                anlik[x] = hucreler[x + z * genislik];
                sayac[Mathf.Clamp(anlik[x], 0, 5)]++;
            }

            var puanlar = SatirPuanlari(sayac, patlatan);
            for (byte c = 1; c <= 4; c++)
                if (puanlar[c] > 0) OyuncuKartlar.RengePuanVer(c, puanlar[c]);

            // Sırayı boşalt
            for (int x = 0; x < genislik; x++) hucreler[x + z * genislik] = Renkler.BOS;

            SatirPatladiRpc(z, anlik, puanlar, patlatan, n == 0 ? dolu.Count : 0);
        }
        return dolu.Count;
    }

    // Renk başına puan (dizi index'i = renk). Patlatan 100, diğerleri kare sayısına göre 75 / 50 / 25.
    static int[] SatirPuanlari(int[] sayac, byte patlatan)
    {
        var puanlar = new int[6];
        if (patlatan >= 1 && patlatan <= 4) puanlar[patlatan] = SATIR_PUANI;

        var digerleri = new List<byte>();
        for (byte c = 1; c <= 4; c++)
            if (c != patlatan && sayac[c] > 0) digerleri.Add(c);
        digerleri.Sort((a, b) => sayac[b].CompareTo(sayac[a]));

        int sira = 0;
        for (int i = 0; i < digerleri.Count; i++)
        {
            if (i > 0 && sayac[digerleri[i]] < sayac[digerleri[i - 1]]) sira = i;
            puanlar[digerleri[i]] = Mathf.Max(PUAN_ADIMI, SATIR_PUANI - PUAN_ADIMI * (sira + 1));
        }
        return puanlar;
    }

    // Herkeste: patlama efekti (karolar parlar, parçalar saçılır, her rengin üstünde "+puan" yükselir)
    [Rpc(SendTo.Everyone)]
    void SatirPatladiRpc(int z, byte[] renkler, int[] puanlar, byte patlatan, int kombo)
    {
        Vector3 orta = Baslangic() + new Vector3((genislik - 1) * hucreBoyutu / 2f, 0f, z * hucreBoyutu);
        OyunSesi.Cal(OyunSesi.Tur.Patlama, orta);

        // Sıra beyaz parlasın
        satirParlama[z] = PARLAMA_SURESI;

        // Her kareden renkli parçacıklar fırlasın
        for (int x = 0; x < genislik && x < renkler.Length; x++)
            for (int k = 0; k < 2; k++)
                ParcacikAt(HucreDunya(x, z) + Vector3.up * 0.2f, Renkler.Al(renkler[x]));

        // Puan alan her rengin kendi karelerinin ortasında "+75" gibi yazı; patlatanınki büyük
        for (byte c = 1; c <= 4 && c < puanlar.Length; c++)
        {
            if (puanlar[c] <= 0) continue;
            float toplamX = 0f; int adet = 0;
            for (int x = 0; x < renkler.Length; x++) if (renkler[x] == c) { toplamX += x; adet++; }
            float ortX = adet > 0 ? toplamX / adet : (genislik - 1) / 2f;
            Vector3 konum = HucreDunya(Mathf.RoundToInt(ortX), z) + Vector3.up * 1.5f;
            bool buyuk = c == patlatan;
            UcanYazi(konum + (buyuk ? Vector3.up * 0.6f : Vector3.zero), "+" + puanlar[c], Renkler.Al(c), buyuk ? 11f : 7.5f);
        }
        if (kombo >= 2)
            UcanYazi(orta + new Vector3(0f, 3.4f, 1.2f), Dil.T("kombo", kombo), new Color(1f, 0.85f, 0.2f), 12f);
    }

    static int Popcount(byte b) { int n = 0; while (b != 0) { n += b & 1; b >>= 1; } return n; }

    // ---- Efektler (sadece görsel, her ekranda yerel) ----
    const float PARLAMA_SURESI = 0.35f;
    readonly Dictionary<int, float> satirParlama = new Dictionary<int, float>();

    class Parcacik { public Transform t; public Vector3 hiz, donus; public float omur, toplamOmur; }
    readonly List<Parcacik> parcaciklar = new List<Parcacik>();

    class Yazi3D { public Transform t; public TMPro.TextMeshPro yazi; public float omur, toplamOmur; public Color renk; }
    readonly List<Yazi3D> yazilar = new List<Yazi3D>();

    void ParcacikAt(Vector3 konum, Color renk)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.transform.position = konum;
        go.transform.localScale = Vector3.one * Random.Range(0.25f, 0.45f);
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = KaroMateryali();
        rend.material.color = renk;
        parcaciklar.Add(new Parcacik
        {
            t = go.transform,
            hiz = new Vector3(Random.Range(-3f, 3f), Random.Range(6f, 11f), Random.Range(-3f, 3f)),
            donus = Random.insideUnitSphere * 720f,
            omur = 1f, toplamOmur = 1f
        });
    }

    void UcanYazi(Vector3 konum, string metin, Color renk, float boyut)
    {
        var go = new GameObject("UcanYazi");
        go.transform.position = konum;
        var t = go.AddComponent<TMPro.TextMeshPro>();
        t.text = metin;
        t.fontSize = boyut;
        t.fontStyle = TMPro.FontStyles.Bold;
        t.alignment = TMPro.TextAlignmentOptions.Center;
        t.color = renk;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(0, 0, 0, 220);
        t.rectTransform.sizeDelta = new Vector2(20, 5);
        yazilar.Add(new Yazi3D { t = go.transform, yazi = t, omur = 1.3f, toplamOmur = 1.3f, renk = renk });
    }

    void EfektleriGuncelle()
    {
        float dt = Time.deltaTime;
        IsiklariGuncelle(dt);

        // Parlayan sıralar
        if (satirParlama.Count > 0)
        {
            var bitenler = new List<int>();
            foreach (var z in new List<int>(satirParlama.Keys))
            {
                float kalan = satirParlama[z] - dt;
                satirParlama[z] = kalan;
                float t = Mathf.Clamp01(kalan / PARLAMA_SURESI);
                for (int x = 0; x < genislik; x++)
                {
                    int i = x + z * genislik;
                    karolar[i].material.color = Color.Lerp(Renkler.Al(hucreler.Count > i ? hucreler[i] : Renkler.BOS), Color.white, t);
                }
                if (kalan <= 0f) bitenler.Add(z);
            }
            foreach (var z in bitenler)
            {
                satirParlama.Remove(z);
                for (int x = 0; x < genislik; x++) KaroyuBoya(x + z * genislik, hucreler[x + z * genislik], false);
            }
        }

        // Parçacıklar: yukarı fırla, dön, yere düş, küçülüp kaybol
        for (int n = parcaciklar.Count - 1; n >= 0; n--)
        {
            var p = parcaciklar[n];
            p.omur -= dt;
            p.hiz += Vector3.down * 25f * dt;
            p.t.position += p.hiz * dt;
            p.t.Rotate(p.donus * dt);
            p.t.localScale = Vector3.one * 0.4f * Mathf.Clamp01(p.omur / p.toplamOmur);
            if (p.omur <= 0f) { Destroy(p.t.gameObject); parcaciklar.RemoveAt(n); }
        }

        // Uçan yazılar: yüksel, kameraya dön, solup kaybol
        var kamera = Camera.main;
        for (int n = yazilar.Count - 1; n >= 0; n--)
        {
            var y = yazilar[n];
            y.omur -= dt;
            float t = 1f - y.omur / y.toplamOmur;
            y.t.position += Vector3.up * 2.2f * dt;
            if (kamera != null) y.t.rotation = kamera.transform.rotation;
            y.t.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.3f, 1.2f, t / 0.15f) : Mathf.Lerp(1.2f, 1f, (t - 0.15f) * 3f));
            var c = y.renk; c.a = Mathf.Clamp01(y.omur / 0.4f);
            y.yazi.color = c;
            if (y.omur <= 0f) { Destroy(y.t.gameObject); yazilar.RemoveAt(n); }
        }
    }

    // SADECE SUNUCU: parçayı boyar (hayalet sadece rakip karelerini çevirir)
    public void ParcaBoya(System.Collections.Generic.List<Vector2Int> parca, byte renk, bool hayalet) =>
        ParcaUygula(parca, renk, hayalet ? BlokParcalari.OzelTur.Hayalet : BlokParcalari.OzelTur.Yok);

    // SADECE SUNUCU: parçayı/özel kartı tahtaya uygular
    public void ParcaUygula(System.Collections.Generic.List<Vector2Int> parca, byte renk, BlokParcalari.OzelTur ozel)
    {
        if (!IsServer) return;
        var xs = new List<byte>(); var zs = new List<byte>(); var eski = new List<byte>();
        foreach (var h in parca)
        {
            if (!IcindeMi(h.x, h.y)) continue;
            int i = h.x + h.y * genislik;
            byte r = hucreler[i];
            switch (ozel)
            {
                case BlokParcalari.OzelTur.Hayalet:
                    if (r == Renkler.BOS || r == renk) continue;
                    hucreler[i] = renk; break;
                case BlokParcalari.OzelTur.Bomba:
                    if (r == Renkler.BOS) continue;
                    hucreler[i] = Renkler.BOS; break;
                case BlokParcalari.OzelTur.Buz:
                    break; // tahtaya dokunmaz, sadece efekt
                default: // normal parça ve lazer: sadece boş kareler
                    if (r != Renkler.BOS) continue;
                    hucreler[i] = renk; break;
            }
            xs.Add((byte)h.x); zs.Add((byte)h.y); eski.Add(r);
        }

        if (ozel == BlokParcalari.OzelTur.Bomba || ozel == BlokParcalari.OzelTur.Buz || ozel == BlokParcalari.OzelTur.Lazer)
            OzelEfektRpc((byte)ozel, xs.ToArray(), zs.ToArray(), eski.ToArray(), renk);
    }

    // Herkeste: özel kart efektleri
    [Rpc(SendTo.Everyone)]
    void OzelEfektRpc(byte ozel, byte[] xs, byte[] zs, byte[] eski, byte renk)
    {
        if (xs.Length == 0) return;
        var tur = (BlokParcalari.OzelTur)ozel;
        Vector3 orta = Vector3.zero;
        for (int i = 0; i < xs.Length; i++) orta += HucreDunya(xs[i], zs[i]);
        orta /= xs.Length;
        Color oc = BlokParcalari.OzelRenk(tur);

        switch (tur)
        {
            case BlokParcalari.OzelTur.Bomba:
                OyunSesi.Cal(OyunSesi.Tur.Patlama, orta);
                for (int i = 0; i < xs.Length; i++)
                    for (int k = 0; k < 3; k++)
                        ParcacikAt(HucreDunya(xs[i], zs[i]) + Vector3.up * 0.2f, Renkler.Al(eski[i]));
                for (int k = 0; k < 8; k++) ParcacikAt(orta + Vector3.up * 0.3f, oc);
                Isin(orta + Vector3.up * 0.3f, new Vector3(3.6f, 0.3f, 3.6f) * hucreBoyutu, oc, 0.35f);
                UcanYazi(orta + Vector3.up * 1.5f, Dil.T("ef_bum"), oc, 11f);
                break;

            case BlokParcalari.OzelTur.Buz:
                OyunSesi.Cal(OyunSesi.Tur.Tut, orta);
                for (int i = 0; i < xs.Length; i++)
                    for (int k = 0; k < 2; k++)
                        ParcacikAt(HucreDunya(xs[i], zs[i]) + Vector3.up * 0.2f, Color.Lerp(oc, Color.white, Random.value * 0.6f));
                Isin(orta + Vector3.up * 0.25f, new Vector3(3.4f, 0.2f, 3.4f) * hucreBoyutu, oc, 0.6f);
                UcanYazi(orta + Vector3.up * 1.5f, Dil.T("ef_dondu"), oc, 11f);
                break;

            case BlokParcalari.OzelTur.Lazer:
                OyunSesi.Cal(OyunSesi.Tur.AltinBoya, orta);
                // Çizgi boyunca parlayan bir ışın
                Vector3 bas = HucreDunya(xs[0], zs[0]), son = bas;
                for (int i = 0; i < xs.Length; i++)
                {
                    var p = HucreDunya(xs[i], zs[i]);
                    if ((p - bas).sqrMagnitude > (son - bas).sqrMagnitude) son = p;
                    ParcacikAt(p + Vector3.up * 0.2f, Color.Lerp(Renkler.Al(renk), Color.white, 0.4f));
                }
                Vector3 yon = son - bas;
                bool yatay = Mathf.Abs(yon.x) >= Mathf.Abs(yon.z);
                float boy = yon.magnitude + hucreBoyutu;
                Isin((bas + son) * 0.5f + Vector3.up * 0.4f,
                     yatay ? new Vector3(boy, 0.25f, 0.35f) : new Vector3(0.35f, 0.25f, boy), oc, 0.45f);
                UcanYazi(orta + Vector3.up * 1.5f, Dil.T("ef_lazer"), oc, 10f);
                break;
        }
    }

    // Kısa süre parlayıp sönen düz bir kutu (ışın / şok dalgası)
    class Isik { public Transform t; public Material m; public Color renk; public float omur, toplamOmur; public Vector3 olcek; }
    readonly List<Isik> isiklar = new List<Isik>();

    void Isin(Vector3 konum, Vector3 olcek, Color renk, float sure)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = "OzelIsin";
        go.transform.position = konum;
        go.transform.localScale = olcek;
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = KaroMateryali();
        var m = rend.material;
        m.color = Color.white;
        isiklar.Add(new Isik { t = go.transform, m = m, renk = renk, omur = sure, toplamOmur = sure, olcek = olcek });
    }

    void IsiklariGuncelle(float dt)
    {
        for (int n = isiklar.Count - 1; n >= 0; n--)
        {
            var s = isiklar[n];
            s.omur -= dt;
            float t = 1f - Mathf.Clamp01(s.omur / s.toplamOmur);
            s.m.color = Color.Lerp(Color.white, s.renk, t * 2f);
            s.t.localScale = new Vector3(s.olcek.x * (1f + t * 0.25f), s.olcek.y * (1f - t), s.olcek.z * (1f + t * 0.25f));
            if (s.omur <= 0f) { Destroy(s.t.gameObject); isiklar.RemoveAt(n); }
        }
    }

    // SADECE SUNUCU: bütün tahtayı boşalt (partide yeni tur)
    public void Temizle()
    {
        if (!IsServer) return;
        for (int i = 0; i < hucreler.Count; i++)
            if (hucreler[i] != Renkler.BOS) hucreler[i] = Renkler.BOS;
    }

    public int Say(byte renk)
    {
        int n = 0;
        for (int i = 0; i < hucreler.Count; i++)
            if (hucreler[i] == renk) n++;
        return n;
    }
}
