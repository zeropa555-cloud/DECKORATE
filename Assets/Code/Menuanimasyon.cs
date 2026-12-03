// ============================================================================
// DECKORATE · Menuanimasyon.cs
// Mekanik: Menü animasyonları: başlık yukarıdan düşer, harfler dalgalanır, kartlar yağar, butonlar
//          üstüne gelince büyür.
// Neden:   Parti oyununun neşeli tonunu ilk ekranda vermek için; Animator yerine kodla.
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Menü animasyonları (MenuCanvas objesine eklenir)
// - Açılışta başlık yukarıdan düşer, kartlar yanlardan kayarak gelir
// - Başlık harfleri dalga gibi zıplar
// - Arka planda renkli kartlar yağar
// - Kartlar hafifçe süzülür, butonlar üstüne gelince büyür
// Objeleri isimlerinden bulur: Baslik, Slogan, OnlineKart, LanKart, ArkaPlan, OnlineKurButon
public class MenuAnimasyon : MonoBehaviour
{
    [Header("Başlık dalgası")]
    [SerializeField] float dalgaYuksekligi = 14f;
    [SerializeField] float dalgaHizi = 3f;

    [Header("Kart yağmuru")]
    [SerializeField] int kartSayisi = 28;
    [SerializeField] Vector2 dusmeHizi = new Vector2(70f, 190f);
    [SerializeField, Range(0f, 1f)] float kartSaydamligi = 0.28f;

    [Header("Açılış")]
    [SerializeField] float acilisSuresi = 0.8f;

    static readonly Color[] renkler =
    {
        new Color(0.93f, 0.27f, 0.30f), // kırmızı
        new Color(0.20f, 0.50f, 0.95f), // mavi
        new Color(0.25f, 0.80f, 0.35f), // yeşil
        new Color(0.97f, 0.80f, 0.15f), // sarı
        new Color(1.00f, 0.72f, 0.05f)  // altın
    };

    TMP_Text baslik;
    RectTransform baslikRt, sloganRt, onlineKart, lanKart;
    CanvasGroup sloganGrup, onlineGrup, lanGrup;
    Vector2 baslikPos, sloganPos, onlinePos, lanPos;
    bool acilisBitti;

    RectTransform kok, yagmurKutusu;
    readonly List<DusenKart> dusenler = new List<DusenKart>();

    class DusenKart
    {
        public RectTransform rt;
        public float hiz, donus, salinim, faz;
    }

    void Start()
    {
        kok = (RectTransform)transform;

        baslik = Bul<TMP_Text>("Baslik");
        baslikRt = baslik != null ? baslik.rectTransform : null;
        sloganRt = Bul<RectTransform>("Slogan");
        onlineKart = Bul<RectTransform>("OnlineKart");
        lanKart = Bul<RectTransform>("LanKart");

        if (baslikRt) baslikPos = baslikRt.anchoredPosition;
        if (sloganRt) { sloganPos = sloganRt.anchoredPosition; sloganGrup = Grup(sloganRt); }
        if (onlineKart) { onlinePos = onlineKart.anchoredPosition; onlineGrup = Grup(onlineKart); }
        if (lanKart) { lanPos = lanKart.anchoredPosition; lanGrup = Grup(lanKart); }

        // Bütün butonlara üstüne gelme efekti, "Online Oda Kur" ayrıca nabız atsın
        foreach (var b in GetComponentsInChildren<Button>(true))
        {
            var efekt = b.GetComponent<ButonEfekt>();
            if (efekt == null) efekt = b.gameObject.AddComponent<ButonEfekt>();
            if (b.name == "OnlineKurButon") efekt.nabiz = true;
        }

        KartYagmuruKur();
        StartCoroutine(Acilis());
    }

    // ---------------- Açılış animasyonu ----------------
    IEnumerator Acilis()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / acilisSuresi;

            // Her parça biraz gecikmeli gelsin
            float b = EaseOutBack(Gecikmeli(t, 0.00f));
            float s = EaseOut(Gecikmeli(t, 0.25f));
            float o = EaseOutBack(Gecikmeli(t, 0.35f));
            float l = EaseOutBack(Gecikmeli(t, 0.45f));

            if (baslikRt) baslikRt.anchoredPosition = baslikPos + new Vector2(0, 400f * (1f - b));
            if (sloganRt) { sloganRt.anchoredPosition = sloganPos + new Vector2(0, -30f * (1f - s)); sloganGrup.alpha = s; }
            if (onlineKart) { onlineKart.anchoredPosition = onlinePos + new Vector2(-900f * (1f - o), 0); onlineGrup.alpha = Mathf.Clamp01(o); }
            if (lanKart) { lanKart.anchoredPosition = lanPos + new Vector2(900f * (1f - l), 0); lanGrup.alpha = Mathf.Clamp01(l); }

            yield return null;
        }
        acilisBitti = true;
    }

    static float Gecikmeli(float t, float gecikme) => Mathf.Clamp01((t - gecikme) / (1f - gecikme));
    static float EaseOut(float t) => 1f - Mathf.Pow(1f - t, 3f);
    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    // ---------------- Her kare ----------------
    void Update()
    {
        float zaman = Time.unscaledTime;

        // Açılıştan sonra kartlar hafifçe süzülsün
        if (acilisBitti)
        {
            if (onlineKart) onlineKart.anchoredPosition = onlinePos + new Vector2(0, Mathf.Sin(zaman * 1.4f) * 6f);
            if (lanKart) lanKart.anchoredPosition = lanPos + new Vector2(0, Mathf.Sin(zaman * 1.4f + 1.5f) * 6f);
        }

        KartYagmuruGuncelle();
    }

    void LateUpdate() => BaslikDalgasi();

    // Başlık harflerini tek tek yukarı-aşağı oynat
    void BaslikDalgasi()
    {
        if (baslik == null) return;

        baslik.ForceMeshUpdate();
        var bilgi = baslik.textInfo;
        float zaman = Time.unscaledTime;

        for (int i = 0; i < bilgi.characterCount; i++)
        {
            var harf = bilgi.characterInfo[i];
            if (!harf.isVisible) continue;

            var koseler = bilgi.meshInfo[harf.materialReferenceIndex].vertices;
            float y = Mathf.Sin(zaman * dalgaHizi + i * 0.6f) * dalgaYuksekligi;
            for (int k = 0; k < 4; k++) koseler[harf.vertexIndex + k].y += y;
        }

        for (int m = 0; m < bilgi.meshInfo.Length; m++)
        {
            bilgi.meshInfo[m].mesh.vertices = bilgi.meshInfo[m].vertices;
            baslik.UpdateGeometry(bilgi.meshInfo[m].mesh, m);
        }
    }

    // ---------------- Kart yağmuru ----------------
    void KartYagmuruKur()
    {
        var go = new GameObject("KartYagmuru", typeof(RectTransform));
        yagmurKutusu = (RectTransform)go.transform;
        yagmurKutusu.SetParent(kok, false);
        yagmurKutusu.anchorMin = Vector2.zero;
        yagmurKutusu.anchorMax = Vector2.one;
        yagmurKutusu.sizeDelta = Vector2.zero;

        // Arka planın hemen üstüne, diğer her şeyin altına koy
        var arka = kok.Find("ArkaPlan");
        yagmurKutusu.SetSiblingIndex(arka != null ? arka.GetSiblingIndex() + 1 : 0);

        for (int i = 0; i < kartSayisi; i++)
        {
            var kart = new GameObject("DusenKart", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)kart.transform;
            rt.SetParent(yagmurKutusu, false);
            rt.sizeDelta = new Vector2(46f, 64f);

            var img = kart.GetComponent<Image>();
            img.raycastTarget = false;

            var d = new DusenKart { rt = rt };
            dusenler.Add(d);
            YenidenBaslat(d, img, true);
        }
    }

    void YenidenBaslat(DusenKart d, Image img, bool ekranaDagit)
    {
        Rect alan = kok.rect;
        float x = Random.Range(-alan.width / 2f, alan.width / 2f);
        float y = ekranaDagit
            ? Random.Range(-alan.height / 2f, alan.height / 2f)  // ilk açılışta ekrana dağılmış olsun
            : alan.height / 2f + Random.Range(60f, 300f);          // sonra yukarıdan gelsin

        d.rt.anchoredPosition = new Vector2(x, y);
        d.rt.localEulerAngles = new Vector3(0, 0, Random.Range(0f, 360f));
        float olcek = Random.Range(0.6f, 1.2f);
        d.rt.localScale = Vector3.one * olcek;

        d.hiz = Random.Range(dusmeHizi.x, dusmeHizi.y) * olcek; // küçükler yavaş, uzaktaymış gibi
        d.donus = Random.Range(-70f, 70f);
        d.salinim = Random.Range(10f, 40f);
        d.faz = Random.Range(0f, 10f);

        var c = renkler[Random.Range(0, renkler.Length)];
        c.a = kartSaydamligi * (0.6f + olcek * 0.4f);
        img.color = c;
    }

    void KartYagmuruGuncelle()
    {
        if (yagmurKutusu == null) return;

        float dt = Time.unscaledDeltaTime;
        float alt = -kok.rect.height / 2f - 100f;

        foreach (var d in dusenler)
        {
            var p = d.rt.anchoredPosition;
            p.y -= d.hiz * dt;
            p.x += Mathf.Sin(Time.unscaledTime + d.faz) * d.salinim * dt; // hafif sağa sola salınım
            d.rt.anchoredPosition = p;
            d.rt.Rotate(0, 0, d.donus * dt);

            if (p.y < alt) YenidenBaslat(d, d.rt.GetComponent<Image>(), false);
        }
    }

    // ---------------- Yardımcılar ----------------
    T Bul<T>(string ad) where T : Component
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name == ad) return t.GetComponent<T>();
        return null;
    }

    // Not: Unity objelerinde "??" kullanılmaz, Unity'nin null kontrolünü atlar. O yüzden if ile.
    static CanvasGroup Grup(RectTransform rt)
    {
        var grup = rt.GetComponent<CanvasGroup>();
        if (grup == null) grup = rt.gameObject.AddComponent<CanvasGroup>();
        return grup;
    }
}