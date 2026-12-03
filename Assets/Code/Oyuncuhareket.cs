// ============================================================================
// DECKORATE · Oyuncuhareket.cs
// Mekanik: 3D karakter hareketi, atılma (dash), itilme/fırlatılma, haritadan düşüp yeniden doğma ve
//          takip kamerası.
// Neden:   Parti oyunu hissi için fiziksel, kaotik ama kontrol edilebilir bir hareket; her oyuncu
//          kendi hareketini sahip (owner) olarak yönetir.
// ============================================================================

using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - 3D hareket + itilme/fırlatılma + haritadan düşme + takip kamerası
public class OyuncuHareket : NetworkBehaviour
{
    [SerializeField] float hiz = 6f;
    [SerializeField] float tutarkenHizCarpani = 0.6f;      // birini taşırken yavaşla
    [SerializeField] float itmeSurtunmesi = 25f;           // itilince ne kadar çabuk durur
    [SerializeField] float yerY = 1f;

    [Header("Harita / Düşme")]
    [SerializeField] Vector2 arenaYariBoyut = new Vector2(10f, 15f); // arena 20x30
    [SerializeField] float yerCekimi = 30f;
    [SerializeField] float olumYuksekligi = -12f;          // bunun altına inince düştün sayılır
    [SerializeField] float yenidenDogmaSuresi = 1.5f;

    [SerializeField] Vector3 kameraOfset = new Vector3(0f, 16f, -9f);

    Camera kamera;
    OyuncuEtkilesim etkilesim;
    NetworkTransform netTransform;
    Vector3 itme;
    float dikeyHiz;
    float sersemBitis;
    float rakipEtkisiBitis;
    float dogmaZamani = -1f; // > 0 ise düştüm, bu zamanda yeniden doğacağım

    // Atılma (dash): kendi hareketim, haritadan düşürmez
    [SerializeField] float atilmaHizi = 21f;
    [SerializeField] float atilmaSuresi = 0.22f;
    float atilmaBitis;
    Vector3 atilmaYon;
    public bool Atiliyor => Time.time < atilmaBitis;

    // OyuncuEtkilesim çağırır (sahibi): baktığım yöne hızla atıl
    public void Atil()
    {
        var f = transform.forward; f.y = 0f;
        atilmaYon = f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
        atilmaBitis = Time.time + atilmaSuresi;
    }

    // Görsel animasyonlar (sahibi yapar, NetworkTransform herkese gönderir)
    Vector3 ilkOlcek = Vector3.one;
    float popBitis = -1f;              // yeniden doğunca "pıt" diye büyüme
    const float POP_SURESI = 0.4f;
    const float KAYBOLMA_DERINLIGI = 7f; // zeminin bu kadar altına inince tamamen küçülüp kaybolur

    public bool Sersem => Time.time < sersemBitis;
    public bool Dustu => dogmaZamani > 0f;

    public override void OnNetworkSpawn()
    {
        // Karakterin rengini artık OyuncuLobi veriyor (2v2'de takım rengi)
        etkilesim = GetComponent<OyuncuEtkilesim>();
        netTransform = GetComponent<NetworkTransform>();
        if (transform.localScale.sqrMagnitude > 0.01f) ilkOlcek = transform.localScale;
        if (IsOwner)
        {
            kamera = Camera.main;
            if (kamera != null)
            {
                // Arka plan: menüyle aynı koyu lacivert (gri boşluk görünmesin)
                kamera.clearFlags = CameraClearFlags.SolidColor;
                kamera.backgroundColor = new Color(0.09f, 0.11f, 0.22f);
                kamera.transform.position = transform.position + kameraOfset;
                kamera.transform.LookAt(transform.position);
            }
            BenimHalkamiOlustur();
        }
    }

    // OyuncuEtkilesim çağırır: itildim ya da fırlatıldım
    public void ItmeUygula(Vector3 itmeHizi, float sersemlik)
    {
        itme = itmeHizi;
        sersemBitis = Time.time + sersemlik;
        rakipEtkisiBitis = Time.time + sersemlik + 0.5f; // bu süre boyunca kenardan düşebilirim
    }

    // Bir rakip beni itti / fırlattı / bıraktı mı? (sadece o zaman haritadan düşebilirim)
    bool RakipEtkisinde => itme.sqrMagnitude > 0.01f || Time.time < rakipEtkisiBitis;

    void Update()
    {
        if (!IsOwner) return;
        PopAnimasyonu();
        if (OyunDurumu.GeriSayimda || OyunDurumu.Durdu || OyunDurumu.Bitti) return;
        if (OyunDurumu.BlokModu) return; // blok modunda karakter yürümez

        // Düştüysem görünmezim, süre dolunca doğma noktamda yeniden doğarım
        if (Dustu)
        {
            transform.localScale = Vector3.zero;
            if (Time.time >= dogmaZamani) YenidenDog();
            return;
        }

        // Birisi beni tutuyorsa onun önünde havada çırpınırım
        if (etkilesim != null && etkilesim.TutulmaKonumu(out var tutulmaYeri))
        {
            // Süre azaldıkça daha çok çırpın (kurtulmak üzere olduğunu herkes görsün)
            float oran = etkilesim.TutmaKalanOrani;
            float siddet = Mathf.Lerp(0.22f, 0.06f, oran);
            float t = Time.time;
            transform.position = tutulmaYeri + new Vector3(Mathf.Sin(t * 23f) * siddet,
                                                           Mathf.Abs(Mathf.Sin(t * 11f)) * siddet, 0f);
            transform.rotation = Quaternion.Euler(Mathf.Sin(t * 13f) * 15f, transform.eulerAngles.y,
                                                  Mathf.Sin(t * 19f) * Mathf.Lerp(40f, 15f, oran));
            dikeyHiz = 0f;
            return;
        }

        Vector3 p = transform.position;
        bool havada = p.y <= yerY - 0.5f || dikeyHiz < 0f; // zaten düşmeye başladıysam

        // Yerdeyken dik dur (tutulurken ya da düşerken yamulduysa düzelsin)
        if (!havada) transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        // İtilme / fırlatılma: yerdeyken sürtünmeyle yavaşlar, havadayken hızı korur
        if (itme.sqrMagnitude > 0.01f)
        {
            p += itme * Time.deltaTime;
            if (!havada) itme = Vector3.MoveTowards(itme, Vector3.zero, itmeSurtunmesi * Time.deltaTime);
        }
        else itme = Vector3.zero;

        // Atılma: kısa ve çok hızlı ileri hareket
        if (Atiliyor && !havada) p += atilmaYon * atilmaHizi * Time.deltaTime;

        // Normal yürüme (sersemken ya da havadayken yürüyemez)
        if (!Sersem && !havada)
        {
            var k = Keyboard.current;
            if (k != null)
            {
                Vector3 yon = Vector3.zero;
                if (k.wKey.isPressed) yon.z += 1;
                if (k.sKey.isPressed) yon.z -= 1;
                if (k.aKey.isPressed) yon.x -= 1;
                if (k.dKey.isPressed) yon.x += 1;

                if (yon != Vector3.zero)
                {
                    yon.Normalize();
                    float carpan = etkilesim != null && etkilesim.TutuyorMu ? tutarkenHizCarpani : 1f;
                    p += yon * hiz * carpan * Time.deltaTime;
                    transform.forward = yon;
                }
            }
        }

        // Sınır kontrolü: kendi yürüyüşümle kenardan düşmem,
        // ama bir rakip itti ya da fırlattıysa düşerim
        bool sinirIcinde = Mathf.Abs(p.x) <= arenaYariBoyut.x && Mathf.Abs(p.z) <= arenaYariBoyut.y;
        if (!havada && !sinirIcinde)
        {
            if (RakipEtkisinde)
            {
                havada = true; // rakip yüzünden kenardan çıktım: düş!
                etkilesim?.DusmeBasladiRpc(); // düşme ıslığı
            }
            else
            {
                p.x = Mathf.Clamp(p.x, -arenaYariBoyut.x, arenaYariBoyut.x);
                p.z = Mathf.Clamp(p.z, -arenaYariBoyut.y, arenaYariBoyut.y);
            }
        }

        if (!havada)
        {
            // Fırlatıldıktan sonra yavaşça yere in
            p.y = Mathf.MoveTowards(p.y, yerY, 8f * Time.deltaTime);
            dikeyHiz = 0f;
        }
        else
        {
            // Arenanın dışındayım: düşüyorum! Dönerek küçülüp kaybolurum.
            dikeyHiz -= yerCekimi * Time.deltaTime;
            p.y += dikeyHiz * Time.deltaTime;

            transform.Rotate(new Vector3(260f, 540f, 180f) * Time.deltaTime, Space.World);
            float derinlik = Mathf.Clamp01((yerY - p.y) / KAYBOLMA_DERINLIGI);
            transform.localScale = ilkOlcek * (1f - derinlik * derinlik);
        }

        transform.position = p;

        if (p.y < olumYuksekligi)
        {
            dogmaZamani = Time.time + yenidenDogmaSuresi;
            etkilesim?.DustumRpc(); // sunucu ceza versin (altınlar arenaya saçılır)
        }
    }

    void YenidenDog()
    {
        dogmaZamani = -1f;
        itme = Vector3.zero;
        atilmaBitis = 0f;
        dikeyHiz = 0f;
        sersemBitis = Time.time + 0.5f;

        Vector3 dogma = OyuncuSpawner.Instance != null
            ? OyuncuSpawner.Instance.DogmaNoktasi(OwnerClientId)
            : new Vector3(0f, yerY, 0f);

        // Teleport: diğer ekranlarda haritanın altından kayarak gelmesin, direkt ışınlansın.
        // Sıfır boyutta doğup "pıt" diye büyüyerek ortaya çıkar.
        var dik = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        if (netTransform != null) netTransform.Teleport(dogma, dik, Vector3.zero);
        else { transform.SetPositionAndRotation(dogma, dik); transform.localScale = Vector3.zero; }
        popBitis = Time.time + POP_SURESI;
    }

    // Sunucu çağırır (parti yeni tur): doğma noktasına ışınlan
    [Rpc(SendTo.Owner)]
    public void BaslangicaDonRpc() => YenidenDog();

    void PopAnimasyonu()
    {
        if (popBitis < 0f) return;
        float t = Mathf.Clamp01(1f - (popBitis - Time.time) / POP_SURESI);
        const float c1 = 1.70158f, c3 = c1 + 1f; // ease-out-back: biraz büyüyüp yerine oturur
        float s = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        transform.localScale = ilkOlcek * Mathf.Max(0f, s);
        if (t >= 1f) { transform.localScale = ilkOlcek; popBitis = -1f; }
    }

    Vector3 kameraHiz;

    void LateUpdate()
    {
        if (!IsOwner || kamera == null) return;

        // Blok modunda kamera sabit: bütün tahtayı yukarıdan görür
        if (OyunDurumu.BlokModu)
        {
            BlokKamerasiniHesapla(out var hedefKonum, out var hedefDonus);
            kamera.transform.position = Vector3.SmoothDamp(kamera.transform.position, hedefKonum, ref kameraHiz, 0.3f);
            kamera.transform.rotation = Quaternion.Slerp(kamera.transform.rotation, hedefDonus,
                1f - Mathf.Exp(-6f * Time.deltaTime));
            return;
        }
        Vector3 hedef = transform.position;
        hedef.y = Mathf.Max(hedef.y, 0f); // düşerken kamera aşağı inmesin, düşüşü izle

        // Kamera yumuşakça takip etsin (sert yapışmasın)
        kamera.transform.position = Vector3.SmoothDamp(kamera.transform.position, hedef + kameraOfset,
                                                       ref kameraHiz, 0.12f);
        kamera.transform.rotation = Quaternion.LookRotation(-kameraOfset.normalized + Vector3.up * 0.05f);
    }

    // ---------------- Blok modu kamerası ----------------
    // Tahtanın TAMAMI ekranın sol paneli ve üst skor çubuğu dışında kalan boşluğa sığsın diye
    // kamerayı hesaplar. Ekran boyutu değişince yeniden hesaplanır.
    [SerializeField, Range(45f, 89f)] float blokKameraAcisi = 68f;               // 90 = tam tepeden
    [SerializeField] Rect blokEkranAlani = new Rect(0.35f, 0.09f, 0.62f, 0.76f);  // tahtanın sığacağı ekran bölgesi (0-1)

    Vector3 blokKamKonum; Quaternion blokKamDonus;
    int blokKamEn = -1, blokKamBoy = -1;
    float blokKamFov = -1f;

    void BlokKamerasiniHesapla(out Vector3 konum, out Quaternion donus)
    {
        var grid = BoyaGrid.Instance;
        if (grid == null) { konum = new Vector3(0f, 31f, -9f); donus = Quaternion.Euler(70f, 0f, 0f); return; }

        if (Screen.width == blokKamEn && Screen.height == blokKamBoy && Mathf.Approximately(kamera.fieldOfView, blokKamFov))
        { konum = blokKamKonum; donus = blokKamDonus; return; }
        blokKamEn = Screen.width; blokKamBoy = Screen.height; blokKamFov = kamera.fieldOfView;

        // Tahtanın dört köşesi (+ kenar payı)
        float h = grid.HucreBoyutu, pay = h * 0.8f;
        Vector3 a = grid.HucreDunya(0, 0) - new Vector3(h * 0.5f + pay, 0f, h * 0.5f + pay);
        Vector3 b = grid.HucreDunya(grid.Genislik - 1, grid.Yukseklik - 1) + new Vector3(h * 0.5f + pay, 0f, h * 0.5f + pay);
        var koseler = new[] { new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, a.z), new Vector3(a.x, 0f, b.z), new Vector3(b.x, 0f, b.z) };
        Vector3 merkez = (a + b) * 0.5f; merkez.y = 0f;

        donus = Quaternion.Euler(blokKameraAcisi, 0f, 0f);
        Vector3 ileri = donus * Vector3.forward, sag = donus * Vector3.right, yukari = donus * Vector3.up;

        // Geçici olarak kamerayı oynatıp köşelerin ekrandaki yerine bakarak birkaç adımda sığdır
        var eskiKonum = kamera.transform.position; var eskiDonus = kamera.transform.rotation;
        kamera.transform.rotation = donus;
        float mesafe = 40f; Vector2 kaydir = Vector2.zero;
        Vector2 hedefMerkez = blokEkranAlani.center;
        for (int i = 0; i < 12; i++)
        {
            kamera.transform.position = merkez - ileri * mesafe + sag * kaydir.x + yukari * kaydir.y;
            Vector2 min = new Vector2(9f, 9f), max = new Vector2(-9f, -9f);
            foreach (var k in koseler)
            {
                Vector3 v = kamera.WorldToViewportPoint(k);
                min = Vector2.Min(min, v); max = Vector2.Max(max, v);
            }
            Vector2 boyut = max - min;
            float oran = Mathf.Max(boyut.x / blokEkranAlani.width, boyut.y / blokEkranAlani.height);
            mesafe *= Mathf.Lerp(1f, oran, 0.8f);
            // Görüntünün merkezini hedef bölgenin merkezine kaydır (ekrandaki farkı dünya birimine çevir)
            Vector2 fark = (min + max) * 0.5f - hedefMerkez;
            float yukseklikBirim = 2f * mesafe * Mathf.Tan(kamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            kaydir += new Vector2(fark.x * yukseklikBirim * kamera.aspect, fark.y * yukseklikBirim) * 0.9f;
        }
        konum = merkez - ileri * mesafe + sag * kaydir.x + yukari * kaydir.y;
        kamera.transform.position = eskiKonum; kamera.transform.rotation = eskiDonus;

        blokKamKonum = konum; blokKamDonus = donus;
    }

    // Kendi karakterinin altında beyaz bir halka: kalabalıkta kendini hemen bul
    void BenimHalkamiOlustur()
    {
        var govde = GetComponentInChildren<Renderer>();
        var halka = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(halka.GetComponent<Collider>());
        halka.name = "BenimHalkam";
        halka.transform.SetParent(transform, false);
        halka.transform.localPosition = new Vector3(0f, -0.97f, 0f);
        halka.transform.localScale = new Vector3(1.6f, 0.01f, 1.6f);

        var r = halka.GetComponent<Renderer>();
        if (govde != null) r.sharedMaterial = govde.sharedMaterial; // aynı shader, build'de mor çıkmasın
        r.material.color = new Color(1f, 1f, 1f, 1f);
        r.material.EnableKeyword("_EMISSION");
        r.material.SetColor("_EmissionColor", new Color(0.6f, 0.6f, 0.6f));
    }

    // ---------------- Test arayüzü ----------------
    GUIStyle stil;
    void OnGUI()
    {
        if (!IsOwner || !Dustu) return;
        stil ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, richText = true };
        stil.fontSize = Mathf.RoundToInt(Screen.height / 10f);

        float kalan = Mathf.Max(0f, dogmaZamani - Time.time);
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height),
            $"<color=#f55><b>{Dil.T("dustun")}</b></color>\n<size={stil.fontSize / 3}>{Dil.T("yeniden_doguyorsun", kalan.ToString("0.0"))}</size>", stil);
    }
}
