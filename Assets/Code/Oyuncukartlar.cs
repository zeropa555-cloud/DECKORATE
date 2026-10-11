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
        if (IsServer && OyunDurumu.BlokModu && OyunDurumu.Oynaniyor && enerji.Value < BlokParcalari.MAX_ENERJI)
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

    // ------------------------------------------------------------------ Blok Savaşı
    public const int KOMBO_PUANI = 50; // aynı hamlede 2+ sıra patlatana ekstra (fazladan her sıra için)

    // SADECE SUNUCU: bu renkteki oyuncu(lar)a puan ver
    public static void RengePuanVer(byte renk, int miktar)
    {
        foreach (var o in OyuncuLobi.Hepsi)
        {
            if (o.Renk != renk) continue;
            var k = o.GetComponent<OyuncuKartlar>();
            if (k != null) k.puan.Value += miktar;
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
        if (!grid.KonabilirMi(hucreler, Renk, parca.hayalet)) return;

        grid.ParcaBoya(hucreler, Renk, parca.hayalet);
        enerji.Value -= parca.maliyet;

        // Parçanın dokunduğu sıralar doldu mu? Dolanlar patlar, sırada en çok rengi olan puan alır
        var satirlar = new System.Collections.Generic.HashSet<int>();
        foreach (var h in hucreler) satirlar.Add(h.y);
        int patlayan = OyunDurumu.PuanModu ? grid.DoluSatirlariPatlat(satirlar) : 0; // alan modunda patlama yok
        if (patlayan >= 2) puan.Value += KOMBO_PUANI * (patlayan - 1); // kombo: hamleyi yapana ekstra

        // Kullanılan kartın yerine sıradaki gelir, sıraya yeni kart girer
        el[elSirasi] = el[3];
        el[3] = BlokParcalari.Rastgele();

        OyunDurumu.HerkeseCal(parca.hayalet ? OyunSesi.Tur.AltinBoya : OyunSesi.Tur.Boya, grid.HucreDunya(x, z));
    }
}
