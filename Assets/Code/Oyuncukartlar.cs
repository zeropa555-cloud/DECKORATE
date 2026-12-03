// ============================================================================
// DECKORATE · Oyuncukartlar.cs
// Mekanik: Oyuncunun kartları: normal modda [Space] 3x3, [E] altınla 5x5 boyar; Blok Savaşı'nda
//          elde 3 parça kartı ve enerjiyle oynanır.
// Neden:   Topla → harca döngüsünü kurmak için: kartı ne zaman ve nereye harcayacağın oyunun
//          stratejisi.
// ============================================================================

using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - Oyuncunun kartları
// Normal modlar: arenada toplanan kartlar  ->  [Space] 3x3 boya, [E] altınla 5x5 boya
// Blok Savaşı  : elde 3 parça kartı + sıradaki, enerji ile oynanır (Clash Royale gibi)
public class OyuncuKartlar : NetworkBehaviour
{
    public NetworkVariable<int> normalKart = new NetworkVariable<int>(0);
    public NetworkVariable<int> altinKart = new NetworkVariable<int>(0);

    // ---- Blok Savaşı ----
    public NetworkVariable<float> enerji = new NetworkVariable<float>(5f);
    public NetworkList<byte> el;                 // 0,1,2 = eldeki kartlar, 3 = sıradaki
    public NetworkVariable<int> puan = new NetworkVariable<int>(0); // patlatılan sıralardan gelen puan
    public NetworkVariable<float> donuk = new NetworkVariable<float>(0f); // >0: BUZ yedin, enerji dolmuyor
    [SerializeField] float enerjiDolmaSuresi = 1.4f; // 1 enerji kaç saniyede dolar

    OyuncuLobi lobi;

    void Awake()
    {
        lobi = GetComponent<OyuncuLobi>();
        el = new NetworkList<byte>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer && el.Count == 0)
            for (int i = 0; i < 4; i++) el.Add(BlokParcalari.Rastgele());
    }

    // 2v2'de takım rengi: takım arkadaşının kartlarını da toplayabilirsin
    public byte Renk => lobi != null ? lobi.Renk : Renkler.OyuncuRengi(OwnerClientId);

    public bool Toplayabilir(byte kartRengi) =>
        kartRengi == Renkler.ALTIN || kartRengi == Renk;

    // Sadece sunucu çağırır (Kart.cs içinden)
    public void KartEkle(byte kartRengi)
    {
        if (kartRengi == Renkler.ALTIN) altinKart.Value++;
        else normalKart.Value++;
    }

    void Update()
    {
        // Blok modunda enerji zamanla dolar (sunucu)
        if (IsServer && donuk.Value > 0f && OyunDurumu.Oynaniyor)
            donuk.Value = Mathf.Max(0f, donuk.Value - Time.deltaTime);
        if (IsServer && OyunDurumu.BlokModu && OyunDurumu.Oynaniyor && donuk.Value <= 0f && enerji.Value < BlokParcalari.MAX_ENERJI)
            enerji.Value = Mathf.Min(BlokParcalari.MAX_ENERJI, enerji.Value + Time.deltaTime / enerjiDolmaSuresi);

        if (!IsOwner || OyunDurumu.BlokModu) return; // blok modunun girdisi BlokKontrol'de
        var k = Keyboard.current;
        if (k == null) return;

        if (k.spaceKey.wasPressedThisFrame) KartKullanRpc(false);
        if (k.eKey.wasPressedThisFrame) KartKullanRpc(true);
    }

    [Rpc(SendTo.Server)]
    void KartKullanRpc(bool altinMi)
    {
        if (!OyunDurumu.Oynaniyor || OyunDurumu.BlokModu) return;
        var grid = BoyaGrid.Instance;
        if (grid == null) return;

        if (altinMi)
        {
            if (altinKart.Value <= 0) return;
            altinKart.Value--;
            grid.Boya(transform.position, 2, Renk);
            OyunDurumu.HerkeseCal(OyunSesi.Tur.AltinBoya, transform.position);
        }
        else
        {
            if (normalKart.Value <= 0) return;
            normalKart.Value--;
            grid.Boya(transform.position, 1, Renk);
            OyunDurumu.HerkeseCal(OyunSesi.Tur.Boya, transform.position);
        }
    }

    // SADECE SUNUCU: yeni tur için her şeyi sıfırla (parti)
    public void SunucuSifirla()
    {
        normalKart.Value = 0;
        altinKart.Value = 0;
        enerji.Value = 5f;
        puan.Value = 0;
        donuk.Value = 0f;
        for (int i = 0; i < 4; i++)
        {
            if (i < el.Count) el[i] = BlokParcalari.Rastgele();
            else el.Add(BlokParcalari.Rastgele());
        }
    }

    // ------------------------------------------------------------------ Blok Savaşı
    public const int KOMBO_PUANI = 50; // aynı hamlede 2+ sıra patlatana ekstra (fazladan her sıra için)

    // SADECE SUNUCU: bu renge puan ver (2v2'de takımdan bir kişiye yazılır, takım puanı toplamdır)
    public static void RengePuanVer(byte renk, int miktar)
    {
        foreach (var o in OyuncuLobi.Hepsi)
        {
            if (o.Renk != renk) continue;
            var k = o.GetComponent<OyuncuKartlar>();
            if (k != null) { k.puan.Value += miktar; return; }
        }
    }

    // Herkes: bu rengin toplam puanı (2v2'de takım arkadaşlarının toplamı)
    public static int RenkPuani(byte renk)
    {
        int toplam = 0;
        foreach (var o in OyuncuLobi.Hepsi)
        {
            if (o.Renk != renk) continue;
            var k = o.GetComponent<OyuncuKartlar>();
            if (k != null) toplam += k.puan.Value;
        }
        return toplam;
    }

    // Sahibi çağırır (BlokKontrol): eldeki kartı tahtaya koy
    [Rpc(SendTo.Server)]
    public void ParcaKoyRpc(byte elSirasi, short x, short z, byte donus)
    {
        if (!OyunDurumu.BlokModu || !OyunDurumu.Oynaniyor || elSirasi > 2) return;
        var grid = BoyaGrid.Instance;
        if (grid == null) return;

        byte tur = el[elSirasi];
        var parca = BlokParcalari.Al(tur);
        if (enerji.Value < parca.maliyet) return;

        var hucreler = BlokParcalari.Hucreler(tur, donus, x, z);
        if (!grid.KonabilirMi(hucreler, Renk, parca.ozel)) return;

        grid.ParcaUygula(hucreler, Renk, parca.ozel);
        enerji.Value -= parca.maliyet;

        // BUZ: rakiplerin (takım arkadaşın değil) enerjisi bir süre dolmaz
        if (parca.ozel == BlokParcalari.OzelTur.Buz)
        {
            foreach (var o in OyuncuLobi.Hepsi)
            {
                if (o.Renk == Renk) continue;
                var k = o.GetComponent<OyuncuKartlar>();
                if (k != null) k.donuk.Value = BlokParcalari.BUZ_SURESI;
            }
        }

        // Parçanın dokunduğu sıralar doldu mu? Dolanlar patlar, sırada en çok rengi olan puan alır
        int patlayan = 0;
        if (OyunDurumu.PuanModu && parca.ozel != BlokParcalari.OzelTur.Bomba && parca.ozel != BlokParcalari.OzelTur.Buz)
        {
            var satirlar = new System.Collections.Generic.HashSet<int>();
            foreach (var h in hucreler) satirlar.Add(h.y);
            patlayan = grid.DoluSatirlariPatlat(satirlar, Renk); // patlatan 100, diğerleri 75/50/25
        }
        if (patlayan >= 2) puan.Value += KOMBO_PUANI * (patlayan - 1); // kombo: hamleyi yapana ekstra

        // Kullanılan kartın yerine sıradaki gelir, sıraya yeni kart girer
        el[elSirasi] = el[3];
        el[3] = BlokParcalari.Rastgele();

        // Bomba / Buz / Lazer kendi sesini efektte çalıyor
        if (parca.ozel == BlokParcalari.OzelTur.Yok || parca.ozel == BlokParcalari.OzelTur.Hayalet)
            OyunDurumu.HerkeseCal(parca.hayalet ? OyunSesi.Tur.AltinBoya : OyunSesi.Tur.Boya, grid.HucreDunya(x, z));
    }
}
