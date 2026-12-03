// ============================================================================
// DECKORATE · TiklamaYonetici.cs
// Mekanik: Blok Savaşı'nın ilk prototipi: tıklanan karta göre Tetris şeklini seçer, döndürür,
//          haritada vurgular ve tahtaya boyar; mana harcar.
// Neden:   Blok modunu ana oyuna eklemeden önce ayrı bir sahnede denemek için yazıldı.
// ============================================================================

using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class TiklamaYonetici : MonoBehaviour
{
    public Material kirmiziMat;
    public Material zeminMat;
    public Material vurguMat;

    public static int ortakMana = 10;
    private TextMeshProUGUI manaYazisi;

    public RectTransform[] kartSlotlari;
    public Sprite blokGorseli;

    [Header("Sol Panel (Slot) Görünüm Ayarları")]
    public float slotBlokBoyutu = 35f;
    public float slotBlokMesafesi = 38f;
    public float yaziAsagiKaydirma = -55f;
    public float yaziBoyutu = 16f;

    [Header("Sürüklenen (Fare Ucu) Görünüm Ayarları")]
    public float suruklenenBlokBoyutu = 45f;
    public float suruklenenBlokMesafesi = 48f;

    [Header("Harita Eksen Ayarları (görsel uymuyorsa buradan çevir)")]
    public bool haritaXTers = false;   // Şekil yatayda ters görünüyorsa işaretle
    public bool haritaYTers = false;   // Şekil dikeyde ters görünüyorsa işaretle
    public bool haritaXYDegis = false; // Şekil 90° yan görünüyorsa işaretle

    public int[] eldekiKartlar = new int[3];
    public int seciliSlot = 0;

    private List<Vector2Int> aktifSekilKordinatlari = new List<Vector2Int>();
    private int guncelMaliyet = 0;
    private List<GameObject> vurgulananKupler = new List<GameObject>();

    public bool surukleniyorMu = false;
    private GameObject fareUcuTakipcisi;

    void Start()
    {
        ortakMana = 10;
        manaYazisi = GameObject.Find("ManaText").GetComponent<TextMeshProUGUI>();

        // Aynalanmış (Scale -1) slotları koddan düzelt: içindeki yazı ve bloklar da düzelir
        foreach (RectTransform slot in kartSlotlari)
        {
            Vector3 s = slot.localScale;
            if (slot.lossyScale.x < 0) s.x = -s.x;
            if (slot.lossyScale.y < 0) s.y = -s.y;
            slot.localScale = s;
        }

        eldekiKartlar[0] = Random.Range(1, 7);
        eldekiKartlar[1] = Random.Range(1, 7);
        eldekiKartlar[2] = Random.Range(1, 7);

        UIGuncelle();
    }

    void Update()
    {
        if (!surukleniyorMu && Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Input.mousePosition;
            for (int i = 0; i < 3; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(kartSlotlari[i], mousePos, null))
                {
                    seciliSlot = i;
                    surukleniyorMu = true;
                    SekliBelirle(eldekiKartlar[i]);
                    FareTakipcisiniYenile();
                    UIGuncelle();
                    break;
                }
            }
        }

        if (surukleniyorMu)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                SekliDondur();
                FareTakipcisiniYenile();
            }

            if (fareUcuTakipcisi != null)
            {
                fareUcuTakipcisi.transform.position = Input.mousePosition;
            }

            VurgulariTemizle();
            Ray lazer = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit carpisma;

            if (Physics.Raycast(lazer, out carpisma))
            {
                GameObject tiklananObje = carpisma.collider.gameObject;
                string[] parcalar = tiklananObje.name.Split('_');

                if (parcalar.Length == 3 && parcalar[0] == "Kup")
                {
                    int merkezX = int.Parse(parcalar[1]);
                    int merkezY = int.Parse(parcalar[2]);
                    VurguYap(merkezX, merkezY);
                }
            }

            if (Input.GetMouseButtonUp(0))
            {
                YereBirakmayiDene();
            }
        }
        else
        {
            VurgulariTemizle();
            if (fareUcuTakipcisi != null)
            {
                Destroy(fareUcuTakipcisi);
            }
        }
    }

    public void SekliGuncelle()
    {
        SekliBelirle(eldekiKartlar[seciliSlot]);
    }

    void SekliBelirle(int id)
    {
        aktifSekilKordinatlari.Clear();
        if (id == 1) { aktifSekilKordinatlari.Add(new Vector2Int(0, 0)); guncelMaliyet = 1; }
        else if (id == 2) { aktifSekilKordinatlari.Add(new Vector2Int(0, 0)); aktifSekilKordinatlari.Add(new Vector2Int(1, 0)); guncelMaliyet = 2; }
        else if (id == 3) { aktifSekilKordinatlari.Add(new Vector2Int(0, 0)); aktifSekilKordinatlari.Add(new Vector2Int(1, 0)); aktifSekilKordinatlari.Add(new Vector2Int(0, 1)); aktifSekilKordinatlari.Add(new Vector2Int(0, 2)); guncelMaliyet = 4; }
        else if (id == 4) { aktifSekilKordinatlari.Add(new Vector2Int(0, 0)); aktifSekilKordinatlari.Add(new Vector2Int(-1, 0)); aktifSekilKordinatlari.Add(new Vector2Int(1, 0)); aktifSekilKordinatlari.Add(new Vector2Int(0, -1)); guncelMaliyet = 4; }
        else if (id == 5) { aktifSekilKordinatlari.Add(new Vector2Int(0, 0)); aktifSekilKordinatlari.Add(new Vector2Int(-1, 0)); aktifSekilKordinatlari.Add(new Vector2Int(0, -1)); aktifSekilKordinatlari.Add(new Vector2Int(1, -1)); guncelMaliyet = 4; }
        else if (id == 6) { for (int x = -1; x <= 1; x++) { for (int y = -1; y <= 1; y++) { aktifSekilKordinatlari.Add(new Vector2Int(x, y)); } } guncelMaliyet = 6; }
    }

    void SekliDondur()
    {
        for (int i = 0; i < aktifSekilKordinatlari.Count; i++)
        {
            int eskiX = aktifSekilKordinatlari[i].x;
            int eskiY = aktifSekilKordinatlari[i].y;
            aktifSekilKordinatlari[i] = new Vector2Int(eskiY, -eskiX);
        }
    }

    // Şekil ofsetini haritanın eksen yönüne çevirir
    Vector2Int HaritaOfseti(Vector2Int k)
    {
        int x = k.x;
        int y = k.y;
        if (haritaXYDegis) { int t = x; x = y; y = t; }
        if (haritaXTers) x = -x;
        if (haritaYTers) y = -y;
        return new Vector2Int(x, y);
    }

    void VurgulariTemizle()
    {
        foreach (GameObject k in vurgulananKupler)
        {
            if (k.GetComponent<TileClick>().boyandiMi == false)
                k.GetComponent<Renderer>().material = zeminMat;
        }
        vurgulananKupler.Clear();
    }

    void VurguYap(int merkezX, int merkezY)
    {
        List<GameObject> geciciListe = new List<GameObject>();
        foreach (Vector2Int kordinat in aktifSekilKordinatlari)
        {
            Vector2Int o = HaritaOfseti(kordinat);
            int gercekX = merkezX + o.x;
            int gercekY = merkezY + o.y;
            GameObject k = GameObject.Find("Kup_" + gercekX + "_" + gercekY);
            if (k != null && k.GetComponent<TileClick>().boyandiMi == false)
            {
                geciciListe.Add(k);
            }
        }

        if (geciciListe.Count == aktifSekilKordinatlari.Count)
        {
            vurgulananKupler = geciciListe;
            foreach (GameObject k in vurgulananKupler)
            {
                k.GetComponent<Renderer>().material = vurguMat;
            }
        }
    }

    public void YereBirakmayiDene()
    {
        if (vurgulananKupler.Count == aktifSekilKordinatlari.Count && ortakMana >= guncelMaliyet)
        {
            KalicBoya(kirmiziMat);
        }
        else
        {
            VurgulariTemizle();
            surukleniyorMu = false;
            UIGuncelle();
        }

        if (fareUcuTakipcisi != null) Destroy(fareUcuTakipcisi);
    }

    void KalicBoya(Material renk)
    {
        foreach (GameObject k in vurgulananKupler)
        {
            k.GetComponent<Renderer>().material = renk;
            k.GetComponent<TileClick>().boyandiMi = true;
        }
        ortakMana -= guncelMaliyet;

        eldekiKartlar[seciliSlot] = Random.Range(1, 7);
        surukleniyorMu = false;
        UIGuncelle();

        vurgulananKupler.Clear();
    }

    void FareTakipcisiniYenile()
    {
        if (fareUcuTakipcisi != null) Destroy(fareUcuTakipcisi);

        Canvas anaCanvas = Object.FindAnyObjectByType<Canvas>();
        fareUcuTakipcisi = new GameObject("FareTakipEdenSekil");
        fareUcuTakipcisi.transform.SetParent(anaCanvas.transform, false);
        RectTransform anaRect = fareUcuTakipcisi.AddComponent<RectTransform>();
        anaRect.localScale = Vector3.one;
        anaRect.sizeDelta = new Vector2(100, 100);

        // (0,0) bloğu tam fare imlecinin altında durur; haritadaki vurguyla birebir aynı
        foreach (Vector2Int koordinat in aktifSekilKordinatlari)
        {
            GameObject minikBlok = new GameObject("TakipEdenBlok");
            minikBlok.transform.SetParent(fareUcuTakipcisi.transform, false);

            Image img = minikBlok.AddComponent<Image>();
            img.sprite = blokGorseli;
            img.raycastTarget = false;

            RectTransform rect = minikBlok.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(suruklenenBlokBoyutu, suruklenenBlokBoyutu);
            rect.anchoredPosition = new Vector2(
                koordinat.x * suruklenenBlokMesafesi,
                koordinat.y * suruklenenBlokMesafesi);
        }
    }

    void UIGuncelle()
    {
        // Aktif şekli ve maliyeti koru (slot çizimi bunları ezmesin)
        List<Vector2Int> kayitliSekil = new List<Vector2Int>(aktifSekilKordinatlari);
        int kayitliMaliyet = guncelMaliyet;

        for (int i = 0; i < 3; i++)
        {
            foreach (Transform cocuk in kartSlotlari[i])
            {
                Destroy(cocuk.gameObject);
            }

            int kartId = eldekiKartlar[i];

            if (surukleniyorMu && seciliSlot == i)
            {
                OlusturManaYazisi(kartSlotlari[i], kartId);
                continue;
            }

            SekliBelirle(kartId);

            float minX = 0, maxX = 0, minY = 0, maxY = 0;
            foreach (Vector2Int koordinat in aktifSekilKordinatlari)
            {
                if (koordinat.x < minX) minX = koordinat.x;
                if (koordinat.x > maxX) maxX = koordinat.x;
                if (koordinat.y < minY) minY = koordinat.y;
                if (koordinat.y > maxY) maxY = koordinat.y;
            }

            float merkezOffsetX = (minX + maxX) * (slotBlokMesafesi / 2f);
            float merkezOffsetY = (minY + maxY) * (slotBlokMesafesi / 2f);

            foreach (Vector2Int koordinat in aktifSekilKordinatlari)
            {
                GameObject minikBlok = new GameObject("MinikBlok");
                minikBlok.transform.SetParent(kartSlotlari[i], false);

                Image img = minikBlok.AddComponent<Image>();
                img.sprite = blokGorseli;

                RectTransform rect = minikBlok.GetComponent<RectTransform>();
                rect.localScale = Vector3.one;
                rect.sizeDelta = new Vector2(slotBlokBoyutu, slotBlokBoyutu);

                rect.anchoredPosition = new Vector2((koordinat.x * slotBlokMesafesi) - merkezOffsetX, (koordinat.y * slotBlokMesafesi) - merkezOffsetY);
            }

            OlusturManaYazisi(kartSlotlari[i], kartId);
        }

        // Geri yükle
        aktifSekilKordinatlari = kayitliSekil;
        guncelMaliyet = kayitliMaliyet;

        manaYazisi.text = "Kalan Mana: " + ortakMana;
    }

    void OlusturManaYazisi(RectTransform slot, int id)
    {
        int maliyet = 1;
        if (id == 2) maliyet = 2;
        else if (id >= 3 && id <= 5) maliyet = 4;
        else if (id == 6) maliyet = 6;

        GameObject maliyetYazisiObjesi = new GameObject("MaliyetText");
        maliyetYazisiObjesi.transform.SetParent(slot, false);

        TextMeshProUGUI maliyetText = maliyetYazisiObjesi.AddComponent<TextMeshProUGUI>();
        maliyetText.text = maliyet + " Mana";
        maliyetText.fontSize = yaziBoyutu;
        maliyetText.alignment = TextAlignmentOptions.Center;
        maliyetText.color = Color.white;
        maliyetText.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform textRect = maliyetYazisiObjesi.GetComponent<RectTransform>();
        textRect.localScale = Vector3.one;
        textRect.sizeDelta = new Vector2(120, 40);
        textRect.anchoredPosition = new Vector2(0, yaziAsagiKaydirma);
    }
}