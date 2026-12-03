// ============================================================================
// DECKORATE · BlokHUD.cs
// Mekanik: Blok Savaşı arayüzü: enerji çubuğu, eldeki 3 kart + sıradaki kart, rakiplerin enerjisi,
//          tuş ipuçları.
// Neden:   Clash Royale tarzı enerji yönetimini oyuncunun bir bakışta okuyabilmesi için.
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Blok Savaşı arayüzü (OyunHUD kendisi ekler)
//  Sol alt : senin panelin -> enerji çubuğu (6/10), eldeki 3 kart + sıradaki kart
//  Sağ alt : rakiplerin enerjisi
//  Alt orta: tuş ipuçları
public class BlokHUD : MonoBehaviour
{
    static readonly Color PanelRengi = new Color(0.06f, 0.08f, 0.18f, 0.92f);
    static readonly Color KartArka = new Color(0.13f, 0.16f, 0.31f, 1f);
    static readonly Color EnerjiRengi = new Color(0.78f, 0.32f, 0.95f);
    static readonly Color Soluk = new Color(0.62f, 0.66f, 0.82f);

    CanvasGroup grup;
    RectTransform katman;

    Image baslikSerit;
    TMP_Text baslikYazi, enerjiYazi, ipucu;
    readonly Image[] enerjiDilimleri = new Image[BlokParcalari.MAX_ENERJI];
    readonly RectTransform[] enerjiDolgu = new RectTransform[BlokParcalari.MAX_ENERJI];

    class KartUI
    {
        public RectTransform rt;
        public Image arka;
        public Outline cerceve;
        public Image[] kareler;
        public TMP_Text maliyet, ad;
        public CanvasGroup grup;
        public float y;
    }
    readonly KartUI[] kartlar = new KartUI[3];
    KartUI siradaki;

    RectTransform rakipPanel;
    readonly List<(TMP_Text isim, RectTransform dolgu, Image dolguImg, TMP_Text sayi)> rakipSatirlari =
        new List<(TMP_Text, RectTransform, Image, TMP_Text)>();

    OyuncuKartlar ben;

    // ------------------------------------------------------------------ kurulum
    void Start()
    {
        var go = new GameObject("BlokKatmani", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        katman = (RectTransform)go.transform;
        Doldur(katman);
        grup = go.GetComponent<CanvasGroup>();
        grup.alpha = 0f;

        // ---- Benim panelim (sol alt) ----
        var panel = Kutu("BenimPanelim", katman, PanelRengi);
        Sabitle(panel.rectTransform, new Vector2(0, 0), new Vector2(24, 24), new Vector2(640, 330));
        var cer = panel.gameObject.AddComponent<Outline>();
        cer.effectColor = new Color(1, 1, 1, 0.15f);
        cer.effectDistance = new Vector2(3, -3);
        var p = panel.transform;

        baslikSerit = Kutu("Baslik", p, Color.red);
        var bs = baslikSerit.rectTransform;
        bs.anchorMin = new Vector2(0, 1); bs.anchorMax = new Vector2(1, 1); bs.pivot = new Vector2(0.5f, 1);
        bs.sizeDelta = new Vector2(0, 50); bs.anchoredPosition = Vector2.zero;
        baslikYazi = Yazi(baslikSerit.transform, "", 30, Color.white, TextAlignmentOptions.MidlineLeft);
        Doldur(baslikYazi.rectTransform);
        baslikYazi.margin = new Vector4(20, 0, 0, 0);

        // Enerji çubuğu: 10 dilim
        var enerjiArka = Kutu("Enerji", p, new Color(0.03f, 0.04f, 0.10f, 1f));
        Sabitle(enerjiArka.rectTransform, new Vector2(0, 1), new Vector2(20, -64), new Vector2(600, 34));
        for (int i = 0; i < BlokParcalari.MAX_ENERJI; i++)
        {
            var dilim = Kutu("Dilim" + i, enerjiArka.transform, new Color(0.2f, 0.12f, 0.28f, 1f));
            var rt = dilim.rectTransform;
            rt.anchorMin = new Vector2(i / 10f, 0); rt.anchorMax = new Vector2((i + 1) / 10f, 1);
            rt.offsetMin = new Vector2(2, 3); rt.offsetMax = new Vector2(-2, -3);
            var dolgu = Kutu("Dolgu", rt, EnerjiRengi);
            enerjiDilimleri[i] = dolgu;
            enerjiDolgu[i] = dolgu.rectTransform;
            Doldur(enerjiDolgu[i]);
        }
        enerjiYazi = Yazi(enerjiArka.transform, "", 24, Color.white, TextAlignmentOptions.Center);
        enerjiYazi.fontStyle = FontStyles.Bold;
        enerjiYazi.outlineWidth = 0.25f;
        enerjiYazi.outlineColor = new Color32(0, 0, 0, 200);
        Doldur(enerjiYazi.rectTransform);

        // Eldeki 3 kart
        for (int i = 0; i < 3; i++)
        {
            int sira = i;
            kartlar[i] = KartKur(p, new Vector2(20 + i * 160, 18), new Vector2(150, 190), true);
            var btn = kartlar[i].arka.gameObject.AddComponent<Button>();
            btn.targetGraphic = kartlar[i].arka;
            btn.onClick.AddListener(() => BlokKontrol.KartSec(sira));
            kartlar[i].arka.raycastTarget = true;

            var tus = Yazi(kartlar[i].rt, (i + 1).ToString(), 20, Soluk, TextAlignmentOptions.TopRight);
            Doldur(tus.rectTransform);
            tus.margin = new Vector4(0, 6, 10, 0);
        }

        // Sıradaki kart (küçük)
        siradaki = KartKur(p, new Vector2(510, 18), new Vector2(110, 140), false);
        var sl = Yazi(p, "", 20, Soluk, TextAlignmentOptions.Center);
        Sabitle(sl.rectTransform, new Vector2(0, 0), new Vector2(510, 162), new Vector2(110, 26));
        sl.gameObject.name = "SiradakiYazi";
        siradakiYazi = sl;

        // ---- Rakipler (sağ alt) ----
        var rp = Kutu("Rakipler", katman, PanelRengi);
        rakipPanel = rp.rectTransform;
        Sabitle(rakipPanel, new Vector2(1, 0), new Vector2(-24, 24), new Vector2(420, 60));

        // ---- İpucu ----
        ipucu = Yazi(katman, "", 22, Soluk, TextAlignmentOptions.Center);
        Sabitle(ipucu.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(900, 30));
    }

    TMP_Text siradakiYazi;

    KartUI KartKur(Transform ebeveyn, Vector2 konum, Vector2 boyut, bool buyuk)
    {
        var k = new KartUI();
        k.arka = Kutu("Kart", ebeveyn, KartArka);
        k.rt = k.arka.rectTransform;
        Sabitle(k.rt, new Vector2(0, 0), konum, boyut);
        k.y = konum.y;
        k.cerceve = k.arka.gameObject.AddComponent<Outline>();
        k.cerceve.effectDistance = new Vector2(4, -4);
        k.grup = k.arka.gameObject.AddComponent<CanvasGroup>();

        // Parçanın minik çizimi: 4x4 kare
        float kare = buyuk ? 24f : 17f;
        k.kareler = new Image[16];
        for (int i = 0; i < 16; i++)
        {
            var img = Kutu("K", k.rt, Color.white);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(kare - 2, kare - 2);
            k.kareler[i] = img;
        }

        // Maliyet rozeti (sol üst, mor)
        var rozet = Kutu("Maliyet", k.rt, EnerjiRengi);
        var rr = rozet.rectTransform;
        rr.anchorMin = rr.anchorMax = rr.pivot = new Vector2(0, 1);
        rr.anchoredPosition = new Vector2(-8, 8);
        rr.sizeDelta = buyuk ? new Vector2(44, 44) : new Vector2(34, 34);
        var rc = rozet.gameObject.AddComponent<Outline>();
        rc.effectColor = Color.white;
        rc.effectDistance = new Vector2(2, -2);
        k.maliyet = Yazi(rozet.transform, "", buyuk ? 28 : 22, Color.white, TextAlignmentOptions.Center);
        k.maliyet.fontStyle = FontStyles.Bold;
        Doldur(k.maliyet.rectTransform);

        k.ad = Yazi(k.rt, "", buyuk ? 20 : 15, Soluk, TextAlignmentOptions.Bottom);
        Doldur(k.ad.rectTransform);
        k.ad.margin = new Vector4(0, 0, 0, 6);
        return k;
    }

    // ------------------------------------------------------------------ her kare
    void Update()
    {
        if (grup == null) return;
        bool goster = OyunDurumu.BlokModu && (OyunDurumu.Oynaniyor || OyunDurumu.GeriSayimda);
        grup.alpha = Mathf.MoveTowards(grup.alpha, goster ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        grup.blocksRaycasts = goster;
        grup.interactable = goster;
        if (grup.alpha <= 0f) return;

        if (ben == null)
        {
            var nm = Unity.Netcode.NetworkManager.Singleton;
            var obj = nm != null ? nm.LocalClient?.PlayerObject : null;
            if (obj != null) ben = obj.GetComponent<OyuncuKartlar>();
            if (ben == null) return;
        }

        Color renk = Renkler.Al(ben.Renk);
        baslikSerit.color = renk * new Color(0.85f, 0.85f, 0.85f, 1f);
        var benimLobi = ben.GetComponent<OyuncuLobi>();
        string adim = benimLobi != null ? benimLobi.Ad : Renkler.Isim(ben.Renk);
        if (OyunDurumu.TakimModu) adim += $" <size=70%>({Dil.T(ben.Renk == 1 ? "takim_kirmizi" : "takim_mavi")})</size>";
        baslikYazi.text = adim + "  " + Dil.T("sen_etiket")
                        + $"<pos=62%><color=#ffe066>{BenimSkorum(ben)}</color>";

        // Enerji (BUZ yediysen buz mavisi ve geri sayım)
        float e = ben.enerji.Value;
        bool donuk = ben.donuk.Value > 0f;
        Color buz = BlokParcalari.OzelRenk(BlokParcalari.OzelTur.Buz);
        for (int i = 0; i < enerjiDolgu.Length; i++)
        {
            float doluluk = Mathf.Clamp01(e - i);
            enerjiDolgu[i].anchorMax = new Vector2(doluluk, 1);
            // Tam dolu dilimler parlak, dolmakta olan daha açık
            Color temel = donuk ? buz : EnerjiRengi;
            enerjiDilimleri[i].color = doluluk >= 1f ? temel : Color.Lerp(temel, Color.white, 0.4f);
        }
        enerjiYazi.text = donuk
            ? $"<color=#bff3ff>{Dil.T("dondun", ben.donuk.Value.ToString("0.0"))}</color>"
            : $"{Mathf.FloorToInt(e)}/{BlokParcalari.MAX_ENERJI}";

        // Eldeki kartlar
        if (ben.el.Count >= 4)
        {
            for (int i = 0; i < 3; i++)
            {
                var k = kartlar[i];
                byte tur = ben.el[i];
                var parca = BlokParcalari.Al(tur);
                bool secili = BlokKontrol.SeciliEl == i;
                bool yeter = e >= parca.maliyet;

                KartCiz(k, tur, renk, true);
                k.grup.alpha = yeter ? 1f : 0.55f;
                k.cerceve.effectColor = secili ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(1, 1, 1, 0.12f);
                float hedefY = k.y + (secili ? 16f : 0f);
                var pos = k.rt.anchoredPosition;
                pos.y = Mathf.Lerp(pos.y, hedefY, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                k.rt.anchoredPosition = pos;
            }
            KartCiz(siradaki, ben.el[3], renk, false);
            siradaki.grup.alpha = 0.8f;
            siradaki.cerceve.effectColor = new Color(1, 1, 1, 0.1f);
        }
        siradakiYazi.text = Dil.T("blok_siradaki");

        RakipleriGuncelle();
        // Seçili kart özelse ne yaptığını yaz, değilse tuş ipuçları
        string ipucuAnahtar = OyunDurumu.PuanModu ? "blok_ipucu" : "blok_ipucu_alan";
        bool ozelSecili = false;
        if (ben.el.Count >= 4)
        {
            var sp = BlokParcalari.Al(ben.el[Mathf.Clamp(BlokKontrol.SeciliEl, 0, 2)]);
            if (sp.OzelMi) { ipucuAnahtar = BlokParcalari.AciklamaAnahtari(sp.ozel); ozelSecili = true; }
        }
        ipucu.text = Dil.T(ipucuAnahtar);
        ipucu.color = ozelSecili ? new Color(1f, 0.9f, 0.5f) : Soluk;
        ipucu.fontSize = ozelSecili ? 26 : 22;
    }

    void KartCiz(KartUI k, byte tur, Color renk, bool buyuk)
    {
        var parca = BlokParcalari.Al(tur);
        Color c = parca.OzelMi ? BlokParcalari.OzelRenk(parca.ozel) : renk;

        int minX = 9, minY = 9, maxX = -9, maxY = -9;
        foreach (var h in parca.hucreler)
        {
            minX = Mathf.Min(minX, h.x); minY = Mathf.Min(minY, h.y);
            maxX = Mathf.Max(maxX, h.x); maxY = Mathf.Max(maxY, h.y);
        }
        float ortaX = (minX + maxX) / 2f, ortaY = (minY + maxY) / 2f;
        // Uzun parçalar (lazer) karta sığsın
        float kare = Mathf.Min(buyuk ? 24f : 17f, (buyuk ? 130f : 95f) / (maxX - minX + 1));
        for (int i = 0; i < k.kareler.Length; i++) k.kareler[i].rectTransform.sizeDelta = new Vector2(kare - 2, kare - 2);

        for (int i = 0; i < k.kareler.Length; i++)
        {
            bool var_ = i < parca.hucreler.Length;
            k.kareler[i].enabled = var_;
            if (!var_) continue;
            var h = parca.hucreler[i];
            k.kareler[i].rectTransform.anchoredPosition =
                new Vector2((h.x - ortaX) * kare, (h.y - ortaY) * kare + (buyuk ? 12f : 8f));
            k.kareler[i].color = parca.OzelMi
                ? new Color(c.r, c.g, c.b, 0.55f + 0.35f * Mathf.Sin(Time.time * 4f + i)) // özel kartlar parıldar
                : c;
        }

        k.maliyet.text = parca.maliyet.ToString();
        k.ad.text = parca.OzelMi ? $"<color=#{ColorUtility.ToHtmlStringRGB(c)}><b>{Dil.T(BlokParcalari.AdAnahtari(parca.ozel))}</b></color>" : "";
    }

    void RakipleriGuncelle()
    {
        var rakipler = new List<OyuncuKartlar>();
        foreach (var o in OyuncuLobi.Hepsi)
        {
            if (o.IsOwner) continue;
            var kk = o.GetComponent<OyuncuKartlar>();
            if (kk != null) rakipler.Add(kk);
        }

        while (rakipSatirlari.Count < rakipler.Count)
        {
            int i = rakipSatirlari.Count;
            var isim = Yazi(rakipPanel, "", 24, Color.white, TextAlignmentOptions.MidlineLeft);
            Sabitle(isim.rectTransform, new Vector2(0, 1), new Vector2(16, -10 - i * 50), new Vector2(170, 40));
            isim.fontStyle = FontStyles.Bold;
            var arka = Kutu("Bar", rakipPanel, new Color(0.03f, 0.04f, 0.10f, 1f));
            Sabitle(arka.rectTransform, new Vector2(0, 1), new Vector2(190, -18 - i * 50), new Vector2(160, 22));
            var dolgu = Kutu("Dolgu", arka.transform, EnerjiRengi);
            Doldur(dolgu.rectTransform);
            var sayi = Yazi(rakipPanel, "", 22, Soluk, TextAlignmentOptions.MidlineRight);
            Sabitle(sayi.rectTransform, new Vector2(0, 1), new Vector2(355, -10 - i * 50), new Vector2(50, 40));
            rakipSatirlari.Add((isim, dolgu.rectTransform, dolgu, sayi));
        }

        rakipPanel.sizeDelta = new Vector2(420, 20 + Mathf.Max(1, rakipler.Count) * 50);
        for (int i = 0; i < rakipSatirlari.Count; i++)
        {
            var s = rakipSatirlari[i];
            bool dolu = i < rakipler.Count;
            s.isim.gameObject.SetActive(dolu);
            s.dolgu.parent.gameObject.SetActive(dolu);
            s.sayi.gameObject.SetActive(dolu);
            if (!dolu) continue;

            var r = rakipler[i];
            var lobi = r.GetComponent<OyuncuLobi>();
            bool arkadas = OyunDurumu.TakimModu && ben != null && r.Renk == ben.Renk;
            s.isim.text = (lobi != null ? lobi.Ad : Renkler.Isim(r.Renk))
                + (arkadas ? $" <size=16><color=#ffe066>{Dil.T("takim_arkadasi")}</color></size>" : "");
            s.isim.color = Renkler.Al(r.Renk);
            s.dolgu.anchorMax = new Vector2(r.enerji.Value / BlokParcalari.MAX_ENERJI, 1);
            s.dolguImg.color = r.donuk.Value > 0f ? BlokParcalari.OzelRenk(BlokParcalari.OzelTur.Buz) : EnerjiRengi;
            s.sayi.text = Mathf.FloorToInt(r.enerji.Value).ToString();
        }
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

    static TMP_Text Yazi(Transform ebeveyn, string metin, float boyut, Color renk, TextAlignmentOptions hiza)
    {
        var go = new GameObject("Yazi", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(ebeveyn, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = metin;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = hiza;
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

    // Puan modunda puan, alan modunda boyadığın alanın yüzdesi
    static string BenimSkorum(OyuncuKartlar ben)
    {
        if (OyunDurumu.PuanModu) return Dil.T("puan", OyuncuKartlar.RenkPuani(ben.Renk)); // 2v2'de takım puanı
        var grid = BoyaGrid.Instance;
        if (grid == null) return "";
        return Dil.Yuzde(grid.Say(ben.Renk) * 100 / Mathf.Max(1, grid.ToplamKaro));
    }
}
