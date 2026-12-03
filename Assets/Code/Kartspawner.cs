// ============================================================================
// DECKORATE · Kartspawner.cs
// Mekanik: Sunucu tarafında arenaya düzenli kart yağdırır; fırlatılan oyuncunun düşürdüğü altın
//          kartı yere bırakır; yeni turda kartları temizler.
// Neden:   Kart üretimini tek yerde (host) yapıp hileyi ve senkron hatalarını önlemek için; düşen
//          kart hep arenanın içine iner.
// ============================================================================

using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// DECKORATE - Gökten kart yağdırır (sadece host/sunucu çalıştırır)
public class KartSpawner : MonoBehaviour
{
    [SerializeField] NetworkObject kartPrefab;
    [SerializeField] Vector2 alan = new Vector2(18f, 28f); // arenanın içi (x, z)
    [SerializeField] float dusmeYuksekligi = 15f;
    [SerializeField] float aralik = 0.8f;                  // kaç saniyede bir kart
    [SerializeField, Range(0f, 1f)] float altinSansi = 0.15f;
    [SerializeField] int maxKart = 40;

    public static KartSpawner Instance { get; private set; }

    float sayac;
    readonly List<NetworkObject> kartlar = new List<NetworkObject>();

    void Awake() => Instance = this;

    // Sadece sunucu: bir oyuncunun düşürdüğü kartı yere bırakır
    public void KartBirak(Vector3 konum, byte renk)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;

        Vector2 sapma = Random.insideUnitCircle * 0.8f;
        // Düşen kart her zaman arenanın içine insin (kenardan fırlatılan oyuncunun altını dışarı düşmesin)
        float x = Mathf.Clamp(konum.x + sapma.x, -alan.x / 2f, alan.x / 2f);
        float z = Mathf.Clamp(konum.z + sapma.y, -alan.y / 2f, alan.y / 2f);
        var kart = Instantiate(kartPrefab, new Vector3(x, Mathf.Max(konum.y, 1f) + 2.5f, z), Quaternion.identity);
        kart.Spawn(true);
        kart.GetComponent<Kart>().renk.Value = renk; // Spawn'dan sonra yaz (yoksa Unity uyarı veriyor)
    }

    // Sadece sunucu: arenadaki bütün kartları kaldır (partide yeni tur)
    public void HepsiniTemizle()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;
        foreach (var k in FindObjectsByType<Kart>(FindObjectsSortMode.None))
        {
            var no = k.GetComponent<NetworkObject>();
            if (no != null && no.IsSpawned) no.Despawn(true);
        }
        kartlar.Clear();
        sayac = 0f;
    }

    void Update()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;
        if (!OyunDurumu.Oynaniyor) return; // oyun başlamadan kart yağmaz
        if (OyunDurumu.BlokModu) return;   // blok modunda arena kartı yok, kartlar elde

        sayac += Time.deltaTime;
        if (sayac < aralik) return;
        sayac = 0f;

        kartlar.RemoveAll(k => k == null || !k.IsSpawned);
        if (kartlar.Count >= maxKart) return;

        var oyuncular = nm.ConnectedClientsIds;
        if (oyuncular.Count == 0) return;

        // Altın mı, yoksa bağlı oyunculardan birinin rengi mi?
        // Oyunculardan birinin rengi (2v2'de takım rengi). Altın her moda düşer.
        var lobiler = OyuncuLobi.Hepsi;
        byte renk = Random.value < altinSansi || lobiler.Count == 0
            ? Renkler.ALTIN
            : lobiler[Random.Range(0, lobiler.Count)].Renk;

        Vector3 konum = transform.position + new Vector3(
            Random.Range(-alan.x / 2f, alan.x / 2f),
            dusmeYuksekligi,
            Random.Range(-alan.y / 2f, alan.y / 2f));

        var kart = Instantiate(kartPrefab, konum, Quaternion.identity);
        kart.Spawn(true);
        kart.GetComponent<Kart>().renk.Value = renk; // Spawn'dan sonra yaz (yoksa Unity uyarı veriyor)
        kartlar.Add(kart);
    }
}
