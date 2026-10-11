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
        if (OyunDurumu.GeriSayimda || OyunDurumu.Durdu) return;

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
        Vector3 hedef = transform.position;
        hedef.y = Mathf.Max(hedef.y, 0f); // düşerken kamera aşağı inmesin, düşüşü izle

        // Kamera yumuşakça takip etsin (sert yapışmasın)
        kamera.transform.position = Vector3.SmoothDamp(kamera.transform.position, hedef + kameraOfset,
                                                       ref kameraHiz, 0.12f);
        kamera.transform.rotation = Quaternion.LookRotation(-kameraOfset.normalized + Vector3.up * 0.05f);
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
