// ============================================================================
// DECKORATE · Odalistesi.cs
// Mekanik: Açık online odaların listesi: her 5 saniyede yenilenir; oda adı, kişi sayısı ve KATIL
//          butonu.
// Neden:   Kod paylaşmadan da açık bir odaya katılabilmek için.
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Açık odalar paneli (OdaPaneli objesine eklenir)
// Açıkken her 5 saniyede bir listeyi yeniler. Her satırda oda adı, kişi sayısı ve KATIL butonu var.
public class OdaListesi : MonoBehaviour
{
    [SerializeField] BaglantiMenusu menu;
    [SerializeField] RectTransform listeIcerik;   // satırların dizildiği yer
    [SerializeField] TMP_Text durumText;          // "Yükleniyor..." / "Açık oda yok"
    [SerializeField] float yenilemeAraligi = 5f;

    readonly List<GameObject> satirlar = new List<GameObject>();
    bool yukleniyor;
    Coroutine otomatik;

    // ---------------- Butonlardan çağrılanlar ----------------
    public void Ac()
    {
        ArayuzSesi.Cal(ArayuzSesi.Tur.Ac);
        gameObject.SetActive(true);
        if (otomatik != null) StopCoroutine(otomatik);
        otomatik = StartCoroutine(OtomatikYenile());
    }

    public void Kapat()
    {
        if (gameObject.activeSelf) ArayuzSesi.Cal(ArayuzSesi.Tur.Kapa);
        if (otomatik != null) StopCoroutine(otomatik);
        otomatik = null;
        gameObject.SetActive(false);
    }

    public void Yenile()
    {
        if (!yukleniyor) _ = YenileAsync();
    }

    // ---------------- İç işler ----------------
    IEnumerator OtomatikYenile()
    {
        while (true)
        {
            Yenile();
            yield return new WaitForSecondsRealtime(yenilemeAraligi);
        }
    }

    async System.Threading.Tasks.Task YenileAsync()
    {
        yukleniyor = true;
        if (satirlar.Count == 0) Durum(Dil.T("odalar_yukleniyor"));

        try
        {
            var odalar = await menu.AcikOdalariGetir();
            if (this == null || !gameObject.activeInHierarchy) return; // panel kapandıysa uğraşma

            Temizle();
            foreach (var oda in odalar)
            {
                if (oda.IsLocked || oda.AvailableSlots <= 0) continue; // başlamış ya da dolu
                SatirEkle(oda);
            }

            Durum(satirlar.Count == 0
                ? Dil.T("acik_oda_yok")
                : "");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Odalar alınamadı: " + e.Message);
            if (this != null) Durum(Dil.T("odalar_alinamadi"));
        }
        finally
        {
            yukleniyor = false;
        }
    }

    void Durum(string metin)
    {
        if (durumText == null) return;
        durumText.text = metin;
        durumText.gameObject.SetActive(!string.IsNullOrEmpty(metin));
    }

    void Temizle()
    {
        foreach (var s in satirlar) if (s != null) Destroy(s);
        satirlar.Clear();
    }

    // Bir oda satırını kodla oluştur
    void SatirEkle(ISessionInfo oda)
    {
        // Satır arka planı
        var satir = new GameObject("Oda_" + oda.Name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        satir.transform.SetParent(listeIcerik, false);
        satir.GetComponent<Image>().color = new Color(0.16f, 0.20f, 0.38f);
        satir.GetComponent<LayoutElement>().preferredHeight = 82f;
        satirlar.Add(satir);

        int kisi = oda.MaxPlayers - oda.AvailableSlots;
        string odaAdi = string.IsNullOrEmpty(oda.Name) ? Dil.T("isimsiz_oda") : oda.Name;

        // Oda adı (sol)
        Yazi(satir.transform, odaAdi, 30, FontStyles.Bold, TextAlignmentOptions.MidlineLeft,
             new Vector2(0, 0), new Vector2(0.62f, 1), new Vector2(28, 0), new Vector2(0, 0));

        // Kişi sayısı (orta-sağ)
        Yazi(satir.transform, Dil.T("oyuncu_sayisi", kisi, oda.MaxPlayers), 26, FontStyles.Normal, TextAlignmentOptions.Center,
             new Vector2(0.62f, 0), new Vector2(0.80f, 1), Vector2.zero, Vector2.zero)
            .color = new Color(0.65f, 0.72f, 0.90f);

        // KATIL butonu (sağ)
        var butonGo = new GameObject("KatilButon", typeof(RectTransform), typeof(Image), typeof(Button));
        var brt = (RectTransform)butonGo.transform;
        brt.SetParent(satir.transform, false);
        brt.anchorMin = new Vector2(0.81f, 0.15f);
        brt.anchorMax = new Vector2(0.98f, 0.85f);
        brt.offsetMin = brt.offsetMax = Vector2.zero;
        butonGo.GetComponent<Image>().color = new Color(0.20f, 0.70f, 0.35f);
        butonGo.AddComponent<ButonEfekt>();

        Yazi(butonGo.transform, Dil.T("katil"), 28, FontStyles.Bold, TextAlignmentOptions.Center,
             Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        string id = oda.Id;
        butonGo.GetComponent<Button>().onClick.AddListener(() =>
        {
            Kapat();
            menu.OdayaKatil(id, odaAdi);
        });
    }

    static TMP_Text Yazi(Transform ebeveyn, string metin, float boyut, FontStyles stil, TextAlignmentOptions hiza,
                         Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject("Yazi", typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(ebeveyn, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = metin;
        t.fontSize = boyut;
        t.fontStyle = stil;
        t.alignment = hiza;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }
}
