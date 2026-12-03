// ============================================================================
// DECKORATE · LobiEkrani.cs
// Mekanik: Bekleme odası: oyuncu kartları, logo seçimi, oda kodu kopyalama, hazır durumu ve 3-2-1
//          geri sayım.
// Neden:   Oyuna girmeden önce herkesin hazır ve takımların dengeli olduğundan emin olmak için.
// ============================================================================

using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Oyun sahnesindeki bekleme odası (lobi) ekranı + geri sayım / BAŞLA yazısı
// OyunHUD kendisi ekler, sahneye bir şey koymana gerek yok.
// Menüyle aynı tarz: dalgalanan başlık, kart yağmuru, oyuncu kartları, tıklanabilir butonlar.
public class LobiEkrani : MonoBehaviour
{
    static readonly Color ArkaPlan = new Color(0.06f, 0.08f, 0.18f, 1f);
    static readonly Color KartRengi = new Color(0.12f, 0.15f, 0.30f, 1f);
    static readonly Color Soluk = new Color(0.60f, 0.65f, 0.80f);
    static readonly Color Yesil = new Color(0.20f, 0.70f, 0.35f);
    static readonly Color Gri = new Color(0.32f, 0.35f, 0.48f);
    static readonly Color Mor = new Color(0.45f, 0.35f, 0.85f);

    CanvasGroup grup;
    RectTransform katman;

    TMP_Text baslik, odaAdi, modYazi, kodYazi, oyuncuSayisi, uyari, vsYazi, takimSol, takimSag;
    Image modCip;
    GameObject kodButonGo;
    Button hazirBtn, takimBtn, menuBtn;
    Image hazirImg;
    TMP_Text hazirYazi, takimYazi, menuYazi;

    class Slot
    {
        public RectTransform rt;
        public Image arka, serit, ikon, logo;
        public Button logoBtn;
        public GameObject degistirGo;
        public TMP_Text degistirYazi;
        public Outline cerceve;
        public TMP_Text isim, durum, sen;
        public Image durumArka;
        public float ziplama;
        public bool sonHazir;
    }
    readonly Slot[] slotlar = new Slot[4];

    // Logo seçim paneli
    GameObject logoPanel;
    readonly List<(Image arka, Outline cerceve)> logoSecenekleri = new List<(Image, Outline)>();
    TMP_Text logoBaslik, logoTamamYazi;

    // Geri sayım
    TMP_Text buyukYazi;
    TMP_Text turYazi; // partide geri sayımın üstünde: "TUR 2/4 • BLOK PUAN"
    int sonKalan = -1;
    float buyukPunch, baslaBitis;
    OyunAsamasi sonAsama = OyunAsamasi.Bekleme;

    float kopyalandiBitis;
    string hostIp;

    // Kart yağmuru
    RectTransform yagmur;
    readonly List<(RectTransform rt, float hiz, float donus)> dusenler = new List<(RectTransform, float, float)>();

    // ------------------------------------------------------------------ kurulum
    void Start()
    {
        var go = new GameObject("LobiKatmani", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        katman = (RectTransform)go.transform;
        Doldur(katman);
        grup = go.GetComponent<CanvasGroup>();

        Doldur(Kutu("Arka", katman, ArkaPlan).rectTransform);
        KartYagmuruKur();

        baslik = Yazi(katman, RenkliBaslik("DECKORATE"), 130, Color.white, new Vector2(0, 400), new Vector2(1400, 170), true);

        odaAdi = Yazi(katman, "", 40, Color.white, new Vector2(0, 300), new Vector2(1200, 56), true);

        modCip = Kutu("ModCip", katman, Yesil);
        Yerlestir(modCip.rectTransform, new Vector2(0, 245), new Vector2(360, 48));
        modYazi = Yazi(modCip.transform, "", 26, Color.white, Vector2.zero, new Vector2(360, 48), true);

        // Katılma kodu / IP: tıklayınca kopyalanır
        var kodBtn = Buton(katman, new Vector2(0, 178), new Vector2(680, 62), new Color(0.05f, 0.06f, 0.14f, 1f), out kodYazi, 28);
        kodButonGo = kodBtn.gameObject;
        kodBtn.onClick.AddListener(Kopyala);

        oyuncuSayisi = Yazi(katman, "", 28, Soluk, new Vector2(0, 112), new Vector2(1000, 40), false);

        takimSol = Yazi(katman, "", 30, Renkler.Al(1), new Vector2(-335, 108), new Vector2(560, 44), true);
        takimSag = Yazi(katman, "", 30, Renkler.Al(2), new Vector2(335, 108), new Vector2(560, 44), true);
        vsYazi = Yazi(katman, "VS", 70, Color.white, new Vector2(0, -60), new Vector2(160, 100), true);

        for (int i = 0; i < 4; i++) slotlar[i] = SlotKur(i);

        uyari = Yazi(katman, "", 28, new Color(1f, 0.67f, 0.3f), new Vector2(0, -248), new Vector2(1200, 40), true);

        hazirBtn = Buton(katman, Vector2.zero, new Vector2(380, 82), Yesil, out hazirYazi, 32);
        hazirImg = hazirBtn.GetComponent<Image>();
        hazirBtn.onClick.AddListener(() => BenimLobim()?.HazirDegistirIstek());

        takimBtn = Buton(katman, Vector2.zero, new Vector2(340, 82), Mor, out takimYazi, 28);
        takimBtn.onClick.AddListener(() => BenimLobim()?.TakimDegistirIstek());

        menuBtn = Buton(katman, Vector2.zero, new Vector2(300, 82), Gri, out menuYazi, 28);
        menuBtn.onClick.AddListener(() => OyunYonetici.Instance?.MenuyeDon());

        // Geri sayım ve BAŞLA: lobi katmanının dışında, her zaman en üstte
        buyukYazi = Yazi(transform, "", 260, Color.white, Vector2.zero, new Vector2(1400, 400), true);
        buyukYazi.outlineWidth = 0.18f;
        buyukYazi.outlineColor = new Color32(0, 0, 0, 200);
        buyukYazi.transform.SetAsLastSibling();

        LogoPaneliKur();

        turYazi = Yazi(transform, "", 56, new Color(1f, 0.85f, 0.3f), new Vector2(0, 250), new Vector2(1600, 90), true);
        turYazi.outlineWidth = 0.2f;
        turYazi.outlineColor = new Color32(0, 0, 0, 220);
        turYazi.transform.SetAsLastSibling();
    }

    Slot SlotKur(int i)
    {
        var s = new Slot();
        s.arka = Kutu("Slot" + i, katman, KartRengi);
        s.rt = s.arka.rectTransform;
        Yerlestir(s.rt, Vector2.zero, new Vector2(250, 290));
        s.cerceve = s.arka.gameObject.AddComponent<Outline>();
        s.cerceve.effectDistance = new Vector2(4, -4);

        s.serit = Kutu("Serit", s.rt, Color.white);
        var srt = s.serit.rectTransform;
        srt.anchorMin = new Vector2(0, 1); srt.anchorMax = new Vector2(1, 1); srt.pivot = new Vector2(0.5f, 1);
        srt.sizeDelta = new Vector2(0, 14); srt.anchoredPosition = Vector2.zero;

        s.ikon = Kutu("Ikon", s.rt, Color.white);
        Yerlestir(s.ikon.rectTransform, new Vector2(0, 40), new Vector2(100, 100));
        var ikonCerceve = s.ikon.gameObject.AddComponent<Outline>();
        ikonCerceve.effectColor = new Color(1, 1, 1, 0.85f);
        ikonCerceve.effectDistance = new Vector2(3, -3);

        // Oyuncunun logosu (renkli kutunun üstünde). Kendi kartında tıklayınca seçim paneli açılır.
        s.logo = Kutu("Logo", s.ikon.transform, Color.white);
        Doldur(s.logo.rectTransform);
        s.logo.rectTransform.offsetMin = new Vector2(5, 5);
        s.logo.rectTransform.offsetMax = new Vector2(-5, -5);
        s.logo.preserveAspect = true;
        s.ikon.raycastTarget = true;
        s.logoBtn = s.ikon.gameObject.AddComponent<Button>();
        s.logoBtn.targetGraphic = s.ikon;
        s.logoBtn.transition = Selectable.Transition.None;
        s.logoBtn.onClick.AddListener(LogoPaneliniAc);

        // "DEĞİŞTİR" etiketi (sadece kendi kartında)
        var degistir = Kutu("Degistir", s.rt, new Color(1f, 0.82f, 0.25f));
        Yerlestir(degistir.rectTransform, new Vector2(0, -8), new Vector2(110, 24));
        var dy = Yazi(degistir.transform, "", 15, new Color(0.1f, 0.1f, 0.2f), Vector2.zero, new Vector2(110, 24), true);
        s.degistirYazi = dy;
        s.degistirGo = degistir.gameObject;

        s.isim = Yazi(s.rt, "", 30, Color.white, new Vector2(0, -50), new Vector2(236, 44), true);
        s.isim.enableAutoSizing = true;   // uzun isimler karta sığsın
        s.isim.fontSizeMin = 16;
        s.isim.fontSizeMax = 30;

        s.durumArka = Kutu("Durum", s.rt, Gri);
        Yerlestir(s.durumArka.rectTransform, new Vector2(0, -105), new Vector2(190, 42));
        s.durum = Yazi(s.durumArka.transform, "", 24, Color.white, Vector2.zero, new Vector2(190, 42), true);

        s.sen = Yazi(s.rt, "", 20, new Color(1f, 0.9f, 0.4f), new Vector2(80, 122), new Vector2(100, 30), true);
        return s;
    }

    // ------------------------------------------------------------------ her kare
    void Update()
    {
        if (grup == null) return;

        bool goster = OyunDurumu.Beklemede;
        grup.alpha = Mathf.MoveTowards(grup.alpha, goster ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        grup.blocksRaycasts = goster;
        grup.interactable = goster;

        GeriSayimiGuncelle();
        if (grup.alpha <= 0f) return;

        BaslikDalgasi();
        KartYagmuruGuncelle();
        BilgileriGuncelle();
        SlotlariGuncelle();
        ButonlariGuncelle();
        LogoPaneliniGuncelle();
    }

    void BilgileriGuncelle()
    {
        bool takim = OyunDurumu.TakimModu;
        odaAdi.text = BaglantiMenusu.OdaAdi ?? "";
        modYazi.text = Dil.T(OyunDurumu.ModAnahtari);
        modCip.color = OyunDurumu.Parti ? new Color(0.85f, 0.62f, 0.10f)
                     : takim ? Mor
                     : OyunDurumu.BlokModu ? new Color(0.85f, 0.45f, 0.15f)
                     : new Color(0.15f, 0.55f, 0.62f);

        // Online: kod herkese, LAN: IP sadece host'a
        string kod = BaglantiMenusu.KatilmaKodu;
        bool online = !string.IsNullOrEmpty(kod);
        bool host = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        kodButonGo.SetActive(online || host);
        if (online || host)
        {
            if (!online) hostIp ??= BaglantiMenusu.YerelIpBul();
            string deger = online ? kod : hostIp;
            kodYazi.text = Time.time < kopyalandiBitis
                ? $"<color=#6bff8a>{Dil.T("kopyalandi")}</color>"
                : $"<color=#ffd84d>{Dil.T(online ? "katilma_kodu" : "host_ip")}  <b>{deger}</b></color>   <size=22><color=#aab>{Dil.T("kopyala_ipucu")}</color></size>";
        }

        int n = OyuncuLobi.Hepsi.Count;
        oyuncuSayisi.gameObject.SetActive(!takim);
        oyuncuSayisi.text = Dil.T("oyuncular_bekleniyor", n, OyunDurumu.MAX_OYUNCU);

        takimSol.gameObject.SetActive(takim);
        takimSag.gameObject.SetActive(takim);
        vsYazi.gameObject.SetActive(takim);
        if (takim)
        {
            takimSol.text = $"{Dil.T("takim_kirmizi")}  ({OyuncuLobi.TakimSayisi(1)}/2)";
            takimSag.text = $"{Dil.T("takim_mavi")}  ({OyuncuLobi.TakimSayisi(2)}/2)";
            vsYazi.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 3f) * 0.06f);
        }

        // Uyarı satırı
        int k = OyuncuLobi.TakimSayisi(1), m = OyuncuLobi.TakimSayisi(2);
        if (n < OyunDurumu.MIN_OYUNCU) uyari.text = Dil.T("min_oyuncu", OyunDurumu.MIN_OYUNCU);
        else if (takim && !(k >= 1 && k == m)) uyari.text = Dil.T("takimlar_esit");
        else uyari.text = "";
    }

    void SlotlariGuncelle()
    {
        bool takim = OyunDurumu.TakimModu;
        var oyuncular = new List<OyuncuLobi>(OyuncuLobi.Hepsi);
        oyuncular.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));

        // Hangi slota kim oturacak
        var yerlesim = new OyuncuLobi[4];
        if (takim)
        {
            int sol = 0, sag = 2;
            foreach (var o in oyuncular)
            {
                if (o.takim.Value == 2) { if (sag < 4) yerlesim[sag++] = o; }
                else { if (sol < 2) yerlesim[sol++] = o; }
            }
        }
        else
        {
            for (int i = 0; i < oyuncular.Count && i < 4; i++) yerlesim[i] = oyuncular[i];
        }

        float[] xHerkes = { -435f, -145f, 145f, 435f };
        float[] xTakim = { -470f, -200f, 200f, 470f };

        for (int i = 0; i < 4; i++)
        {
            var s = slotlar[i];
            var o = yerlesim[i];
            float x = takim ? xTakim[i] : xHerkes[i];

            // Hazır olunca kart zıplasın
            bool hazir = o != null && o.hazir.Value;
            if (hazir && !s.sonHazir) s.ziplama = 1f;
            s.sonHazir = hazir;
            s.ziplama = Mathf.MoveTowards(s.ziplama, 0f, Time.unscaledDeltaTime * 3f);
            float zip = Mathf.Sin(s.ziplama * Mathf.PI) * 30f;
            float suzul = o != null ? Mathf.Sin(Time.time * 1.6f + i) * 5f : 0f;
            s.rt.anchoredPosition = new Vector2(x, -60f + zip + suzul);

            if (o == null)
            {
                // Boş slot
                s.arka.color = new Color(KartRengi.r, KartRengi.g, KartRengi.b, 0.35f);
                s.cerceve.effectColor = new Color(1, 1, 1, 0.08f);
                s.serit.color = new Color(1, 1, 1, 0.08f);
                s.ikon.gameObject.SetActive(false);
                s.degistirGo.SetActive(false);
                s.durumArka.gameObject.SetActive(false);
                s.isim.text = Dil.T("bos_yer");
                s.isim.color = new Color(1, 1, 1, 0.3f);
                s.sen.text = "";
                continue;
            }

            Color renk = Renkler.Al(o.Renk);
            s.arka.color = KartRengi;
            s.serit.color = renk;
            s.ikon.gameObject.SetActive(true);
            s.ikon.color = renk;
            s.ikon.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(Time.time * 2f + i) * 6f);
            s.logo.sprite = Logolar.Al(o.logo.Value);
            s.logo.enabled = s.logo.sprite != null;
            s.logoBtn.interactable = o.IsOwner;
            s.ikon.raycastTarget = o.IsOwner;
            s.degistirGo.SetActive(o.IsOwner);
            s.degistirYazi.text = Dil.T("logo_degistir");
            if (o.IsOwner) s.degistirGo.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 4f) * 0.06f);
            s.cerceve.effectColor = hazir ? new Color(0.4f, 1f, 0.55f, 0.95f)
                                  : o.IsOwner ? new Color(1f, 0.9f, 0.4f, 0.8f)
                                  : new Color(1, 1, 1, 0.12f);

            s.isim.text = o.Ad;
            s.isim.color = renk;
            s.sen.text = o.IsOwner ? Dil.T("sen_etiket") : "";

            s.durumArka.gameObject.SetActive(true);
            s.durumArka.color = hazir ? Yesil : Gri;
            s.durum.text = Dil.T(hazir ? "hazir" : "bekliyor").ToUpper();
        }
    }

    void ButonlariGuncelle()
    {
        bool takim = OyunDurumu.TakimModu;
        var ben = BenimLobim();
        bool hazir = ben != null && ben.hazir.Value;

        hazirYazi.text = Dil.T(hazir ? "lobi_hazir_iptal" : "lobi_hazir_ol");
        // Hazır değilsen buton nabız atsın, dikkat çeksin
        hazirImg.color = hazir ? Gri : Color.Lerp(Yesil, new Color(0.3f, 0.85f, 0.45f), Mathf.PingPong(Time.time * 1.5f, 1f));
        takimYazi.text = Dil.T("lobi_takim");
        menuYazi.text = Dil.T("lobi_menu");

        takimBtn.gameObject.SetActive(takim);
        float y = -345f;
        if (takim)
        {
            Yerlestir((RectTransform)takimBtn.transform, new Vector2(-380, y), new Vector2(340, 82));
            Yerlestir((RectTransform)hazirBtn.transform, new Vector2(0, y), new Vector2(380, 82));
            Yerlestir((RectTransform)menuBtn.transform, new Vector2(370, y), new Vector2(300, 82));
        }
        else
        {
            Yerlestir((RectTransform)hazirBtn.transform, new Vector2(-180, y), new Vector2(380, 82));
            Yerlestir((RectTransform)menuBtn.transform, new Vector2(190, y), new Vector2(300, 82));
        }
    }

    void GeriSayimiGuncelle()
    {
        var d = OyunDurumu.Instance;
        if (d == null) { buyukYazi.text = ""; return; }

        var asama = d.asama.Value;
        if (asama == OyunAsamasi.Oynaniyor && sonAsama == OyunAsamasi.GeriSayim)
        {
            baslaBitis = Time.time + 1.2f;
            buyukPunch = 1f;
        }
        sonAsama = asama;

        // Partide hangi tur başlıyor
        turYazi.text = OyunDurumu.Parti && asama == OyunAsamasi.GeriSayim
            ? Dil.T("tur_kisa", OyunDurumu.PartiTurNo, OyunDurumu.PartiTurSayisi) + "  •  " + Dil.T(OyunDurumu.ModAnahtari)
            : "";

        if (asama == OyunAsamasi.GeriSayim)
        {
            if (d.kalan.Value != sonKalan) { sonKalan = d.kalan.Value; buyukPunch = 1f; }
            buyukYazi.text = d.kalan.Value.ToString();
            buyukYazi.color = Renkler.Al((byte)Mathf.Clamp(d.kalan.Value, 1, 4));
        }
        else if (asama == OyunAsamasi.Oynaniyor && Time.time < baslaBitis)
        {
            buyukYazi.text = Dil.T("basla");
            buyukYazi.color = new Color(1f, 0.85f, 0.2f);
        }
        else
        {
            buyukYazi.text = "";
            sonKalan = -1;
        }

        // Her yeni sayıda büyükten normale "pat" diye otursun
        buyukPunch = Mathf.MoveTowards(buyukPunch, 0f, Time.unscaledDeltaTime * 2.5f);
        float s = 1f + buyukPunch * buyukPunch * 0.8f;
        buyukYazi.transform.localScale = Vector3.one * s;
        var c = buyukYazi.color;
        c.a = Mathf.Clamp01(1.2f - buyukPunch * 0.6f);
        buyukYazi.color = c;
    }

    // ------------------------------------------------------------------ logo seçimi
    void LogoPaneliKur()
    {
        var kok = Kutu("LogoPaneli", katman, new Color(0.02f, 0.03f, 0.08f, 0.85f));
        Doldur(kok.rectTransform);
        kok.raycastTarget = true; // dışına tıklayınca kapansın
        var disBtn = kok.gameObject.AddComponent<Button>();
        disBtn.transition = Selectable.Transition.None;
        disBtn.onClick.AddListener(LogoPaneliniKapat);
        logoPanel = kok.gameObject;

        var kutu = Kutu("Kutu", kok.transform, KartRengi);
        kutu.raycastTarget = true; // kutunun içine tıklamak paneli kapatmasın
        Yerlestir(kutu.rectTransform, Vector2.zero, new Vector2(820, 540));
        var kc = kutu.gameObject.AddComponent<Outline>();
        kc.effectColor = new Color(1, 1, 1, 0.18f);
        kc.effectDistance = new Vector2(4, -4);

        logoBaslik = Yazi(kutu.transform, "", 46, Color.white, new Vector2(0, 215), new Vector2(760, 64), true);

        float[] xs = { -255f, -85f, 85f, 255f };
        for (int i = 0; i < Logolar.SAYI; i++)
        {
            int no = i;
            var arka = Kutu("Secenek" + i, kutu.transform, new Color(0.20f, 0.24f, 0.42f));
            arka.raycastTarget = true;
            Yerlestir(arka.rectTransform, new Vector2(xs[i % 4], i < 4 ? 85f : -85f), new Vector2(150, 150));
            var cer = arka.gameObject.AddComponent<Outline>();
            cer.effectDistance = new Vector2(5, -5);
            var btn = arka.gameObject.AddComponent<Button>();
            btn.targetGraphic = arka;
            arka.gameObject.AddComponent<ButonEfekt>();
            btn.onClick.AddListener(() => LogoSec(no));

            var resim = Kutu("Resim", arka.transform, Color.white);
            Doldur(resim.rectTransform);
            resim.rectTransform.offsetMin = new Vector2(12, 12);
            resim.rectTransform.offsetMax = new Vector2(-12, -12);
            resim.sprite = Logolar.Al(i);
            resim.preserveAspect = true;
            resim.enabled = resim.sprite != null;
            logoSecenekleri.Add((arka, cer));
        }

        var tamam = Buton(kutu.transform, new Vector2(0, -222), new Vector2(260, 64), Yesil, out logoTamamYazi, 28);
        tamam.onClick.AddListener(LogoPaneliniKapat);

        logoPanel.SetActive(false);
    }

    void LogoPaneliniAc()
    {
        if (!OyunDurumu.Beklemede || BenimLobim() == null) return;
        ArayuzSesi.Cal(ArayuzSesi.Tur.Ac);
        logoPanel.SetActive(true);
        logoPanel.transform.localScale = Vector3.one * 0.9f;
    }

    void LogoPaneliniKapat()
    {
        if (!logoPanel.activeSelf) return;
        ArayuzSesi.Cal(ArayuzSesi.Tur.Kapa);
        logoPanel.SetActive(false);
    }

    void LogoSec(int i)
    {
        BenimLobim()?.LogoSecIstek(i);
        logoPanel.SetActive(false);
    }

    void LogoPaneliniGuncelle()
    {
        if (logoPanel == null || !logoPanel.activeSelf) return;
        if (!OyunDurumu.Beklemede) { logoPanel.SetActive(false); return; }

        logoPanel.transform.localScale = Vector3.Lerp(logoPanel.transform.localScale, Vector3.one,
                                                      1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        logoBaslik.text = Dil.T("logo_sec");
        logoTamamYazi.text = Dil.T("logo_tamam");

        var ben = BenimLobim();
        int secili = ben != null ? ben.logo.Value : -1;
        Color renk = ben != null ? Renkler.Al(ben.Renk) : Color.white;
        for (int i = 0; i < logoSecenekleri.Count; i++)
        {
            var (arka, cer) = logoSecenekleri[i];
            bool s = i == secili;
            arka.color = s ? renk : new Color(0.20f, 0.24f, 0.42f);
            cer.effectColor = s ? new Color(1f, 0.9f, 0.4f, 1f) : new Color(1, 1, 1, 0.08f);
        }
    }

    void Kopyala()
    {
        string kod = BaglantiMenusu.KatilmaKodu;
        string deger = !string.IsNullOrEmpty(kod) ? kod : (hostIp ??= BaglantiMenusu.YerelIpBul());
        GUIUtility.systemCopyBuffer = deger;
        kopyalandiBitis = Time.time + 1.5f;
    }

    static OyuncuLobi BenimLobim()
    {
        foreach (var o in OyuncuLobi.Hepsi) if (o.IsOwner) return o;
        return null;
    }

    // ------------------------------------------------------------------ süsler
    void BaslikDalgasi()
    {
        baslik.ForceMeshUpdate();
        var bilgi = baslik.textInfo;
        for (int i = 0; i < bilgi.characterCount; i++)
        {
            var h = bilgi.characterInfo[i];
            if (!h.isVisible) continue;
            var v = bilgi.meshInfo[h.materialReferenceIndex].vertices;
            float y = Mathf.Sin(Time.unscaledTime * 3f + i * 0.6f) * 12f;
            for (int k = 0; k < 4; k++) v[h.vertexIndex + k].y += y;
        }
        for (int m = 0; m < bilgi.meshInfo.Length; m++)
        {
            bilgi.meshInfo[m].mesh.vertices = bilgi.meshInfo[m].vertices;
            baslik.UpdateGeometry(bilgi.meshInfo[m].mesh, m);
        }
    }

    void KartYagmuruKur()
    {
        var go = new GameObject("KartYagmuru", typeof(RectTransform));
        go.transform.SetParent(katman, false);
        yagmur = (RectTransform)go.transform;
        Doldur(yagmur);
        for (int i = 0; i < 20; i++)
        {
            var kart = Kutu("Kart", yagmur, Color.white);
            var rt = kart.rectTransform;
            rt.sizeDelta = new Vector2(40, 56);
            float olcek = Random.Range(0.6f, 1.2f);
            rt.localScale = Vector3.one * olcek;
            rt.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));
            rt.localEulerAngles = new Vector3(0, 0, Random.Range(0f, 360f));
            var c = Renkler.Al((byte)Random.Range(1, 6));
            c.a = 0.18f;
            kart.color = c;
            dusenler.Add((rt, Random.Range(60f, 160f) * olcek, Random.Range(-60f, 60f)));
        }
    }

    void KartYagmuruGuncelle()
    {
        float dt = Time.unscaledDeltaTime;
        foreach (var (rt, hiz, donus) in dusenler)
        {
            var p = rt.anchoredPosition;
            p.y -= hiz * dt;
            if (p.y < -620f) p = new Vector2(Random.Range(-960f, 960f), 620f);
            rt.anchoredPosition = p;
            rt.Rotate(0, 0, donus * dt);
        }
    }

    static string RenkliBaslik(string kelime)
    {
        string[] renkler = { "E64549", "3380F2", "40CC59", "F7CC26" };
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < kelime.Length; i++) sb.Append($"<color=#{renkler[i % 4]}>{kelime[i]}</color>");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ yardımcılar
    static Image Kutu(string ad, Transform ebeveyn, Color renk)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(ebeveyn, false);
        var img = go.GetComponent<Image>();
        img.color = renk;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text Yazi(Transform ebeveyn, string metin, float boyut, Color renk, Vector2 konum, Vector2 alan, bool kalin)
    {
        var go = new GameObject("Yazi", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(ebeveyn, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = metin;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        if (kalin) t.fontStyle = FontStyles.Bold;
        Yerlestir(t.rectTransform, konum, alan);
        return t;
    }

    static Button Buton(Transform ebeveyn, Vector2 konum, Vector2 boyut, Color renk, out TMP_Text yazi, float yaziBoyutu)
    {
        var img = Kutu("Buton", ebeveyn, renk);
        img.raycastTarget = true;
        Yerlestir(img.rectTransform, konum, boyut);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        img.gameObject.AddComponent<ButonEfekt>(); // büyüme + tık sesi
        yazi = Yazi(img.transform, "", yaziBoyutu, Color.white, Vector2.zero, boyut, true);
        Doldur(yazi.rectTransform);
        return btn;
    }

    static void Yerlestir(RectTransform rt, Vector2 konum, Vector2 boyut)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
    }

    static void Doldur(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
