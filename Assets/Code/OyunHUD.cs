// ============================================================================
// DECKORATE · OyunHUD.cs
// Mekanik: Oyun içi arayüz: renk renk boyama skor çubuğu, kart sayıları, aksiyon tuşları, süre, maç
//          sonu ve parti tabloları.
// Neden:   Sahneye elle bir şey koymadan kodla kurulur; kim önde, ne yapabilirim sorularını hep
//          ekranda cevaplamak için.
// ============================================================================

using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Oyun içi arayüz (HUD). Sahneye bir şey eklemene gerek yok: OyunDurumu kendisi oluşturur.
//  Üstte : boyama skor çubuğu (kim ne kadar boyadı, renk renk)
//  Sol alt: kart sayıların (renkli kart + altın kart) ve tuşları
//  Sağ alt: aksiyon tuşları ([F] İT, [G] TUT / FIRLAT) ve durumun
//  Sağ üst: [ESC] Duraklat ipucu
public class OyunHUD : MonoBehaviour
{
    static readonly Color PanelRengi = new Color(0.06f, 0.08f, 0.18f, 0.85f);
    static readonly Color SoluYazi = new Color(0.65f, 0.70f, 0.85f);

    CanvasGroup grup, duraklatGrup, bitisGrup;
    GameObject kartPaneliGo;
    TMP_Text sureYazi;

    // Maç sonu ekranı
    Transform bitisKatmani;
    TMP_Text bBaslik, bKazanan, bAlt, bSatirlar, bButonYazi, bSonraki;
    GameObject bButonGo;
    float bitisGirisi;
    Transform oyunKatmani, duraklatKatmani;

    // Tutma süresi çubuğu
    RectTransform tutmaKutu, tutmaDolgu;
    Image tutmaDolguImg;

    // Durdurma oylaması bandı
    RectTransform oylamaBant;
    TMP_Text oylamaYazi;

    // Duraklatma ekranı
    TMP_Text dBaslik, dAltBaslik, dBosAlan, dDevamYazi, dCikisYazi, dBenimOy;
    Image dDevamCip, dCikisCip;
    readonly List<(GameObject satir, Image kare, TMP_Text isim, RectTransform dolgu, Image dolguImg, TMP_Text yuzde, TMP_Text oy)> dSatirlar
        = new List<(GameObject, Image, TMP_Text, RectTransform, Image, TMP_Text, TMP_Text)>();
    RectTransform skorKutu;
    readonly List<(Image dolgu, TMP_Text yazi, byte renk)> dilimler = new List<(Image, TMP_Text, byte)>();
    readonly Dictionary<byte, float> yumusakPay = new Dictionary<byte, float>();

    Image kartKart, altinKart;
    TMP_Text kartSayi, altinSayi, kartTus, altinTus;
    RectTransform kartRt, altinRt;
    int sonKart = -1, sonAltin = -1;
    float kartPunch, altinPunch;

    // Aksiyon kareleri: [F] İT, [G] TUT/FIRLAT, [Shift] ATIL, [Q] KALKAN, [C] ŞOK
    class AksiyonCipi
    {
        public RectTransform rt;
        public Image arka, tusKutu, bekleme, ikon, golge;
        public RectTransform beklemeRt;
        public TMP_Text tus, etiket;
        public Outline cerceve;
        public float punch;
        public bool sonHazir = true;
        public string sonIkon;
    }
    AksiyonCipi itCip, tutCip, atilCip, kalkanCip, sokCip;
    static Sprite beyazSprite;
    static readonly Dictionary<string, Sprite> ikonlar = new Dictionary<string, Sprite>();

    static readonly Color AtilRengi = new Color(0.20f, 0.70f, 0.86f);   // camgöbeği
    static readonly Color KalkanRengi = new Color(0.25f, 0.66f, 0.42f); // yeşil
    static readonly Color SokRengi = new Color(0.86f, 0.27f, 0.36f);    // kırmızı
    TMP_Text durumYazi, escYazi;

    static readonly Color ItRengi = new Color(0.96f, 0.50f, 0.16f);   // turuncu
    static readonly Color TutRengi = new Color(0.42f, 0.36f, 0.92f);  // mor
    static readonly Color FirlatRengi = new Color(1f, 0.78f, 0.15f);  // sarı
    static readonly Color PasifRengi = new Color(0.25f, 0.27f, 0.36f);

    OyuncuKartlar benimKartlar;
    OyuncuEtkilesim benimEtkilesim;
    OyuncuHareket benimHareket;
    OyuncuLobi benimLobi;

    // ------------------------------------------------------------------ kurulum
    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var olcek = gameObject.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920, 1080);
        olcek.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>(); // lobi butonları tıklanabilsin
        // İki katman: oyun sırasındaki HUD ve duraklatma ekranı (ayrı ayrı görünüp kaybolurlar)
        oyunKatmani = Katman("OyunKatmani", out grup);
        duraklatKatmani = Katman("DuraklatKatmani", out duraklatGrup);
        duraklatGrup.alpha = 0f;

        SkorCubuguKur();
        KartPaneliKur();
        AksiyonPaneliKur();

        escYazi = Yazi(oyunKatmani, "", 24, TextAlignmentOptions.TopRight, SoluYazi);
        Sabitle(escYazi.rectTransform, new Vector2(1, 1), new Vector2(-30, -24), new Vector2(400, 40));

        durumYazi = Yazi(oyunKatmani, "", 64, TextAlignmentOptions.Center, Color.white);
        durumYazi.fontStyle = FontStyles.Bold;
        Sabitle(durumYazi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 100));
        durumYazi.outlineWidth = 0.2f;
        durumYazi.outlineColor = new Color32(0, 0, 0, 200);

        TutmaCubuguKur();
        OylamaBandiKur();
        DuraklatmaEkraniKur();

        // Maç süresi (skor çubuğunun altında)
        sureYazi = Yazi(oyunKatmani, "", 34, TextAlignmentOptions.Center, Color.white);
        sureYazi.fontStyle = FontStyles.Bold;
        sureYazi.outlineWidth = 0.2f;
        sureYazi.outlineColor = new Color32(0, 0, 0, 180);
        Sabitle(sureYazi.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(800, 44));

        BitisEkraniKur();

        // Blok Savaşı arayüzü ve girdisi
        gameObject.AddComponent<BlokHUD>();
        gameObject.AddComponent<BlokKontrol>();

        // Bekleme odası + geri sayım ekranı (aynı canvas'ta, en üstte)
        gameObject.AddComponent<LobiEkrani>();
    }

    Transform Katman(string ad, out CanvasGroup katmanGrubu)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        Doldur((RectTransform)go.transform);
        katmanGrubu = go.GetComponent<CanvasGroup>();
        katmanGrubu.interactable = false;
        katmanGrubu.blocksRaycasts = false;
        return go.transform;
    }

    void SkorCubuguKur()
    {
        var arka = Kutu("SkorArka", oyunKatmani, PanelRengi);
        Sabitle(arka.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(920, 64));

        var ic = Kutu("SkorIc", arka.transform, new Color(0.85f, 0.87f, 0.92f, 0.25f));
        skorKutu = ic.rectTransform;
        skorKutu.anchorMin = Vector2.zero;
        skorKutu.anchorMax = Vector2.one;
        skorKutu.offsetMin = new Vector2(8, 8);
        skorKutu.offsetMax = new Vector2(-8, -8);
    }

    void KartPaneliKur()
    {
        var panel = Kutu("KartPaneli", oyunKatmani, PanelRengi);
        kartPaneliGo = panel.gameObject;
        Sabitle(panel.rectTransform, new Vector2(0, 0), new Vector2(30, 30), new Vector2(330, 190));

        (kartKart, kartSayi, kartTus, kartRt) = KartKutusu(panel.transform, new Vector2(-80, 12), Color.white);
        (altinKart, altinSayi, altinTus, altinRt) = KartKutusu(panel.transform, new Vector2(80, 12), Renkler.Al(Renkler.ALTIN));
    }

    (Image, TMP_Text, TMP_Text, RectTransform) KartKutusu(Transform ebeveyn, Vector2 konum, Color renk)
    {
        var kart = Kutu("Kart", ebeveyn, renk);
        var rt = kart.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(110, 140);
        var cerceve = kart.gameObject.AddComponent<Outline>();
        cerceve.effectColor = new Color(1, 1, 1, 0.9f);
        cerceve.effectDistance = new Vector2(4, -4);

        var sayi = Yazi(kart.transform, "0", 64, TextAlignmentOptions.Center, Color.white);
        sayi.fontStyle = FontStyles.Bold;
        sayi.outlineWidth = 0.25f;
        sayi.outlineColor = new Color32(0, 0, 0, 160);
        Doldur(sayi.rectTransform);

        var tus = Yazi(ebeveyn, "", 22, TextAlignmentOptions.Center, SoluYazi);
        Sabitle(tus.rectTransform, new Vector2(0.5f, 0.5f), konum + new Vector2(0, -88), new Vector2(160, 30));
        return (kart, sayi, tus, rt);
    }

    void AksiyonPaneliKur()
    {
        // Sağ altta yan yana 5 kare (soldan sağa)
        const float ARA = 134f;
        sokCip    = Cip(new Vector2(-24, 24), "C", "aksiyon_sok");
        kalkanCip = Cip(new Vector2(-24 - ARA, 24), "Q", "aksiyon_kalkan");
        atilCip   = Cip(new Vector2(-24 - ARA * 2, 24), "SHIFT", "aksiyon_atil");
        tutCip    = Cip(new Vector2(-24 - ARA * 3, 24), "G", "aksiyon_tut");
        itCip     = Cip(new Vector2(-24 - ARA * 4, 24), "F", "aksiyon_it");
    }

    static Sprite Ikon(string ad)
    {
        if (ikonlar.TryGetValue(ad, out var s) && s != null) return s;
        var doku = Resources.Load<Texture2D>("Ikonlar/" + ad);
        s = doku != null ? Sprite.Create(doku, new Rect(0, 0, doku.width, doku.height), new Vector2(0.5f, 0.5f), 100f) : null;
        if (doku == null) Debug.LogWarning($"[DECKORATE] Simge bulunamadı: Resources/Ikonlar/{ad}.png");
        ikonlar[ad] = s;
        return s;
    }

    AksiyonCipi Cip(Vector2 konum, string tus, string ikon)
    {
        if (beyazSprite == null)
            beyazSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

        var c = new AksiyonCipi();
        c.arka = Kutu("Cip" + tus, oyunKatmani, ItRengi);
        c.rt = c.arka.rectTransform;
        Sabitle(c.rt, new Vector2(1, 0), konum, new Vector2(122, 132));
        c.cerceve = c.arka.gameObject.AddComponent<Outline>();
        c.cerceve.effectColor = new Color(1, 1, 1, 0.9f);
        c.cerceve.effectDistance = new Vector2(3, -3);

        // Büyük simge (yazıya gerek kalmadan ne olduğu anlaşılsın)
        c.ikon = Kutu("Ikon", c.rt, Color.white);
        var irt = c.ikon.rectTransform;
        irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
        irt.anchoredPosition = new Vector2(0, 12);
        irt.sizeDelta = new Vector2(82, 82);
        c.ikon.preserveAspect = true;
        c.ikon.sprite = Ikon(ikon);
        c.sonIkon = ikon;

        // Bekleme gölgesi: saat gibi dönerek açılır
        c.golge = Kutu("Golge", c.rt, new Color(0.02f, 0.03f, 0.08f, 0.62f));
        Doldur(c.golge.rectTransform);
        c.golge.sprite = beyazSprite;
        c.golge.type = Image.Type.Filled;
        c.golge.fillMethod = Image.FillMethod.Radial360;
        c.golge.fillOrigin = (int)Image.Origin360.Top;
        c.golge.fillClockwise = false;
        c.golge.fillAmount = 0f;

        // Süre çubuğu (tutarken kalan süre): karenin altında ince şerit
        c.bekleme = Kutu("Bekleme", c.rt, new Color(1, 1, 1, 0.9f));
        c.beklemeRt = c.bekleme.rectTransform;
        c.beklemeRt.anchorMin = new Vector2(0, 0);
        c.beklemeRt.anchorMax = new Vector2(1, 0);
        c.beklemeRt.pivot = new Vector2(0, 0);
        c.beklemeRt.sizeDelta = new Vector2(0, 7);
        c.beklemeRt.anchoredPosition = Vector2.zero;

        // Sol üstte tuş rozeti (klavye tuşu gibi)
        c.tusKutu = Kutu("Tus", c.rt, Color.white);
        var tk = c.tusKutu.rectTransform;
        tk.anchorMin = tk.anchorMax = tk.pivot = new Vector2(0, 1);
        tk.anchoredPosition = new Vector2(-10, 10);
        bool uzun = tus.Length > 1;
        tk.sizeDelta = uzun ? new Vector2(70, 34) : new Vector2(40, 40);
        var tc = c.tusKutu.gameObject.AddComponent<Outline>();
        tc.effectColor = new Color(0.1f, 0.12f, 0.2f, 1f);
        tc.effectDistance = new Vector2(2, -2);
        c.tus = Yazi(c.tusKutu.transform, tus, uzun ? 18 : 28, TextAlignmentOptions.Center, new Color(0.1f, 0.12f, 0.2f));
        c.tus.fontStyle = FontStyles.Bold;
        Doldur(c.tus.rectTransform);

        // Altta küçük ad
        c.etiket = Yazi(c.rt, "", 19, TextAlignmentOptions.Bottom, Color.white);
        c.etiket.fontStyle = FontStyles.Bold;
        c.etiket.outlineWidth = 0.2f;
        c.etiket.outlineColor = new Color32(0, 0, 0, 160);
        var ert = c.etiket.rectTransform;
        ert.anchorMin = new Vector2(0, 0); ert.anchorMax = new Vector2(1, 0);
        ert.pivot = new Vector2(0.5f, 0);
        ert.anchoredPosition = new Vector2(0, 9);
        ert.sizeDelta = new Vector2(0, 26);
        return c;
    }

    // Karenin rengi, simgesi, adı, bekleme gölgesi ve "hazır oldu" zıplaması
    // hazirOran: 1 = hazır, 0 = yeni kullanıldı. cubuk: alttaki şerit (1 = gizli)
    void CipGuncelle(AksiyonCipi c, Color renk, string etiket, float hazirOran, bool hazir, float cubuk = 1f, string ikon = null)
    {
        c.arka.color = hazir ? renk : Color.Lerp(PasifRengi, renk, 0.35f);
        c.etiket.text = etiket;
        if (ikon != null && ikon != c.sonIkon) { c.ikon.sprite = Ikon(ikon); c.sonIkon = ikon; }
        c.ikon.color = hazir ? Color.white : new Color(1, 1, 1, 0.55f);
        c.golge.fillAmount = hazir ? 0f : 1f - Mathf.Clamp01(hazirOran);
        c.beklemeRt.anchorMax = new Vector2(Mathf.Clamp01(cubuk), 0);
        c.bekleme.enabled = cubuk < 0.999f;
        c.tusKutu.color = hazir ? Color.white : new Color(1, 1, 1, 0.5f);
        c.cerceve.effectColor = hazir ? new Color(1, 1, 1, 0.9f) : new Color(1, 1, 1, 0.25f);

        if (hazir && !c.sonHazir) c.punch = 1f; // yeniden hazır olunca "pıt"
        c.sonHazir = hazir;
        c.punch = Mathf.MoveTowards(c.punch, 0f, Time.unscaledDeltaTime * 4f);
        c.rt.localScale = Vector3.one * (1f + Mathf.Sin(c.punch * Mathf.PI) * 0.15f);
    }

    // ------------------------------------------------------------------ her kare
    void Update()
    {
        bool goster = OyunDurumu.Oynaniyor || OyunDurumu.GeriSayimda;
        grup.alpha = Mathf.MoveTowards(grup.alpha, goster ? 1f : 0f, Time.unscaledDeltaTime * 4f);

        bool durdu = OyunDurumu.Durdu;
        duraklatGrup.alpha = Mathf.MoveTowards(duraklatGrup.alpha, durdu ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        // Duraklatma kutusu açılırken hafifçe büyüsün
        duraklatKatmani.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, duraklatGrup.alpha);

        BenimOyuncumuBul();

        // Maç sonu ekranı
        bool bitti = OyunDurumu.Bitti;
        if (bitti && bitisGrup.alpha <= 0f) bitisGirisi = Time.unscaledTime;
        bitisGrup.alpha = Mathf.MoveTowards(bitisGrup.alpha, bitti ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        bitisGrup.blocksRaycasts = bitti;
        bitisGrup.interactable = bitti;
        if (bitisGrup.alpha > 0f) BitisEkraniniGuncelle();

        if (grup.alpha > 0f)
        {
            // Blok modunda arena kartları ve İT/TUT yok
            bool blok = OyunDurumu.BlokModu;
            kartPaneliGo.SetActive(!blok);
            foreach (var c in new[] { itCip, tutCip, atilCip, kalkanCip, sokCip }) c.rt.gameObject.SetActive(!blok);
            SureyiGuncelle();

            SkoruGuncelle();
            KartlariGuncelle();
            AksiyonlariGuncelle();
            TutmaCubugunuGuncelle();
            OylamaBandiniGuncelle();
            escYazi.text = Dil.T("hud_duraklat");
        }

        if (duraklatGrup.alpha > 0f) DuraklatmaEkraniniGuncelle();
    }

    // ------------------------------------------------------------------ maç süresi
    void SureyiGuncelle()
    {
        var d = OyunDurumu.Instance;
        if (d == null || !(OyunDurumu.Oynaniyor || OyunDurumu.Durdu)) { sureYazi.text = ""; return; }

        int saniye = Mathf.CeilToInt(d.kalanSure.Value);
        string metin = $"{saniye / 60:00}:{saniye % 60:00}";
        bool son10 = saniye <= 10;
        sureYazi.text = OyunDurumu.Parti
            ? $"<color=#ffd84d>{Dil.T("tur_kisa", OyunDurumu.PartiTurNo, OyunDurumu.PartiTurSayisi)}</color>    {Dil.T("sure", metin)}"
            : Dil.T("sure", metin);
        sureYazi.color = son10 ? new Color(1f, 0.35f, 0.3f) : Color.white;
        // Son 10 saniyede nabız gibi atsın
        sureYazi.transform.localScale = Vector3.one * (son10 ? 1f + Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.15f : 1f);
    }

    // ------------------------------------------------------------------ maç sonu
    void BitisEkraniKur()
    {
        bitisKatmani = Katman("BitisKatmani", out bitisGrup);
        bitisGrup.alpha = 0f;

        var karartma = Kutu("Karartma", bitisKatmani, new Color(0.03f, 0.04f, 0.10f, 0.9f));
        Doldur(karartma.rectTransform);
        karartma.raycastTarget = true; // arkadaki şeylere tıklanmasın

        bBaslik = Yazi(bitisKatmani, "", 40, TextAlignmentOptions.Center, SoluYazi);
        Sabitle(bBaslik.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1200, 60));

        bKazanan = Yazi(bitisKatmani, "", 120, TextAlignmentOptions.Center, Color.white);
        bKazanan.fontStyle = FontStyles.Bold;
        bKazanan.outlineWidth = 0.15f;
        bKazanan.outlineColor = new Color32(0, 0, 0, 200);
        Sabitle(bKazanan.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 210), new Vector2(1800, 170));

        bAlt = Yazi(bitisKatmani, "", 40, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.3f));
        bAlt.fontStyle = FontStyles.Bold;
        Sabitle(bAlt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(1200, 60));

        bSatirlar = Yazi(bitisKatmani, "", 38, TextAlignmentOptions.Top, Color.white);
        Sabitle(bSatirlar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1100, 260));

        // Partide tur arasında: "SONRAKİ TUR: BLOK PUAN • 7"
        bSonraki = Yazi(bitisKatmani, "", 40, TextAlignmentOptions.Center, new Color(0.55f, 0.85f, 1f));
        bSonraki.fontStyle = FontStyles.Bold;
        Sabitle(bSonraki.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -300), new Vector2(1400, 90));

        // Menüye dön butonu (tıklanabilir)
        var btnImg = Kutu("MenuButon", bitisKatmani, new Color(0.20f, 0.45f, 0.90f));
        btnImg.raycastTarget = true;
        bButonGo = btnImg.gameObject;
        Sabitle(btnImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -300), new Vector2(420, 90));
        var btn = btnImg.gameObject.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        btnImg.gameObject.AddComponent<ButonEfekt>();
        btn.onClick.AddListener(() => OyunYonetici.Instance?.MenuyeDon());
        bButonYazi = Yazi(btnImg.transform, "", 36, TextAlignmentOptions.Center, Color.white);
        bButonYazi.fontStyle = FontStyles.Bold;
        Doldur(bButonYazi.rectTransform);
    }

    // Bir rengin adı: 2v2'de takım adı, herkes tekte o renkteki oyuncunun ismi
    static string RenkAdi(byte r)
    {
        if (OyunDurumu.TakimModu) return Dil.T(r == 1 ? "takim_kirmizi" : "takim_mavi");
        foreach (var o in OyuncuLobi.Hepsi) if (o.Renk == r) return o.Ad;
        return Renkler.Isim(r);
    }

    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    void BitisEkraniniGuncelle()
    {
        bool parti = OyunDurumu.Parti;
        bool partiSonu = parti && OyunDurumu.PartiSonTur;

        // Kazanan yazısı ekrana "pat" diye otursun, sonra hafifçe nefes alsın
        float t = Mathf.Clamp01((Time.unscaledTime - bitisGirisi) / 0.6f);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float giris = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        bKazanan.transform.localScale = Vector3.one * (giris * (1f + Mathf.Sin(Time.unscaledTime * 2.5f) * 0.03f));

        // Butonu sadece maç tamamen bitince göster; partide tur arasında sıradaki tur yazısı
        bButonGo.SetActive(!parti || partiSonu);
        bButonYazi.text = Dil.T("menuye_don_btn");
        bSonraki.gameObject.SetActive(parti && !partiSonu);

        if (partiSonu) { PartiSonuEkrani(); return; }

        var grid = BoyaGrid.Instance;
        int toplam = grid != null ? grid.ToplamKaro : 1;

        // Renk (oyuncu ya da takım) başına skor
        var renkler = new List<byte>();
        foreach (var o in OyuncuLobi.Hepsi) if (!renkler.Contains(o.Renk)) renkler.Add(o.Renk);
        renkler.Sort((a, b) => OyunDurumu.Skor(b).CompareTo(OyunDurumu.Skor(a)));

        int bir = renkler.Count > 0 ? OyunDurumu.Skor(renkler[0]) : 0;
        int iki = renkler.Count > 1 ? OyunDurumu.Skor(renkler[1]) : -1;
        bool berabere = renkler.Count > 1 && bir == iki;

        bBaslik.text = parti
            ? Dil.T("tur_bitti", OyunDurumu.PartiTurNo, OyunDurumu.PartiTurSayisi, Dil.T(OyunDurumu.ModAnahtari))
            : Dil.T("mac_bitti");

        if (berabere || renkler.Count == 0)
        {
            bKazanan.text = Dil.T("berabere");
            bKazanan.color = Color.white;
        }
        else
        {
            bKazanan.text = Dil.T("kazandi", Dil.BuyukHarf(RenkAdi(renkler[0])));
            bKazanan.color = Renkler.Al(renkler[0]);
        }

        if (parti)
        {
            // Bu turdaki yerim + parti puan tablosu
            bAlt.text = benimLobi != null && benimLobi.sonTurSira.Value > 0
                ? Dil.T("tur_siran", benimLobi.sonTurSira.Value, benimLobi.sonTurPuani.Value) : "";
            bSatirlar.text = PartiTablosu(true);

            int sonraki = OyunDurumu.SonrakiMod;
            var d = OyunDurumu.Instance;
            bSonraki.text = sonraki >= 0 && d != null
                ? Dil.T("sonraki_tur", Dil.T(OyunDurumu.ModAnahtariOf((OyunModu)sonraki)), Mathf.Max(0, d.kalan.Value))
                : "";
            bSonraki.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.03f);
            return;
        }

        bool benKazandim = !berabere && benimLobi != null && renkler.Count > 0 && benimLobi.Renk == renkler[0];
        bAlt.text = berabere ? "" : Dil.T(benKazandim ? "kazandin" : "kaybettin");

        var sb = new System.Text.StringBuilder();
        foreach (var r in renkler)
        {
            int n = grid != null ? grid.Say(r) : 0;
            string ad = RenkAdi(r);
            if (OyunDurumu.PuanModu)
                sb.Append($"<color=#{Hex(Renkler.Al(r))}>■  <b>{ad}</b></color>    <b>{Dil.T("puan", OyuncuKartlar.RenkPuani(r))}</b>\n");
            else
                sb.Append($"<color=#{Hex(Renkler.Al(r))}>■  <b>{ad}</b></color>    <b>{Dil.Yuzde(n * 100 / toplam)}</b>   <color=#889>{Dil.T("karo", n)}</color>\n");
        }
        bSatirlar.text = sb.ToString();
    }

    // Partinin sonu: şampiyon + son sıralama
    void PartiSonuEkrani()
    {
        var liste = PartiSiralamasi();
        bBaslik.text = Dil.T("parti_bitti");

        bool berabere = liste.Count > 1 && liste[0].partiPuani.Value == liste[1].partiPuani.Value;
        if (liste.Count == 0 || berabere)
        {
            bKazanan.text = Dil.T("berabere");
            bKazanan.color = Color.white;
        }
        else
        {
            bKazanan.text = Dil.T("sampiyon", Dil.BuyukHarf(liste[0].Ad));
            bKazanan.color = Color.Lerp(Renkler.Al(Renkler.OyuncuRengi(liste[0].OwnerClientId)), new Color(1f, 0.85f, 0.2f),
                                        0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));
        }

        int benimSiram = 0;
        for (int i = 0; i < liste.Count; i++)
            if (liste[i].IsOwner) { benimSiram = Sira(liste, i); break; }
        bAlt.text = benimSiram == 1 ? Dil.T("sampiyon_sensin")
                  : benimSiram > 0 ? Dil.T("parti_siran", benimSiram) : "";

        bSatirlar.text = PartiTablosu(false);
    }

    // Parti puanına göre sıralı oyuncular
    static List<OyuncuLobi> PartiSiralamasi()
    {
        var liste = new List<OyuncuLobi>(OyuncuLobi.Hepsi);
        liste.Sort((a, b) => b.partiPuani.Value != a.partiPuani.Value
            ? b.partiPuani.Value.CompareTo(a.partiPuani.Value)
            : a.OwnerClientId.CompareTo(b.OwnerClientId));
        return liste;
    }

    // Eşit puanlılar aynı sırayı paylaşır (1, 1, 3, 4)
    static int Sira(List<OyuncuLobi> liste, int i)
    {
        while (i > 0 && liste[i - 1].partiPuani.Value == liste[i].partiPuani.Value) i--;
        return i + 1;
    }

    // "1.  ■ Ali     24 PUAN  (+10)" satırları
    static string PartiTablosu(bool turKazanciniGoster)
    {
        var liste = PartiSiralamasi();
        string[] madalya = { "#ffd84d", "#d8dde8", "#e0a060", "#8890a8" };
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < liste.Count; i++)
        {
            var o = liste[i];
            int sira = Sira(liste, i);
            // Partide herkesin kendi rengi (takım turunda bile tabloda kişi rengi görünsün)
            string hex = Hex(Renkler.Al(Renkler.OyuncuRengi(o.OwnerClientId)));
            string sen = o.IsOwner ? $" <size=70%><color=#ffe066>{Dil.T("sen_etiket")}</color></size>" : "";
            string kazanc = turKazanciniGoster && o.sonTurPuani.Value > 0
                ? $"  <color=#6bff8a>+{o.sonTurPuani.Value}</color>" : "";
            sb.Append($"<color={madalya[Mathf.Min(sira, 4) - 1]}><b>{sira}.</b></color>  " +
                      $"<color=#{hex}>■  <b>{o.Ad}</b></color>{sen}" +
                      $"<pos=68%><b>{Dil.T("puan", o.partiPuani.Value)}</b>{kazanc}\n");
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ tutma süresi
    void TutmaCubuguKur()
    {
        var arka = Kutu("TutmaCubugu", oyunKatmani, new Color(0f, 0f, 0f, 0.6f));
        tutmaKutu = arka.rectTransform;
        Sabitle(tutmaKutu, new Vector2(0.5f, 0.5f), new Vector2(0, 105), new Vector2(460, 22));
        var cerceve = arka.gameObject.AddComponent<Outline>();
        cerceve.effectColor = new Color(1, 1, 1, 0.8f);
        cerceve.effectDistance = new Vector2(2, -2);

        tutmaDolguImg = Kutu("Dolgu", tutmaKutu, Color.yellow);
        tutmaDolgu = tutmaDolguImg.rectTransform;
        Doldur(tutmaDolgu);
    }

    void TutmaCubugunuGuncelle()
    {
        bool tutuluyor = benimEtkilesim != null && benimEtkilesim.Tutuluyor;
        bool tutuyor = benimEtkilesim != null && benimEtkilesim.TutuyorMu;
        bool goster = tutuluyor || tutuyor;
        tutmaKutu.gameObject.SetActive(goster);
        if (!goster) return;

        // Kalan süre: tutan için "fırlatmak için acele et", tutulan için "kurtulmana az kaldı"
        float oran = benimEtkilesim.TutmaKalanOrani;
        tutmaDolgu.anchorMax = new Vector2(oran, 1f);
        tutmaDolguImg.color = Color.Lerp(new Color(1f, 0.3f, 0.25f), new Color(1f, 0.85f, 0.2f), oran);

        if (tutuyor) durumYazi.text = $"<color=#ffd84d>{Dil.T("firlat")}</color>";
    }

    // ------------------------------------------------------------------ durdurma oylaması bandı
    void OylamaBandiKur()
    {
        var bant = Kutu("OylamaBandi", oyunKatmani, new Color(0.06f, 0.08f, 0.18f, 0.92f));
        oylamaBant = bant.rectTransform;
        Sabitle(oylamaBant, new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(900, 50)); // süre yazısının altında
        oylamaYazi = Yazi(oylamaBant, "", 26, TextAlignmentOptions.Center, Color.white);
        Doldur(oylamaYazi.rectTransform);
    }

    void OylamaBandiniGuncelle()
    {
        int oy = 0;
        foreach (var o in OyuncuLobi.Hepsi) if (o.durdur.Value) oy++;
        bool goster = OyunDurumu.Oynaniyor && oy > 0;
        oylamaBant.gameObject.SetActive(goster);
        if (goster) oylamaYazi.text = Dil.T("durdurma_oylamasi", oy, OyuncuLobi.Hepsi.Count);
    }

    // ------------------------------------------------------------------ duraklatma ekranı
    void DuraklatmaEkraniKur()
    {
        var karartma = Kutu("Karartma", duraklatKatmani, new Color(0.03f, 0.04f, 0.10f, 0.88f));
        Doldur(karartma.rectTransform);

        var kutu = Kutu("DuraklatKutu", duraklatKatmani, new Color(0.11f, 0.14f, 0.28f, 1f));
        Sabitle(kutu.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 760));
        var cerceve = kutu.gameObject.AddComponent<Outline>();
        cerceve.effectColor = new Color(0.35f, 0.45f, 0.8f, 0.8f);
        cerceve.effectDistance = new Vector2(3, -3);
        var k = kutu.transform;

        dBaslik = Yazi(k, "", 68, TextAlignmentOptions.Center, Color.white);
        dBaslik.fontStyle = FontStyles.Bold;
        Sabitle(dBaslik.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1000, 90));

        dAltBaslik = Yazi(k, "", 28, TextAlignmentOptions.Center, SoluYazi);
        Sabitle(dAltBaslik.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1000, 40));

        for (int i = 0; i < 4; i++)
        {
            float y = 150 - i * 85;
            var satir = Kutu("Satir" + i, k, new Color(0.16f, 0.20f, 0.38f, 1f));
            Sabitle(satir.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(980, 70));
            var st = satir.transform;

            var kare = Kutu("Kare", st, Color.white);
            Sabitle(kare.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-445, 0), new Vector2(36, 36));

            var isim = Yazi(st, "", 30, TextAlignmentOptions.MidlineLeft, Color.white);
            isim.fontStyle = FontStyles.Bold;
            Sabitle(isim.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-260, 0), new Vector2(300, 60));

            var barArka = Kutu("BarArka", st, new Color(0.05f, 0.06f, 0.14f, 1f));
            Sabitle(barArka.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(60, 0), new Vector2(320, 28));
            var dolgu = Kutu("BarDolgu", barArka.transform, Color.white);
            Doldur(dolgu.rectTransform);

            var yuzde = Yazi(st, "", 32, TextAlignmentOptions.Center, Color.white);
            yuzde.fontStyle = FontStyles.Bold;
            Sabitle(yuzde.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(285, 0), new Vector2(120, 60));

            var oy = Yazi(st, "", 24, TextAlignmentOptions.Center, Color.white);
            oy.fontStyle = FontStyles.Bold;
            Sabitle(oy.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(420, 0), new Vector2(130, 44));

            dSatirlar.Add((satir.gameObject, kare, isim, dolgu.rectTransform, dolgu, yuzde, oy));
        }

        dBosAlan = Yazi(k, "", 26, TextAlignmentOptions.Center, SoluYazi);
        Sabitle(dBosAlan.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(1000, 40));

        (dDevamCip, dDevamYazi) = DuraklatCipi(k, new Vector2(-230, -280));
        (dCikisCip, dCikisYazi) = DuraklatCipi(k, new Vector2(230, -280));

        dBenimOy = Yazi(k, "", 24, TextAlignmentOptions.Center, SoluYazi);
        Sabitle(dBenimOy.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -345), new Vector2(1000, 36));
    }

    (Image, TMP_Text) DuraklatCipi(Transform ebeveyn, Vector2 konum)
    {
        var cip = Kutu("Cip", ebeveyn, PanelRengi);
        Sabitle(cip.rectTransform, new Vector2(0.5f, 0.5f), konum, new Vector2(420, 76));
        var yazi = Yazi(cip.transform, "", 30, TextAlignmentOptions.Center, Color.white);
        yazi.fontStyle = FontStyles.Bold;
        Doldur(yazi.rectTransform);
        return (cip, yazi);
    }

    void DuraklatmaEkraniniGuncelle()
    {
        var grid = BoyaGrid.Instance;
        int toplam = grid != null ? grid.ToplamKaro : 1;

        dBaslik.text = Dil.T("oyun_durduruldu");
        dAltBaslik.text = Dil.T("boyama_durumu");

        var oyuncular = new List<OyuncuLobi>(OyuncuLobi.Hepsi);
        oyuncular.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));

        int bos = toplam, devam = 0, cikis = 0;
        var sayilanRenkler = new HashSet<byte>();
        for (int i = 0; i < dSatirlar.Count; i++)
        {
            var s = dSatirlar[i];
            bool dolu = i < oyuncular.Count;
            s.satir.SetActive(dolu);
            if (!dolu) continue;

            var o = oyuncular[i];
            int n = grid != null ? grid.Say(o.Renk) : 0;
            if (sayilanRenkler.Add(o.Renk)) bos -= n; // 2v2'de takım rengi bir kez sayılsın
            Color renk = Renkler.Al(o.Renk);

            // Renkli kare yerine oyuncunun logosu (yoksa renkli kare)
            var logo = Logolar.Al(o.logo.Value);
            s.kare.sprite = logo;
            s.kare.preserveAspect = true;
            s.kare.color = logo != null ? Color.white : renk;
            string ad = o.Ad;
            s.isim.text = ad + (o.IsOwner ? $"  <size=22><color=#aab>{Dil.T("sen")}</color></size>" : "");
            s.isim.color = renk;
            if (OyunDurumu.PuanModu)
            {
                int p = OyuncuKartlar.RenkPuani(o.Renk);
                s.dolgu.anchorMax = new Vector2(Mathf.Clamp01(p / 1000f), 1f); // 1000 puan = dolu çubuk
                s.yuzde.text = p.ToString();
            }
            else
            {
                s.dolgu.anchorMax = new Vector2(Mathf.Clamp01((float)n / toplam * 2.5f), 1f); // %40 = dolu çubuk
                s.yuzde.text = Dil.Yuzde(n * 100 / toplam);
            }
            s.dolguImg.color = renk;

            bool devamOyu = !o.durdur.Value, cikisOyu = o.cikis.Value;
            if (devamOyu) devam++;
            if (cikisOyu) cikis++;
            s.oy.text = cikisOyu ? $"<color=#ff6b6b>{Dil.T("oy_cikis").ToUpper()}</color>"
                      : devamOyu ? $"<color=#6bff8a>{Dil.T("oy_devam").ToUpper()}</color>"
                      : "<color=#667>...</color>";
        }

        dBosAlan.text = Dil.T("bos_alan", Dil.Yuzde(Mathf.Max(0, bos) * 100 / toplam));

        int kisi = oyuncular.Count;
        dDevamYazi.text = $"{Dil.T("hud_devam")}   <color=#aab>{devam}/{kisi}</color>";
        dCikisYazi.text = $"{Dil.T("hud_cikis")}   <color=#aab>{cikis}/{kisi}</color>";

        // Benim oyum hangisiyse o çip yansın
        bool benDevam = benimLobi != null && !benimLobi.durdur.Value;
        bool benCikis = benimLobi != null && benimLobi.cikis.Value;
        dDevamCip.color = benDevam ? new Color(0.18f, 0.55f, 0.32f) : PanelRengi;
        dCikisCip.color = benCikis ? new Color(0.70f, 0.22f, 0.25f) : PanelRengi;

        string benimOy = Dil.T(benDevam ? "oy_devam" : benCikis ? "oy_cikis" : "oy_yok");
        dBenimOy.text = Dil.T("senin_oyun", benimOy);
    }

    void BenimOyuncumuBul()
    {
        if (benimKartlar != null) return;
        var nm = NetworkManager.Singleton;
        var ben = nm != null ? nm.LocalClient?.PlayerObject : null;
        if (ben == null) return;
        benimKartlar = ben.GetComponent<OyuncuKartlar>();
        benimEtkilesim = ben.GetComponent<OyuncuEtkilesim>();
        benimHareket = ben.GetComponent<OyuncuHareket>();
        benimLobi = ben.GetComponent<OyuncuLobi>();
    }

    void SkoruGuncelle()
    {
        var grid = BoyaGrid.Instance;
        if (grid == null) return;

        // Oyundaki renkler (2v2'de 2 takım rengi, herkes tekte oyuncu renkleri)
        var renkler = new List<byte>();
        foreach (var o in OyuncuLobi.Hepsi) if (!renkler.Contains(o.Renk)) renkler.Add(o.Renk);
        renkler.Sort();

        // Dilim sayısı değiştiyse yeniden oluştur
        if (dilimler.Count != renkler.Count || DilimRenkleriFarkli(renkler))
        {
            foreach (var d in dilimler) Destroy(d.dolgu.gameObject);
            dilimler.Clear();
            foreach (var r in renkler)
            {
                var dolgu = Kutu("Dilim", skorKutu, Renkler.Al(r));
                var yazi = Yazi(dolgu.transform, "", 26, TextAlignmentOptions.Center, Color.white);
                yazi.fontStyle = FontStyles.Bold;
                yazi.outlineWidth = 0.25f;
                yazi.outlineColor = new Color32(0, 0, 0, 170);
                Doldur(yazi.rectTransform);
                dilimler.Add((dolgu, yazi, r));
            }
        }

        // Çubuk: boyanmış alanın kimde ne kadar olduğu. Hiç boya yoksa eşit böl.
        int toplamBoyali = 0;
        var sayilar = new int[renkler.Count];
        bool blok = OyunDurumu.PuanModu;
        for (int i = 0; i < renkler.Count; i++) { sayilar[i] = OyunDurumu.Skor(renkler[i]); toplamBoyali += sayilar[i]; }

        float x = 0f;
        for (int i = 0; i < dilimler.Count; i++)
        {
            var (dolgu, yazi, renk) = dilimler[i];
            float hedef = toplamBoyali > 0 ? (float)sayilar[i] / toplamBoyali : 1f / dilimler.Count;
            yumusakPay.TryGetValue(renk, out float pay);
            pay = Mathf.Lerp(pay, hedef, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            yumusakPay[renk] = pay;

            var rt = dolgu.rectTransform;
            rt.anchorMin = new Vector2(x, 0);
            x += pay;
            rt.anchorMax = new Vector2(i == dilimler.Count - 1 ? 1f : x, 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            int yuzde = sayilar[i] * 100 / Mathf.Max(1, grid.ToplamKaro);
            bool benimki = benimLobi != null && benimLobi.Renk == renk;
            string deger = blok ? sayilar[i].ToString() : Dil.Yuzde(yuzde); // blokta puan, diğerlerinde yüzde
            // Yer varsa ismi de yaz: "Ali  34%"
            if (pay >= 0.22f) deger = $"<size=80%>{RenkAdi(renk)}</size>  {deger}";
            yazi.text = pay < 0.09f ? "" : (benimki ? "► " : "") + deger; // çok dar dilimde yazı taşmasın
        }
    }

    bool DilimRenkleriFarkli(List<byte> renkler)
    {
        for (int i = 0; i < renkler.Count; i++) if (dilimler[i].renk != renkler[i]) return true;
        return false;
    }

    void KartlariGuncelle()
    {
        if (benimKartlar == null) return;

        int kart = benimKartlar.normalKart.Value, altin = benimKartlar.altinKart.Value;
        if (kart != sonKart) { if (sonKart >= 0) kartPunch = 1f; sonKart = kart; kartSayi.text = kart.ToString(); }
        if (altin != sonAltin) { if (sonAltin >= 0) altinPunch = 1f; sonAltin = altin; altinSayi.text = altin.ToString(); }

        kartKart.color = Renkler.Al(benimKartlar.Renk) * new Color(1, 1, 1, kart > 0 ? 1f : 0.45f);
        altinKart.color = Renkler.Al(Renkler.ALTIN) * new Color(1, 1, 1, altin > 0 ? 1f : 0.45f);

        // Sayı değişince kart hafifçe zıplasın
        kartPunch = Mathf.MoveTowards(kartPunch, 0f, Time.unscaledDeltaTime * 4f);
        altinPunch = Mathf.MoveTowards(altinPunch, 0f, Time.unscaledDeltaTime * 4f);
        kartRt.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(kartPunch * Mathf.PI));
        altinRt.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(altinPunch * Mathf.PI));

        kartTus.text = Dil.T("hud_boya");
        altinTus.text = Dil.T("hud_altin");
    }

    void AksiyonlariGuncelle()
    {
        var e = benimEtkilesim;
        bool tutuluyor = e != null && e.Tutuluyor;
        bool tutuyor = e != null && e.TutuyorMu;
        bool sersem = benimHareket != null && benimHareket.Sersem;
        bool pasif = tutuluyor || sersem;
        bool engel = pasif || tutuyor; // birini tutarken diğer yetenekler kapalı

        // [F] İT
        float itOran = e != null ? e.ItmeHazirOrani : 1f;
        CipGuncelle(itCip, ItRengi, Dil.T("hud_it_etiket"), itOran, !engel && itOran >= 1f);

        // [G] TUT / FIRLAT: tutarken sarı yanıp söner, simge "fırlat" olur, şerit kalan süreyi gösterir
        if (tutuyor)
        {
            Color yanip = Color.Lerp(FirlatRengi, new Color(1f, 0.55f, 0.1f), Mathf.PingPong(Time.time * 4f, 1f));
            CipGuncelle(tutCip, yanip, Dil.T("hud_firlat_etiket"), 1f, true, e.TutmaKalanOrani, "aksiyon_firlat");
        }
        else CipGuncelle(tutCip, TutRengi, Dil.T("hud_tut_etiket"), 1f, !pasif, 1f, "aksiyon_tut");

        // [Shift] ATIL, [Q] KALKAN, [C] ŞOK
        float atilOran = e != null ? e.AtilmaHazirOrani : 1f;
        CipGuncelle(atilCip, AtilRengi, Dil.T("hud_atil_etiket"), atilOran, !engel && atilOran >= 1f);

        float kalkanOran = e != null ? e.KalkanHazirOrani : 1f;
        bool kalkanAcik = e != null && e.kalkanAcik.Value;
        if (kalkanAcik)
        {
            // Kalkan açıkken parıldasın
            Color parla = Color.Lerp(KalkanRengi, new Color(0.6f, 1f, 0.95f), Mathf.PingPong(Time.time * 5f, 1f));
            CipGuncelle(kalkanCip, parla, Dil.T("hud_kalkan_etiket"), 1f, true);
        }
        else CipGuncelle(kalkanCip, KalkanRengi, Dil.T("hud_kalkan_etiket"), kalkanOran, !engel && kalkanOran >= 1f);

        float sokOran = e != null ? e.SokHazirOrani : 1f;
        CipGuncelle(sokCip, SokRengi, Dil.T("hud_sok_etiket"), sokOran, !engel && sokOran >= 1f);

        durumYazi.text = tutuluyor ? $"<color=#ff6666>{Dil.T("tutuldun")}</color>"
                       : sersem ? $"<color=#cccccc>{Dil.T("sersemledin")}</color>"
                       : "";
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

    static TMP_Text Yazi(Transform ebeveyn, string metin, float boyut, TextAlignmentOptions hiza, Color renk)
    {
        var go = new GameObject("Yazi", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(ebeveyn, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = metin;
        t.fontSize = boyut;
        t.alignment = hiza;
        t.color = renk;
        t.raycastTarget = false;
        return t;
    }

    static void Sabitle(RectTransform rt, Vector2 kose, Vector2 konum, Vector2 boyut)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = kose;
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
