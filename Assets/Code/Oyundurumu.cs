// ============================================================================
// DECKORATE · Oyundurumu.cs
// Mekanik: Oyun akışı: Bekleme → 3-2-1 → Oynanıyor → Durduruldu → Bitti; Parti modunda turlar,
//          sıralama puanları (10/6/3/1) ve şampiyon.
// Neden:   Maçın hangi aşamada olduğunu tek bir ağ değişkeninde tutup tüm oyuncuları aynı anda
//          yönlendirmek için.
// ============================================================================

using Unity.Netcode;
using UnityEngine;

public enum OyunAsamasi : byte { Bekleme, GeriSayim, Oynaniyor, Durduruldu, Bitti }

// DECKORATE - Oyun akışı
// Bekleme: en az 2 oyuncu + herkes [R] ile hazır -> 3-2-1 -> Oynaniyor
// Oynaniyor: herkes [ESC] basarsa -> Durduruldu
// Durduruldu: herkes tekrar [ESC] basarsa devam, herkes [Q] basarsa herkes menüye döner
// PARTİ: modlar art arda oynanır. Her tur sonunda sıralamaya göre parti puanı (10 / 6 / 3 / 1),
//        10 sn sonuç ekranı, sonra sıradaki tur kendiliğinden başlar. Son turdan sonra şampiyon ekranı.
public class OyunDurumu : NetworkBehaviour
{
    public static OyunDurumu Instance { get; private set; }

    public const int MIN_OYUNCU = 2;
    public const int MAX_OYUNCU = 4;

    [SerializeField] int geriSayimSuresi = 3;
    [SerializeField] float macSuresi = 120f;   // normal modlarda maç süresi (saniye)
    [SerializeField] float blokSuresi = 105f;  // Blok Savaşı süresi (01:45)
    [SerializeField] int turArasiSure = 10;    // partide tur sonucu ekranı kaç saniye kalsın

    public static readonly int[] PARTI_PUANLARI = { 10, 6, 3, 1 }; // 1., 2., 3., 4. olana

    public NetworkVariable<OyunAsamasi> asama = new NetworkVariable<OyunAsamasi>(OyunAsamasi.Bekleme);
    public NetworkVariable<int> kalan = new NetworkVariable<int>(0);
    public NetworkVariable<OyunModu> mod = new NetworkVariable<OyunModu>(OyunModu.HerkesTek);
    public NetworkVariable<bool> takimli = new NetworkVariable<bool>(false); // blok modları 2v2 mi
    public NetworkVariable<float> kalanSure = new NetworkVariable<float>(0f); // maçın kalan süresi

    // Parti modu
    public NetworkVariable<bool> parti = new NetworkVariable<bool>(false);
    public NetworkVariable<int> partiTur = new NetworkVariable<int>(0);  // şu anki tur (0'dan başlar)
    public NetworkList<byte> partiTurlari;                               // sırayla oynanacak modlar

    public static bool Parti => Instance != null && Instance.parti.Value;
    public static int PartiTurNo => Instance != null ? Instance.partiTur.Value + 1 : 1;
    public static int PartiTurSayisi => Instance != null && Instance.partiTurlari != null && Instance.partiTurlari.Count > 0
        ? Instance.partiTurlari.Count : 4;
    public static bool PartiSonTur => Parti && Instance.partiTur.Value >= PartiTurSayisi - 1;
    public static bool PartiDevamEdiyor => Parti && Instance.partiTur.Value > 0; // 1. tur geçti
    // Partide sıradaki turun modu (yoksa -1)
    public static int SonrakiMod => Parti && Instance.partiTur.Value + 1 < Instance.partiTurlari.Count
        ? Instance.partiTurlari[Instance.partiTur.Value + 1] : -1;

    // Bir modun Dil anahtarı (partide sıradaki turun adını yazmak için)
    public static string ModAnahtariOf(OyunModu m) =>
        m == OyunModu.Takim2v2 ? "mod_takim" : m == OyunModu.BlokSavasi ? "mod_blok"
      : m == OyunModu.BlokAlan ? "mod_blok_alan" : "mod_herkes";

    // Blok oyunu (iki çeşidi de): kartlar elde, enerjiyle parça koyulur
    public static bool BlokModu => Instance != null &&
        (Instance.mod.Value == OyunModu.BlokSavasi || Instance.mod.Value == OyunModu.BlokAlan);
    // Puanlı blok: dolan sıra patlar, puan kazanılır (BlokAlan'da sıra patlamaz, alan sayılır)
    public static bool PuanModu => Instance != null && Instance.mod.Value == OyunModu.BlokSavasi;
    public static bool Bitti => Instance != null && Instance.asama.Value == OyunAsamasi.Bitti;

    // Bir rengin skoru: Blok Savaşı'nda patlatma puanı, diğer modlarda boyadığı kare sayısı
    public static int Skor(byte renk)
    {
        if (PuanModu) return OyuncuKartlar.RenkPuani(renk);
        var grid = BoyaGrid.Instance;
        return grid != null ? grid.Say(renk) : 0;
    }

    // Modun Dil anahtarı (lobide, HUD'da gösterilir)
    public static string ModAnahtari => Instance == null ? "mod_herkes"
        : Instance.parti.Value && Instance.asama.Value == OyunAsamasi.Bekleme ? "mod_parti"
        : Instance.mod.Value == OyunModu.Takim2v2 ? "mod_takim"
        : Instance.mod.Value == OyunModu.BlokSavasi ? (Instance.takimli.Value ? "mod_blok_2v2" : "mod_blok")
        : Instance.mod.Value == OyunModu.BlokAlan ? (Instance.takimli.Value ? "mod_blok_alan_2v2" : "mod_blok_alan")
        : "mod_herkes";

    // 2v2 takım: normal 2v2 modu ya da takımlı blok modları
    public static bool TakimModu => Instance != null &&
        (Instance.mod.Value == OyunModu.Takim2v2 || (BlokModu && Instance.takimli.Value));

    public static bool Oynaniyor => Instance != null && Instance.asama.Value == OyunAsamasi.Oynaniyor;
    public static bool GeriSayimda => Instance != null && Instance.asama.Value == OyunAsamasi.GeriSayim;
    public static bool Durdu => Instance != null && Instance.asama.Value == OyunAsamasi.Durduruldu;
    public static bool Beklemede => Instance != null && Instance.asama.Value == OyunAsamasi.Bekleme;

    float sayac;
    float sunucuKalan;   // sunucudaki gerçek kalan süre (ağa 0.25 sn'de bir yazılır)
    float baslaYazisiBitis;
    bool cikiliyor;

    void Awake()
    {
        Instance = this;
        partiTurlari = new NetworkList<byte>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            bool partiMi = ModAyari.Secili == OyunModu.Parti;
            parti.Value = partiMi;
            mod.Value = partiMi ? OyunModu.HerkesTek : ModAyari.Secili;     // host'un menüde seçtiği mod
            takimli.Value = !partiMi && ModAyari.BlokMu(ModAyari.Secili) && ModAyari.BlokTakim; // blokta 2v2 mi
        }

        // Oyun içi arayüz (skor çubuğu, kartlar, aksiyon tuşları) kendiliğinden oluşsun
        if (FindFirstObjectByType<OyunHUD>() == null)
            new GameObject("OyunHUD").AddComponent<OyunHUD>();
        asama.OnValueChanged += AsamaDegisti;
        kalan.OnValueChanged += KalanDegisti;
    }

    public override void OnNetworkDespawn()
    {
        asama.OnValueChanged -= AsamaDegisti;
        kalan.OnValueChanged -= KalanDegisti;
    }

    // ---------------- Sesler ----------------
    // Sunucu çağırır: olayın sesini herkese çaldırır (kart toplama, itme, fırlatma...)
    public static void HerkeseCal(OyunSesi.Tur tur, Vector3 konum)
    {
        if (Instance != null && Instance.IsServer && Instance.IsSpawned)
            Instance.SesRpc((byte)tur, konum);
    }

    [Rpc(SendTo.Everyone)]
    void SesRpc(byte tur, Vector3 konum) => OyunSesi.Cal((OyunSesi.Tur)tur, konum);

    // Geri sayımda her saniye bip
    void KalanDegisti(int eski, int yeni)
    {
        if (asama.Value == OyunAsamasi.GeriSayim && yeni > 0 && yeni < eski)
            OyunSesi.Cal(OyunSesi.Tur.Bip);
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    void AsamaDegisti(OyunAsamasi eski, OyunAsamasi yeni)
    {
        // Aşama sesleri (herkeste kendiliğinden çalar)
        if (yeni == OyunAsamasi.GeriSayim) OyunSesi.Cal(OyunSesi.Tur.Bip);                     // "3"
        else if (yeni == OyunAsamasi.Oynaniyor && eski == OyunAsamasi.GeriSayim) OyunSesi.Cal(OyunSesi.Tur.Basla);
        else if (yeni == OyunAsamasi.Durduruldu) ArayuzSesi.Cal(ArayuzSesi.Tur.Ac);
        else if (yeni == OyunAsamasi.Oynaniyor && eski == OyunAsamasi.Durduruldu) ArayuzSesi.Cal(ArayuzSesi.Tur.Kapa);
        else if (yeni == OyunAsamasi.Bitti) OyunSesi.Cal(OyunSesi.Tur.Basla);

        // Sadece maç başında "BAŞLA!" yaz, duraklatmadan dönünce yazma
        if (yeni == OyunAsamasi.Oynaniyor && eski == OyunAsamasi.GeriSayim)
        {
            baslaYazisiBitis = Time.time + 1.5f;
            if (IsServer) BaglantiMenusu.OdayiKilitle(); // açık oda listesinden kaldır
        }
    }

    // ---------------- Sunucu mantığı ----------------
    void Update()
    {
        if (!IsServer || cikiliyor) return;

        switch (asama.Value)
        {
            case OyunAsamasi.Bekleme:
                if (HerkesHazir())
                {
                    if (parti.Value) PartiListesiKur();
                    kalan.Value = geriSayimSuresi;
                    sayac = 1f;
                    asama.Value = OyunAsamasi.GeriSayim;
                }
                break;

            case OyunAsamasi.GeriSayim:
                if (PartiDevamEdiyor)
                {
                    // Partinin sonraki turları: hazır beklenmez, biri çıkıp 2 kişiden az kalınırsa parti biter
                    if (OyuncuSayisi < MIN_OYUNCU) { PartiyiBitir(); break; }
                }
                else if (!HerkesHazir())
                {
                    asama.Value = OyunAsamasi.Bekleme;
                    break;
                }
                sayac -= Time.deltaTime;
                if (sayac <= 0f)
                {
                    sayac = 1f;
                    kalan.Value--;
                    if (kalan.Value <= 0)
                    {
                        sunucuKalan = BlokModu ? blokSuresi : macSuresi;
                        kalanSure.Value = sunucuKalan;
                        asama.Value = OyunAsamasi.Oynaniyor;
                    }
                }
                break;

            case OyunAsamasi.Oynaniyor:
                // Maç süresi
                sunucuKalan -= Time.deltaTime;
                if (Mathf.Abs(kalanSure.Value - sunucuKalan) > 0.25f || sunucuKalan <= 0f)
                    kalanSure.Value = Mathf.Max(0f, sunucuKalan);
                if (sunucuKalan <= 0f)
                {
                    if (parti.Value)
                    {
                        TurPuanlariniVer();
                        kalan.Value = turArasiSure; // sonuç ekranında geri sayım
                        sayac = 1f;
                    }
                    asama.Value = OyunAsamasi.Bitti; // süre bitti: kazanan ekranı
                    break;
                }

                if (OySayisi(o => o.durdur.Value) == OyuncuSayisi && OyuncuSayisi > 0)
                {
                    foreach (var o in OyuncuLobi.Hepsi) o.cikis.Value = false;
                    asama.Value = OyunAsamasi.Durduruldu;
                }
                break;

            case OyunAsamasi.Durduruldu:
                if (OyuncuSayisi > 0 && OySayisi(o => o.cikis.Value) == OyuncuSayisi)
                {
                    // Herkes çıkmaya oy verdi: host kapatınca herkes menüye düşer
                    cikiliyor = true;
                    OyunYonetici.Instance?.MenuyeDon();
                }
                else if (OySayisi(o => o.durdur.Value) == 0)
                {
                    foreach (var o in OyuncuLobi.Hepsi) o.cikis.Value = false;
                    asama.Value = OyunAsamasi.Oynaniyor;
                }
                break;

            case OyunAsamasi.Bitti:
                // Parti: tur sonucu ekranından sonra sıradaki tur
                if (!parti.Value || PartiSonTur) break;
                if (OyuncuSayisi < MIN_OYUNCU) { PartiyiBitir(); break; }
                sayac -= Time.deltaTime;
                if (sayac <= 0f)
                {
                    sayac = 1f;
                    kalan.Value--;
                    if (kalan.Value <= 0) SonrakiTur();
                }
                break;
        }
    }

    // ---------------- Parti ----------------
    // Turlar: Herkes Tek -> Blok Puan -> 2v2 Takım (sadece 2 ya da 4 kişiyken) -> Blok Alan
    void PartiListesiKur()
    {
        partiTurlari.Clear();
        partiTurlari.Add((byte)OyunModu.HerkesTek);
        partiTurlari.Add((byte)OyunModu.BlokSavasi);
        if (OyuncuSayisi % 2 == 0) partiTurlari.Add((byte)OyunModu.Takim2v2);
        partiTurlari.Add((byte)OyunModu.BlokAlan);
        partiTur.Value = 0;
        mod.Value = OyunModu.HerkesTek;
        takimli.Value = false;
        foreach (var o in OyuncuLobi.Hepsi) { o.partiPuani.Value = 0; o.sonTurPuani.Value = 0; o.sonTurSira.Value = 0; }
    }

    // Turun sıralamasına göre parti puanı: 1. 10, 2. 6, 3. 3, 4. 1 (eşitlerde ikisi de üstteki puanı alır)
    void TurPuanlariniVer()
    {
        var renkler = new System.Collections.Generic.List<byte>();
        foreach (var o in OyuncuLobi.Hepsi) if (!renkler.Contains(o.Renk)) renkler.Add(o.Renk);
        renkler.Sort((a, b) => Skor(b).CompareTo(Skor(a)));

        int sira = 0;
        for (int i = 0; i < renkler.Count; i++)
        {
            if (i > 0 && Skor(renkler[i]) < Skor(renkler[i - 1])) sira = i;
            int p = PARTI_PUANLARI[Mathf.Min(sira, PARTI_PUANLARI.Length - 1)];
            foreach (var o in OyuncuLobi.Hepsi)
            {
                if (o.Renk != renkler[i]) continue;   // 2v2'de takımdaki herkes aynı puanı alır
                o.partiPuani.Value += p;
                o.sonTurPuani.Value = p;
                o.sonTurSira.Value = sira + 1;
            }
        }
    }

    void SonrakiTur()
    {
        int yeni = partiTur.Value + 1;
        // Takım turu tek sayıda oyuncuyla oynanamaz (biri çıktıysa) -> atla
        while (yeni < partiTurlari.Count && partiTurlari[yeni] == (byte)OyunModu.Takim2v2 && OyuncuSayisi % 2 != 0)
            yeni++;
        if (yeni >= partiTurlari.Count) { PartiyiBitir(); return; }

        partiTur.Value = yeni;
        mod.Value = (OyunModu)partiTurlari[yeni];
        takimli.Value = false;
        if (mod.Value == OyunModu.Takim2v2) TakimlariDengele();

        TurIcinSifirla();
        kalan.Value = geriSayimSuresi;
        sayac = 1f;
        asama.Value = OyunAsamasi.GeriSayim;
    }

    // Takım turunda adil takımlar: 1. ve 4. bir takımda, 2. ve 3. diğer takımda
    static void TakimlariDengele()
    {
        var liste = new System.Collections.Generic.List<OyuncuLobi>(OyuncuLobi.Hepsi);
        liste.Sort((a, b) => b.partiPuani.Value.CompareTo(a.partiPuani.Value));
        byte[] desen = { 1, 2, 2, 1 };
        for (int i = 0; i < liste.Count; i++) liste[i].takim.Value = desen[i % 4];
    }

    // Tahtayı, kartları, oyuncuları yeni tura hazırla
    static void TurIcinSifirla()
    {
        BoyaGrid.Instance?.Temizle();
        KartSpawner.Instance?.HepsiniTemizle();
        foreach (var o in OyuncuLobi.Hepsi)
        {
            o.durdur.Value = false;
            o.cikis.Value = false;
            o.GetComponent<OyuncuKartlar>()?.SunucuSifirla();
            o.GetComponent<OyuncuEtkilesim>()?.SunucuSifirla();
            o.GetComponent<OyuncuHareket>()?.BaslangicaDonRpc();
        }
    }

    // Parti erken bitti (oyuncu kalmadı) ya da son tur oynandı: şampiyon ekranı
    void PartiyiBitir()
    {
        if (partiTurlari.Count > 0) partiTur.Value = partiTurlari.Count - 1;
        asama.Value = OyunAsamasi.Bitti;
    }

    bool HerkesHazir()
    {
        var liste = NetworkManager.ConnectedClientsList;
        if (liste.Count < MIN_OYUNCU) return false;
        if (TakimModu && !TakimlarDengeli()) return false;

        foreach (var c in liste)
        {
            if (c.PlayerObject == null) return false;
            var lobi = c.PlayerObject.GetComponent<OyuncuLobi>();
            if (lobi == null || !lobi.hazir.Value) return false;
        }
        return true;
    }

    static int OyuncuSayisi => OyuncuLobi.Hepsi.Count;

    // 2v2 modunda iki takımda da en az 1 kişi olmalı ve sayılar eşit olmalı (1v1 ya da 2v2)
    static bool TakimlarDengeli()
    {
        int k = OyuncuLobi.TakimSayisi(1), m = OyuncuLobi.TakimSayisi(2);
        return k >= 1 && k == m;
    }

    static int OySayisi(System.Func<OyuncuLobi, bool> kosul)
    {
        int n = 0;
        foreach (var o in OyuncuLobi.Hepsi) if (kosul(o)) n++;
        return n;
    }
}
