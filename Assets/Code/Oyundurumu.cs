using Unity.Netcode;
using UnityEngine;

public enum OyunAsamasi : byte { Bekleme, GeriSayim, Oynaniyor, Durduruldu, Bitti }

// DECKORATE - Oyun akışı
// Bekleme: en az 2 oyuncu + herkes [R] ile hazır -> 3-2-1 -> Oynaniyor
// Oynaniyor: herkes [ESC] basarsa -> Durduruldu
// Durduruldu: herkes tekrar [ESC] basarsa devam, herkes [Q] basarsa herkes menüye döner
public class OyunDurumu : NetworkBehaviour
{
    public static OyunDurumu Instance { get; private set; }

    public const int MIN_OYUNCU = 2;
    public const int MAX_OYUNCU = 4;

    [SerializeField] int geriSayimSuresi = 3;
    [SerializeField] float macSuresi = 120f;   // normal modlarda maç süresi (saniye)
    [SerializeField] float blokSuresi = 105f;  // Blok Savaşı süresi (01:45)

    public NetworkVariable<OyunAsamasi> asama = new NetworkVariable<OyunAsamasi>(OyunAsamasi.Bekleme);
    public NetworkVariable<int> kalan = new NetworkVariable<int>(0);
    public NetworkVariable<OyunModu> mod = new NetworkVariable<OyunModu>(OyunModu.HerkesTek);
    public NetworkVariable<float> kalanSure = new NetworkVariable<float>(0f); // maçın kalan süresi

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
        : Instance.mod.Value == OyunModu.Takim2v2 ? "mod_takim"
        : Instance.mod.Value == OyunModu.BlokSavasi ? "mod_blok"
        : Instance.mod.Value == OyunModu.BlokAlan ? "mod_blok_alan"
        : "mod_herkes";

    public static bool TakimModu => Instance != null && Instance.mod.Value == OyunModu.Takim2v2;

    public static bool Oynaniyor => Instance != null && Instance.asama.Value == OyunAsamasi.Oynaniyor;
    public static bool GeriSayimda => Instance != null && Instance.asama.Value == OyunAsamasi.GeriSayim;
    public static bool Durdu => Instance != null && Instance.asama.Value == OyunAsamasi.Durduruldu;
    public static bool Beklemede => Instance != null && Instance.asama.Value == OyunAsamasi.Bekleme;

    float sayac;
    float sunucuKalan;   // sunucudaki gerçek kalan süre (ağa 0.25 sn'de bir yazılır)
    float baslaYazisiBitis;
    bool cikiliyor;

    void Awake() => Instance = this;

    public override void OnNetworkSpawn()
    {
        if (IsServer) mod.Value = ModAyari.Secili; // host'un menüde seçtiği mod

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
                    kalan.Value = geriSayimSuresi;
                    sayac = 1f;
                    asama.Value = OyunAsamasi.GeriSayim;
                }
                break;

            case OyunAsamasi.GeriSayim:
                if (!HerkesHazir())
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
        }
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

    // ---------------- Test arayüzü ----------------
    GUIStyle ortaStil, buyukStil, ipButonStil, bantStil;
    Texture2D arkaPlan;
    string hostIp;
    float kopyalandiBitis;

    // Bekleme odası, geri sayım ve duraklatma ekranları artık OyunHUD / LobiEkrani'nde (Canvas ile).


    void StilleriHazirla(int boyut)
    {
        ortaStil ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true };
        ortaStil.fontSize = boyut;
        ortaStil.normal.textColor = Color.white;

        buyukStil ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        buyukStil.fontSize = Mathf.RoundToInt(Screen.height / 4f);

        ipButonStil ??= new GUIStyle(GUI.skin.button) { richText = true };
        ipButonStil.fontSize = Mathf.RoundToInt(boyut * 0.8f);

        bantStil ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, richText = true };
        bantStil.fontSize = Mathf.RoundToInt(boyut * 0.8f);

        if (arkaPlan == null)
        {
            arkaPlan = new Texture2D(1, 1);
            arkaPlan.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.18f, 0.96f));
            arkaPlan.Apply();
        }
    }

    // ---- Bekleme odası ----
    void BeklemeEkrani(int boyut)
    {
        float w = Screen.width, h = Screen.height;
        int alt = Mathf.RoundToInt(boyut * 0.8f);

        GUI.Label(new Rect(0, h * 0.06f, w, h * 0.18f), $"<size={boyut * 3}><b>DECKORATE</b></size>", ortaStil);

        // Online odada katılma kodu herkese, LAN'da IP sadece host'a gösterilir
        string kod = BaglantiMenusu.KatilmaKodu;
        bool online = !string.IsNullOrEmpty(kod);

        if (online || IsHost)
        {
            if (!online) hostIp ??= BaglantiMenusu.YerelIpBul();
            string kopyalanacak = online ? kod : hostIp;

            bool kopyalandi = Time.time < kopyalandiBitis;
            string butonYazi = kopyalandi
                ? $"<color=#5f5><b>{Dil.T("kopyalandi")}</b></color>"
                : $"<color=#fd5>{Dil.T(online ? "katilma_kodu" : "host_ip")}  <b>{kopyalanacak}</b></color>   <color=#aab>{Dil.T("kopyala_ipucu")}</color>";

            float bw = Mathf.Min(w * 0.8f, alt * 26f), bh = alt * 2.2f;
            if (GUI.Button(new Rect((w - bw) / 2f, h * 0.24f, bw, bh), butonYazi, ipButonStil))
            {
                GUIUtility.systemCopyBuffer = kopyalanacak;
                kopyalandiBitis = Time.time + 1.5f;
            }
        }

        var oyuncular = SiraliOyuncular();
        string yazi = "";
        if (!string.IsNullOrEmpty(BaglantiMenusu.OdaAdi))
            yazi += $"<b>{BaglantiMenusu.OdaAdi}</b>\n";
        string modAdi = Dil.T(TakimModu ? "mod_takim" : "mod_herkes");
        yazi += $"<size={alt}><color=#fd5>{Dil.T("mod_satiri", modAdi)}</color></size>\n";
        yazi += $"<color=#9ab>{Dil.T("oyuncular_bekleniyor", oyuncular.Count, MAX_OYUNCU)}</color>\n\n";

        OyuncuLobi ben = null;
        foreach (var o in oyuncular) if (o.IsOwner) ben = o;

        if (TakimModu)
        {
            // İki takımı ayrı ayrı listele
            for (byte t = 1; t <= 2; t++)
            {
                string hex = ColorUtility.ToHtmlStringRGB(Renkler.Al(t));
                yazi += $"<color=#{hex}><b>{Dil.T(t == 1 ? "takim_kirmizi" : "takim_mavi")}  ({OyuncuLobi.TakimSayisi(t)}/2)</b></color>\n";
                int n = 0;
                foreach (var o in oyuncular)
                {
                    if (o.takim.Value != t) continue;
                    yazi += $"{OyuncuAdi(o)}     {HazirYazisi(o)}\n";
                    n++;
                }
                for (; n < 2; n++) yazi += $"<color=#445>□  {Dil.T("bos_yer")}</color>\n";
                yazi += "\n";
            }
        }
        else
        {
            foreach (var o in oyuncular)
                yazi += $"{OyuncuAdi(o)}     {HazirYazisi(o)}\n";
            for (int i = oyuncular.Count; i < MAX_OYUNCU; i++)
                yazi += $"<color=#445>□  {Dil.T("bos_yer")}</color>\n";
            yazi += "\n";
        }

        if (oyuncular.Count < MIN_OYUNCU)
            yazi += $"<size={alt}><color=#fa5>{Dil.T("min_oyuncu", MIN_OYUNCU)}</color></size>\n";
        else if (TakimModu && !TakimlarDengeli())
            yazi += $"<size={alt}><color=#fa5>{Dil.T("takimlar_esit")}</color></size>\n";

        if (ben != null && TakimModu)
            yazi += $"<size={alt}><color=#ccc>{Dil.T("takim_degistir")}</color></size>\n";

        if (ben != null)
            yazi += ben.hazir.Value
                ? $"<size={alt}><color=#ccc>{Dil.T("hazir_iptal")}</color></size>\n"
                : $"<size={alt}><b>{Dil.T("hazir_ol")}</b></size>\n";

        yazi += $"<size={alt}><color=#778>{Dil.T("menuye_don")}</color></size>";

        GUI.Label(new Rect(0, h * 0.35f, w, h * 0.65f), yazi, ortaStil);
    }

    // ---- Duraklatma ekranı: boyama durumu + oylama ----
    void DurdurulduEkrani(int boyut)
    {
        float w = Screen.width, h = Screen.height;
        int alt = Mathf.RoundToInt(boyut * 0.8f);
        var grid = BoyaGrid.Instance;
        int toplam = grid != null ? grid.ToplamKaro : 1;

        string yazi = $"<size={boyut * 2}><b>{Dil.T("oyun_durduruldu")}</b></size>\n\n";
        yazi += $"<color=#9ab>{Dil.T("boyama_durumu")}</color>\n\n";

        OyuncuLobi ben = null;
        int bos = toplam;
        foreach (var o in SiraliOyuncular())
        {
            int n = grid != null ? grid.Say(o.Renk) : 0;
            bos -= n;
            int yuzde = n * 100 / toplam;

            // Basit yüzde çubuğu: ▮▮▮▮▯▯▯▯▯▯
            int dolu = Mathf.Clamp(Mathf.RoundToInt(yuzde / 10f), 0, 10);
            string hex = ColorUtility.ToHtmlStringRGB(Renkler.Al(o.Renk));
            string cubuk = $"<color=#{hex}>{new string('▮', dolu)}</color><color=#334>{new string('▯', 10 - dolu)}</color>";

            string oylar = (o.durdur.Value ? "" : $"  <color=#5f5>{Dil.T("oy_devam_etiket")}</color>") +
                           (o.cikis.Value ? $"  <color=#f66>{Dil.T("oy_cikis_etiket")}</color>" : "");

            yazi += $"{OyuncuAdi(o)}   {cubuk}  <b>{Dil.Yuzde(yuzde)}</b>  <color=#889>{Dil.T("karo", n)}</color>{oylar}\n";
            if (o.IsOwner) ben = o;
        }
        yazi += $"<color=#667>{Dil.T("bos_alan", Dil.Yuzde(Mathf.Max(0, bos) * 100 / toplam))}</color>\n\n";

        int devamOy = OySayisi(o => !o.durdur.Value);
        int cikisOy = OySayisi(o => o.cikis.Value);
        yazi += $"<size={alt}>{Dil.T("devam_icin", devamOy, OyuncuSayisi)}</size>\n";
        yazi += $"<size={alt}>{Dil.T("cikmak_icin", cikisOy, OyuncuSayisi)}</size>\n";

        if (ben != null)
        {
            string benimOy = Dil.T(!ben.durdur.Value ? "oy_devam" : ben.cikis.Value ? "oy_cikis" : "oy_yok");
            yazi += $"\n<size={alt}><color=#aab>{Dil.T("senin_oyun", benimOy)}</color></size>";
        }

        GUI.Label(new Rect(0, h * 0.08f, w, h * 0.9f), yazi, ortaStil);
    }

    static System.Collections.Generic.List<OyuncuLobi> SiraliOyuncular()
    {
        var liste = OyuncuLobi.Hepsi;
        liste.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
        return liste;
    }

    static string OyuncuAdi(OyuncuLobi o)
    {
        string hex = ColorUtility.ToHtmlStringRGB(Renkler.Al(o.Renk));
        string sen = o.IsOwner ? $" <color=#ccc>{Dil.T("sen")}</color>" : "";
        // 2v2'de takım arkadaşları aynı renkte, o yüzden numarayla ayırt edilir
        string ad = TakimModu ? Dil.T("oyuncu_n", o.Numara) : Renkler.Isim(o.Renk);
        return $"<color=#{hex}>■  <b>{ad}</b></color>{sen}";
    }

    static string HazirYazisi(OyuncuLobi o) => o.hazir.Value
        ? $"<color=#5f5><b>{Dil.T("hazir")}</b></color>"
        : $"<color=#888>{Dil.T("bekliyor")}</color>";
}
