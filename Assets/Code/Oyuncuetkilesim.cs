// ============================================================================
// DECKORATE · Oyuncuetkilesim.cs
// Mekanik: Oyuncular arası etkileşim: [F] it, [G] tut/fırlat (fırlatılan altın kart düşürür),
//          [Shift] atıl, [Q] kalkan, [C] şok dalgası.
// Neden:   Sadece kart toplamak sıkıcı olurdu; rakibin kartını çalmak ve onu arenadan atmak
//          oyuncular arasında doğrudan çatışma yaratıyor.
// ============================================================================

using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - Oyuncular arası etkileşim (Oyuncu prefab'ına eklenir)
// [F] = önündeki oyuncuyu it
// [G] = önündeki oyuncuyu tut, tekrar [G] = fırlat (fırlatılan 1 altın kart düşürür)
// [Shift] = ATIL: ileri fırla, çarptığın rakibi it
// [Q] = KALKAN: kısa süre seni iten / tutan / çarpan geri seker ve sersemler
// [C] = ŞOK DALGASI: yere vur, etrafındaki herkesi uzağa savur
public class OyuncuEtkilesim : NetworkBehaviour
{
    public static readonly List<OyuncuEtkilesim> Hepsi = new List<OyuncuEtkilesim>();
    const ulong YOK = ulong.MaxValue;

    [Header("İtme")]
    [SerializeField] float itmeMenzili = 2f;
    [SerializeField] float itmeAcisi = 70f;       // önündeki koni (derece)
    [SerializeField] float itmeGucu = 14f;
    [SerializeField] float itmeSersemlik = 0.4f;
    [SerializeField] float itmeBekleme = 0.7f;    // iki itme arası süre

    [Header("Tutma / Fırlatma")]
    [SerializeField] float tutmaMenzili = 1.8f;
    [SerializeField] float maxTutmaSuresi = 2.5f; // sonra kendiliğinden bırakır
    [SerializeField] float firlatmaGucu = 22f;
    [SerializeField] float firlatmaSersemlik = 1f;

    [Header("Atılma [Shift]")]
    [SerializeField] float atilmaBekleme = 3f;
    [SerializeField] float atilmaCarpmaMenzili = 1.4f;
    [SerializeField] float atilmaCarpmaGucu = 14f;
    [SerializeField] float atilmaPenceresi = 0.35f;  // atıldıktan sonra çarpmanın sayıldığı süre

    [Header("Kalkan [Q]")]
    [SerializeField] float kalkanSuresi = 1.2f;
    [SerializeField] float kalkanBekleme = 6f;
    [SerializeField] float sekmeGucu = 15f;
    [SerializeField] float sekmeSersemlik = 0.9f;

    [Header("Şok Dalgası [C]")]
    [SerializeField] float sokMenzili = 4.5f;
    [SerializeField] float sokGucu = 18f;
    [SerializeField] float sokSersemlik = 0.6f;
    [SerializeField] float sokBekleme = 10f;

    public NetworkVariable<bool> kalkanAcik = new NetworkVariable<bool>(false);

    // Sunucu yazar, herkes okur
    public NetworkVariable<ulong> tutan = new NetworkVariable<ulong>(YOK);     // beni tutan oyuncu
    public NetworkVariable<ulong> tuttugum = new NetworkVariable<ulong>(YOK);  // benim tuttuğum oyuncu

    public bool Tutuluyor => tutan.Value != YOK;
    public bool TutuyorMu => tuttugum.Value != YOK;

    OyuncuHareket hareket;
    float sonItme = -10f;
    float sonItmeYerel = -10f; // sahibinin ekranında bekleme çubuğu için

    // İtme yeniden hazır mı? (0 = yeni ittin, 1 = hazır). HUD'daki İT butonunun dolması için.
    public float ItmeHazirOrani => Mathf.Clamp01((Time.time - sonItmeYerel) / itmeBekleme);

    // Yeni yeteneklerin hazır olma oranları (HUD için, 1 = hazır)
    float sonAtilmaYerel = -100f, sonKalkanYerel = -100f, sonSokYerel = -100f;
    public float AtilmaHazirOrani => Mathf.Clamp01((Time.time - sonAtilmaYerel) / atilmaBekleme);
    public float KalkanHazirOrani => Mathf.Clamp01((Time.time - sonKalkanYerel) / kalkanBekleme);
    public float SokHazirOrani => Mathf.Clamp01((Time.time - sonSokYerel) / sokBekleme);

    // Sunucu tarafı zamanlayıcılar
    float sonAtilma = -100f, sonKalkan = -100f, sonSok = -100f;
    float atilmaPencereBitis, kalkanBitis;
    readonly HashSet<OyuncuEtkilesim> atilmaVurulan = new HashSet<OyuncuEtkilesim>();
    float tutmaBitis;

    OyuncuLobi lobi;

    void Awake()
    {
        hareket = GetComponent<OyuncuHareket>();
        lobi = GetComponent<OyuncuLobi>();
    }

    // Tutma süresinin ne kadarı kaldı (1 = yeni tuttu, 0 = bırakmak üzere). Herkes kendi saatine göre hesaplar.
    float tutmaBasladi = -1f;
    public float TutmaKalanOrani => (Tutuluyor || TutuyorMu) && tutmaBasladi >= 0f
        ? Mathf.Clamp01(1f - (Time.time - tutmaBasladi) / maxTutmaSuresi)
        : 0f;

    void TutmaDegisti(ulong eski, ulong yeni)
    {
        if (yeni != YOK) tutmaBasladi = Time.time;
    }

    public override void OnNetworkSpawn()
    {
        Hepsi.Add(this);
        tutan.OnValueChanged += TutmaDegisti;
        tuttugum.OnValueChanged += TutmaDegisti;
    }

    public override void OnNetworkDespawn()
    {
        Hepsi.Remove(this);
        tutan.OnValueChanged -= TutmaDegisti;
        tuttugum.OnValueChanged -= TutmaDegisti;
        if (!IsServer) return;

        // Oyundan çıkan biri varsa tutma bağlantısını temizle
        var tutulan = Bul(tuttugum.Value);
        if (tutulan != null) tutulan.tutan.Value = YOK;
        var tutanO = Bul(tutan.Value);
        if (tutanO != null) tutanO.tuttugum.Value = YOK;
    }

    // ---------------- Girdi (sahibi) + sunucu kontrolü ----------------
    void Update()
    {
        if (IsServer) SunucuKontrol();

        if (!IsOwner || !OyunDurumu.Oynaniyor || OyunDurumu.BlokModu) return; // blok modunda itme/tutma yok
        if (Tutuluyor || (hareket != null && hareket.Sersem)) return;

        var k = Keyboard.current;
        if (k == null) return;

        if (k.fKey.wasPressedThisFrame && !TutuyorMu && ItmeHazirOrani >= 1f)
        {
            sonItmeYerel = Time.time;
            ItRpc();
        }
        if (k.gKey.wasPressedThisFrame)
        {
            if (TutuyorMu) FirlatRpc();
            else TutRpc();
        }

        // [Shift] ATIL
        if ((k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame) && !TutuyorMu && AtilmaHazirOrani >= 1f)
        {
            sonAtilmaYerel = Time.time;
            hareket?.Atil();
            AtilRpc();
        }
        // [Q] KALKAN
        if (k.qKey.wasPressedThisFrame && !TutuyorMu && KalkanHazirOrani >= 1f)
        {
            sonKalkanYerel = Time.time;
            KalkanRpc();
        }
        // [C] ŞOK DALGASI
        if (k.cKey.wasPressedThisFrame && !TutuyorMu && SokHazirOrani >= 1f)
        {
            sonSokYerel = Time.time;
            SokRpc();
        }
    }

    void LateUpdate() => KalkanGorseliniGuncelle();

    // SADECE SUNUCU: yeni tur için tutmaları bırak (parti)
    public void SunucuSifirla()
    {
        tuttugum.Value = YOK;
        tutan.Value = YOK;
        kalkanAcik.Value = false;
        atilmaPencereBitis = 0f;
        sonAtilma = sonKalkan = sonSok = -100f;
        BeklemeleriSifirlaRpc();
    }

    [Rpc(SendTo.Owner)]
    void BeklemeleriSifirlaRpc() { sonItmeYerel = sonAtilmaYerel = sonKalkanYerel = sonSokYerel = -100f; }

    void SunucuKontrol()
    {
        // Kalkanın süresi doldu mu
        if (kalkanAcik.Value && Time.time > kalkanBitis) kalkanAcik.Value = false;

        // Atılırken çarptığım rakipleri it (kalkanlıysa ben sekerim)
        if (Time.time < atilmaPencereBitis) AtilmaCarpmalari();

        if (!TutuyorMu) return;
        if (OyunDurumu.Durdu) { tutmaBitis += Time.deltaTime; return; } // duraklatmada süre işlemesin

        // Çok uzun tuttuysa hafifçe bırak (altın düşmez)
        if (Time.time > tutmaBitis)
            Birak(Yatay(transform.forward) * 6f, 0.3f, false);
    }

    // ---------------- Sunucu RPC'leri ----------------
    [Rpc(SendTo.Server)]
    void ItRpc()
    {
        if (!OyunDurumu.Oynaniyor || Tutuluyor || TutuyorMu) return;
        if (Time.time < sonItme + itmeBekleme) return;
        sonItme = Time.time;

        var hedef = OndekiOyuncu(itmeMenzili);
        if (hedef == null) return;
        if (hedef.kalkanAcik.Value) { Sektir(hedef); return; } // kalkana ittim: ben sekerim

        Vector3 yon = Yatay(hedef.transform.position - transform.position);
        hedef.ItildinRpc(yon * itmeGucu, itmeSersemlik);
        OyunDurumu.HerkeseCal(OyunSesi.Tur.It, hedef.transform.position);
    }

    [Rpc(SendTo.Server)]
    void TutRpc()
    {
        if (!OyunDurumu.Oynaniyor || Tutuluyor || TutuyorMu) return;

        var hedef = OndekiOyuncu(tutmaMenzili);
        if (hedef == null || hedef.TutuyorMu) return;
        if (hedef.kalkanAcik.Value) { Sektir(hedef); return; } // kalkanlıyı tutamazsın

        hedef.tutan.Value = NetworkObjectId;
        tuttugum.Value = hedef.NetworkObjectId;
        tutmaBitis = Time.time + maxTutmaSuresi;
        OyunDurumu.HerkeseCal(OyunSesi.Tur.Tut, hedef.transform.position);
    }

    [Rpc(SendTo.Server)]
    void FirlatRpc()
    {
        if (!TutuyorMu) return;
        OyunDurumu.HerkeseCal(OyunSesi.Tur.Firlat, transform.position);
        Birak(Yatay(transform.forward) * firlatmaGucu, firlatmaSersemlik, true);
    }

    // ---------------- Yeni yetenekler (sunucu) ----------------
    bool YetenekKullanabilir => OyunDurumu.Oynaniyor && !OyunDurumu.BlokModu && !Tutuluyor && !TutuyorMu;

    [Rpc(SendTo.Server)]
    void AtilRpc()
    {
        if (!YetenekKullanabilir || Time.time < sonAtilma + atilmaBekleme - 0.2f) return;
        sonAtilma = Time.time;
        atilmaPencereBitis = Time.time + atilmaPenceresi;
        atilmaVurulan.Clear();
        OyunDurumu.HerkeseCal(OyunSesi.Tur.Atil, transform.position);
    }

    void AtilmaCarpmalari()
    {
        foreach (var o in Hepsi)
        {
            if (o == this || !o.IsSpawned || o.Tutuluyor || atilmaVurulan.Contains(o)) continue;
            if (o.transform.position.y < 0.3f || OyuncuLobi.AyniTakim(lobi, o.lobi)) continue;
            Vector3 fark = o.transform.position - transform.position; fark.y = 0f;
            if (fark.magnitude > atilmaCarpmaMenzili) continue;

            atilmaVurulan.Add(o);
            if (o.kalkanAcik.Value) { Sektir(o); atilmaPencereBitis = 0f; return; }
            o.ItildinRpc(Yatay(fark) * atilmaCarpmaGucu, itmeSersemlik + 0.1f);
            OyunDurumu.HerkeseCal(OyunSesi.Tur.It, o.transform.position);
        }
    }

    [Rpc(SendTo.Server)]
    void KalkanRpc()
    {
        if (!YetenekKullanabilir || Time.time < sonKalkan + kalkanBekleme - 0.2f) return;
        sonKalkan = Time.time;
        kalkanBitis = Time.time + kalkanSuresi;
        kalkanAcik.Value = true;
        OyunDurumu.HerkeseCal(OyunSesi.Tur.Kalkan, transform.position);
    }

    [Rpc(SendTo.Server)]
    void SokRpc()
    {
        if (!YetenekKullanabilir || Time.time < sonSok + sokBekleme - 0.2f) return;
        sonSok = Time.time;

        foreach (var o in Hepsi)
        {
            if (o == this || !o.IsSpawned || o.Tutuluyor || o.kalkanAcik.Value) continue; // kalkan şoku da durdurur
            if (o.transform.position.y < 0.3f || OyuncuLobi.AyniTakim(lobi, o.lobi)) continue;
            Vector3 fark = o.transform.position - transform.position; fark.y = 0f;
            float d = fark.magnitude;
            if (d > sokMenzili) continue;

            // Yakındakiler daha uzağa uçar
            float guc = Mathf.Lerp(sokGucu, sokGucu * 0.55f, d / sokMenzili);
            o.ItildinRpc(Yatay(fark) * guc, sokSersemlik);

            // Birini tutan şok yerse tuttuğunu bırakır
            if (o.TutuyorMu) o.Birak(Vector3.zero, 0.2f, false);
        }
        OyunDurumu.HerkeseCal(OyunSesi.Tur.Sok, transform.position);
        SokEfektiRpc(transform.position);
    }

    // Kalkana çarpan (saldıran) geri seker ve sersemler
    void Sektir(OyuncuEtkilesim kalkanli)
    {
        Vector3 yon = Yatay(transform.position - kalkanli.transform.position);
        ItildinRpc(yon * sekmeGucu, sekmeSersemlik);
        OyunDurumu.HerkeseCal(OyunSesi.Tur.KalkanSekme, kalkanli.transform.position);
    }

    // ---------------- Görseller (herkeste) ----------------
    Transform kalkanGorsel;
    readonly List<Transform> kalkanParcalari = new List<Transform>();
    const int KALKAN_PARCA = 12;

    Material GovdeMateryali()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r.gameObject.name != "IsimEtiketi" && r.gameObject.name != "BenimHalkam" && r.gameObject.name != "KalkanParca")
                return r.sharedMaterial;
        return null;
    }

    static void Parlat(Renderer r, Material temel, Color renk)
    {
        if (temel != null) r.sharedMaterial = temel; // aynı shader: build'de mor çıkmasın
        r.material.color = renk;
        r.material.EnableKeyword("_EMISSION");
        r.material.SetColor("_EmissionColor", renk * 0.9f);
    }

    // Kalkan: oyuncunun etrafında dönen parlak enerji küpleri
    void KalkanGorseliniGuncelle()
    {
        bool acik = kalkanAcik.Value && !OyunDurumu.BlokModu;
        if (!acik && kalkanGorsel == null) return;

        if (kalkanGorsel == null)
        {
            kalkanGorsel = new GameObject("Kalkan").transform;
            kalkanGorsel.SetParent(transform, false);
            var mat = GovdeMateryali();
            for (int i = 0; i < KALKAN_PARCA; i++)
            {
                var kup = GameObject.CreatePrimitive(PrimitiveType.Cube);
                kup.name = "KalkanParca";
                Destroy(kup.GetComponent<Collider>());
                kup.transform.SetParent(kalkanGorsel, false);
                kup.transform.localScale = Vector3.one * 0.2f;
                Parlat(kup.GetComponent<Renderer>(), mat, new Color(0.55f, 0.95f, 1f));
                kalkanParcalari.Add(kup.transform);
            }
        }

        kalkanGorsel.gameObject.SetActive(acik);
        if (!acik) return;

        float t = Time.time;
        for (int i = 0; i < kalkanParcalari.Count; i++)
        {
            float a = i * Mathf.PI * 2f / KALKAN_PARCA + t * 5f;
            float y = (i % 2 == 0 ? 0.3f : 1.1f) + Mathf.Sin(t * 7f + i) * 0.25f;
            kalkanParcalari[i].localPosition = new Vector3(Mathf.Cos(a) * 1.05f, y - 0.5f, Mathf.Sin(a) * 1.05f);
            kalkanParcalari[i].localRotation = Quaternion.Euler(t * 300f, t * 200f + i * 30f, 0f);
            kalkanParcalari[i].localScale = Vector3.one * (0.18f + Mathf.Abs(Mathf.Sin(t * 9f + i)) * 0.08f);
        }
    }

    // Şok dalgası: yerde hızla büyüyen parlak halka
    [Rpc(SendTo.Everyone)]
    void SokEfektiRpc(Vector3 merkez) => StartCoroutine(SokAnimasyonu(merkez));

    System.Collections.IEnumerator SokAnimasyonu(Vector3 merkez)
    {
        var mat = GovdeMateryali();
        var halkalar = new List<(Transform t, Material m, float gecikme)>();
        for (int i = 0; i < 2; i++)
        {
            var disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disk.name = "SokDalgasi";
            Destroy(disk.GetComponent<Collider>());
            var r = disk.GetComponent<Renderer>();
            Parlat(r, mat, i == 0 ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.45f, 0.3f));
            disk.transform.position = new Vector3(merkez.x, 0.06f + i * 0.02f, merkez.z);
            disk.transform.localScale = Vector3.zero;
            halkalar.Add((disk.transform, r.material, i * 0.08f));
        }

        float sure = 0.45f, gecen = 0f;
        while (gecen < sure + 0.1f)
        {
            gecen += Time.deltaTime;
            foreach (var (t, m, gec) in halkalar)
            {
                float x = Mathf.Clamp01((gecen - gec) / sure);
                float cap = Mathf.Lerp(0.3f, sokMenzili * 2f, 1f - (1f - x) * (1f - x));
                t.localScale = new Vector3(cap, 0.03f * (1f - x) + 0.005f, cap);
            }
            yield return null;
        }
        foreach (var h in halkalar) if (h.t != null) Destroy(h.t.gameObject);
    }

    // Sadece sunucu
    void Birak(Vector3 hiz, float sersemlik, bool altinDusur)
    {
        var hedef = Bul(tuttugum.Value);
        tuttugum.Value = YOK;
        if (hedef == null) return;

        hedef.tutan.Value = YOK;
        hedef.ItildinRpc(hiz, sersemlik);
        if (altinDusur) hedef.AltinDusur();
    }

    // Sadece sunucu: fırlatılan oyuncu 1 altın kart düşürür, herkes kapabilir
    void AltinDusur()
    {
        var envanter = GetComponent<OyuncuKartlar>();
        if (envanter == null || envanter.altinKart.Value <= 0) return;

        envanter.altinKart.Value--;
        KartSpawner.Instance?.KartBirak(transform.position, Renkler.ALTIN);
        OyunDurumu.HerkeseCal(OyunSesi.Tur.AltinSacil, transform.position);
    }

    // Sahibi çağırır: haritadan düştüm
    // Ceza: elindeki altın kartlar arenanın rastgele yerlerine saçılır (en fazla 5)
    [Rpc(SendTo.Server)]
    public void DustumRpc()
    {
        if (TutuyorMu) Birak(Vector3.zero, 0f, false); // birini tutuyorsan o da kurtulur (ya da düşer 😄)

        var envanter = GetComponent<OyuncuKartlar>();
        if (envanter == null || envanter.altinKart.Value <= 0) return;

        int adet = Mathf.Min(envanter.altinKart.Value, 5);
        envanter.altinKart.Value = 0;
        OyunDurumu.HerkeseCal(OyunSesi.Tur.AltinSacil, Vector3.zero); // altınlar arenanın ortasına saçılıyor

        for (int i = 0; i < adet; i++)
        {
            var nokta = new Vector3(Random.Range(-8f, 8f), 2f, Random.Range(-13f, 13f));
            KartSpawner.Instance?.KartBirak(nokta, Renkler.ALTIN);
        }
    }

    // Sahibi çağırır: kenardan uçtum, düşmeye başladım -> herkes ıslığı duysun
    [Rpc(SendTo.Server)]
    public void DusmeBasladiRpc() => OyunDurumu.HerkeseCal(OyunSesi.Tur.Dusme, transform.position);

    // Sunucudan, itilen oyuncunun sahibine gider (hareketi o kontrol ediyor)
    [Rpc(SendTo.Owner)]
    void ItildinRpc(Vector3 hiz, float sersemlik)
    {
        if (hareket != null) hareket.ItmeUygula(hiz, sersemlik);
    }

    // ---------------- Yardımcılar ----------------
    // Tutuluyorsam, tutanın önünde havada durmam gereken yer
    public bool TutulmaKonumu(out Vector3 konum)
    {
        konum = default;
        if (!Tutuluyor) return false;
        var t = Bul(tutan.Value);
        if (t == null) return false;
        konum = t.transform.position + t.transform.forward * 1.1f + Vector3.up * 1.3f;
        return true;
    }

    OyuncuEtkilesim OndekiOyuncu(float menzil)
    {
        OyuncuEtkilesim enYakin = null;
        float enKisa = menzil;

        foreach (var o in Hepsi)
        {
            if (o == this || !o.IsSpawned || o.Tutuluyor) continue;
            if (o.transform.position.y < 0.3f) continue; // düşmekte olanı tutamazsın
            if (OyuncuLobi.AyniTakim(lobi, o.lobi)) continue; // 2v2: takım arkadaşını itemez, tutamazsın

            Vector3 fark = o.transform.position - transform.position;
            fark.y = 0f;
            float mesafe = fark.magnitude;
            if (mesafe > enKisa) continue;
            if (Vector3.Angle(Yatay(transform.forward), fark) > itmeAcisi) continue;

            enKisa = mesafe;
            enYakin = o;
        }
        return enYakin;
    }

    OyuncuEtkilesim Bul(ulong id)
    {
        if (id == YOK || NetworkManager == null) return null;
        return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no)
            ? no.GetComponent<OyuncuEtkilesim>()
            : null;
    }

    static Vector3 Yatay(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
    }
}
