using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - Oyuncular arası etkileşim (Oyuncu prefab'ına eklenir)
// [F] = önündeki oyuncuyu it
// [G] = önündeki oyuncuyu tut, tekrar [G] = fırlat (fırlatılan 1 altın kart düşürür)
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

    // Sunucu yazar, herkes okur
    public NetworkVariable<ulong> tutan = new NetworkVariable<ulong>(YOK);     // beni tutan oyuncu
    public NetworkVariable<ulong> tuttugum = new NetworkVariable<ulong>(YOK);  // benim tuttuğum oyuncu

    public bool Tutuluyor => tutan.Value != YOK;
    public bool TutuyorMu => tuttugum.Value != YOK;

    OyuncuHareket hareket;
    float sonItme = -10f;
    float tutmaBitis;

    OyuncuLobi lobi;

    void Awake()
    {
        hareket = GetComponent<OyuncuHareket>();
        lobi = GetComponent<OyuncuLobi>();
    }

    public override void OnNetworkSpawn() => Hepsi.Add(this);

    public override void OnNetworkDespawn()
    {
        Hepsi.Remove(this);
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

        if (!IsOwner || !OyunDurumu.Oynaniyor) return;
        if (Tutuluyor || (hareket != null && hareket.Sersem)) return;

        var k = Keyboard.current;
        if (k == null) return;

        if (k.fKey.wasPressedThisFrame && !TutuyorMu) ItRpc();
        if (k.gKey.wasPressedThisFrame)
        {
            if (TutuyorMu) FirlatRpc();
            else TutRpc();
        }
    }

    void SunucuKontrol()
    {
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

        Vector3 yon = Yatay(hedef.transform.position - transform.position);
        hedef.ItildinRpc(yon * itmeGucu, itmeSersemlik);
    }

    [Rpc(SendTo.Server)]
    void TutRpc()
    {
        if (!OyunDurumu.Oynaniyor || Tutuluyor || TutuyorMu) return;

        var hedef = OndekiOyuncu(tutmaMenzili);
        if (hedef == null || hedef.TutuyorMu) return;

        hedef.tutan.Value = NetworkObjectId;
        tuttugum.Value = hedef.NetworkObjectId;
        tutmaBitis = Time.time + maxTutmaSuresi;
    }

    [Rpc(SendTo.Server)]
    void FirlatRpc()
    {
        if (!TutuyorMu) return;
        Birak(Yatay(transform.forward) * firlatmaGucu, firlatmaSersemlik, true);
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

        for (int i = 0; i < adet; i++)
        {
            var nokta = new Vector3(Random.Range(-8f, 8f), 2f, Random.Range(-13f, 13f));
            KartSpawner.Instance?.KartBirak(nokta, Renkler.ALTIN);
        }
    }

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

    // ---------------- Test arayüzü ----------------
    GUIStyle stil;
    void OnGUI()
    {
        if (!IsOwner || !OyunDurumu.Oynaniyor) return;
        stil ??= new GUIStyle(GUI.skin.label) { fontSize = 26, richText = true };

        string yazi = Tutuluyor ? $"<color=#f66><b>{Dil.T("tutuldun")}</b></color>"
                    : TutuyorMu ? $"<color=#fd5><b>{Dil.T("firlat")}</b></color>  {Dil.T("birini_tutuyorsun")}"
                    : hareket != null && hareket.Sersem ? $"<color=#aaa>{Dil.T("sersemledin")}</color>"
                    : Dil.T("it_tut");

        GUI.Label(new Rect(20, 110, 900, 40), yazi, stil);
    }
}
