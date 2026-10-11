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

    CanvasGroup grup;
    RectTransform skorKutu;
    readonly List<(Image dolgu, TMP_Text yazi, byte renk)> dilimler = new List<(Image, TMP_Text, byte)>();
    readonly Dictionary<byte, float> yumusakPay = new Dictionary<byte, float>();

    Image kartKart, altinKart;
    TMP_Text kartSayi, altinSayi, kartTus, altinTus;
    RectTransform kartRt, altinRt;
    int sonKart = -1, sonAltin = -1;
    float kartPunch, altinPunch;

    Image itCip, tutCip;
    TMP_Text itYazi, tutYazi, durumYazi, escYazi;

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
        grup = gameObject.AddComponent<CanvasGroup>();
        grup.interactable = false;
        grup.blocksRaycasts = false;

        SkorCubuguKur();
        KartPaneliKur();
        AksiyonPaneliKur();

        escYazi = Yazi(transform, "", 24, TextAlignmentOptions.TopRight, SoluYazi);
        Sabitle(escYazi.rectTransform, new Vector2(1, 1), new Vector2(-30, -24), new Vector2(400, 40));

        durumYazi = Yazi(transform, "", 64, TextAlignmentOptions.Center, Color.white);
        durumYazi.fontStyle = FontStyles.Bold;
        Sabitle(durumYazi.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 100));
        durumYazi.outlineWidth = 0.2f;
        durumYazi.outlineColor = new Color32(0, 0, 0, 200);
    }

    void SkorCubuguKur()
    {
        var arka = Kutu("SkorArka", transform, PanelRengi);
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
        var panel = Kutu("KartPaneli", transform, PanelRengi);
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
        (itCip, itYazi) = Cip(new Vector2(-30, 110));
        (tutCip, tutYazi) = Cip(new Vector2(-30, 30));
    }

    (Image, TMP_Text) Cip(Vector2 konum)
    {
        var cip = Kutu("Cip", transform, PanelRengi);
        Sabitle(cip.rectTransform, new Vector2(1, 0), konum, new Vector2(300, 66));
        var yazi = Yazi(cip.transform, "", 30, TextAlignmentOptions.Center, Color.white);
        yazi.fontStyle = FontStyles.Bold;
        Doldur(yazi.rectTransform);
        return (cip, yazi);
    }

    // ------------------------------------------------------------------ her kare
    void Update()
    {
        bool goster = OyunDurumu.Oynaniyor || OyunDurumu.GeriSayimda;
        grup.alpha = Mathf.MoveTowards(grup.alpha, goster ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (grup.alpha <= 0f) return;

        BenimOyuncumuBul();
        SkoruGuncelle();
        KartlariGuncelle();
        AksiyonlariGuncelle();
        escYazi.text = Dil.T("hud_duraklat");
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
        for (int i = 0; i < renkler.Count; i++) { sayilar[i] = grid.Say(renkler[i]); toplamBoyali += sayilar[i]; }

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
            yazi.text = (benimki ? "► " : "") + Dil.Yuzde(yuzde);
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
        bool tutuluyor = benimEtkilesim != null && benimEtkilesim.Tutuluyor;
        bool tutuyor = benimEtkilesim != null && benimEtkilesim.TutuyorMu;
        bool sersem = benimHareket != null && benimHareket.Sersem;
        bool pasif = tutuluyor || sersem;

        itYazi.text = Dil.T("hud_it");
        itCip.color = pasif || tutuyor ? new Color(0.2f, 0.2f, 0.25f, 0.6f) : PanelRengi;

        tutYazi.text = Dil.T(tutuyor ? "firlat" : "hud_tut");
        tutCip.color = tutuyor
            ? Color.Lerp(new Color(0.85f, 0.6f, 0.05f), new Color(1f, 0.8f, 0.2f), Mathf.PingPong(Time.time * 3f, 1f))
            : pasif ? new Color(0.2f, 0.2f, 0.25f, 0.6f) : PanelRengi;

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
