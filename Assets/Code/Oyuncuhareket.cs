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

    public bool Sersem => Time.time < sersemBitis;
    public bool Dustu => dogmaZamani > 0f;

    public override void OnNetworkSpawn()
    {
        var r = GetComponentInChildren<Renderer>();
        if (r != null) r.material.color = Renkler.Al(Renkler.OyuncuRengi(OwnerClientId));

        etkilesim = GetComponent<OyuncuEtkilesim>();
        netTransform = GetComponent<NetworkTransform>();
        if (IsOwner) kamera = Camera.main;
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
        if (OyunDurumu.GeriSayimda || OyunDurumu.Durdu) return;

        // Düştüysem süre dolunca doğma noktamda yeniden doğarım
        if (Dustu)
        {
            if (Time.time >= dogmaZamani) YenidenDog();
            return;
        }

        // Birisi beni tutuyorsa onun önünde havada dururum
        if (etkilesim != null && etkilesim.TutulmaKonumu(out var tutulmaYeri))
        {
            transform.position = tutulmaYeri;
            dikeyHiz = 0f;
            return;
        }

        Vector3 p = transform.position;
        bool havada = p.y <= yerY - 0.5f || dikeyHiz < 0f; // zaten düşmeye başladıysam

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
            // Arenanın dışındayım: düşüyorum!
            dikeyHiz -= yerCekimi * Time.deltaTime;
            p.y += dikeyHiz * Time.deltaTime;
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

        // Teleport: diğer ekranlarda haritanın altından kayarak gelmesin, direkt ışınlansın
        if (netTransform != null) netTransform.Teleport(dogma, transform.rotation, transform.localScale);
        else transform.position = dogma;
    }

    void LateUpdate()
    {
        if (!IsOwner || kamera == null) return;
        Vector3 hedef = transform.position;
        hedef.y = Mathf.Max(hedef.y, 0f); // düşerken kamera aşağı inmesin, düşüşü izle
        kamera.transform.position = hedef + kameraOfset;
        kamera.transform.LookAt(transform.position);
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