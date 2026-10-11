using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// DECKORATE - Oyuncunun hazır durumu, takımı, rengi ve oyları (Oyuncu prefab'ına eklenir)
// Bekleme:     [R] hazır / iptal,  [T] takım değiştir (2v2),  [ESC] menüye dön
// Oynanıyor:   [ESC] durdurma oyu ver / geri al
// Durduruldu:  [ESC] devam oyu ver / geri al,  [Q] çıkış oyu ver / geri al
public class OyuncuLobi : NetworkBehaviour
{
    public static readonly List<OyuncuLobi> Hepsi = new List<OyuncuLobi>();

    public NetworkVariable<bool> hazir = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> durdur = new NetworkVariable<bool>(false); // true = durmasını istiyor
    public NetworkVariable<bool> cikis = new NetworkVariable<bool>(false);  // true = çıkmak istiyor
    public NetworkVariable<byte> takim = new NetworkVariable<byte>(0);      // 1 = Kırmızı, 2 = Mavi (sadece 2v2'de)

    // Herkes tekte kendi rengi, 2v2'de takımının rengi
    public byte Renk => OyunDurumu.TakimModu
        ? (takim.Value == 0 ? (byte)1 : takim.Value)
        : Renkler.OyuncuRengi(OwnerClientId);

    // Ekranda gösterilen numara: Oyuncu 1, Oyuncu 2...
    public int Numara => (int)OwnerClientId + 1;

    byte uygulananRenk = 255;
    bool gizliMi;

    public override void OnNetworkSpawn()
    {
        Hepsi.Add(this);
        if (IsServer) takim.Value = AzOlanTakim(); // yeni gelen az kişili takıma girer
    }

    public override void OnNetworkDespawn() => Hepsi.Remove(this);

    public static bool AyniTakim(OyuncuLobi a, OyuncuLobi b) =>
        OyunDurumu.TakimModu && a != null && b != null && a.takim.Value == b.takim.Value;

    public static int TakimSayisi(byte t, OyuncuLobi haric = null)
    {
        int n = 0;
        foreach (var o in Hepsi) if (o != haric && o.takim.Value == t) n++;
        return n;
    }

    byte AzOlanTakim() => TakimSayisi(1, this) <= TakimSayisi(2, this) ? (byte)1 : (byte)2;

    void Update()
    {
        // Renk değişince (takım değişti, mod geldi) karakterin rengini güncelle
        // Blok modunda karakterler görünmez (sadece tahta var)
        bool gizli = OyunDurumu.BlokModu;
        if (gizli != gizliMi)
        {
            gizliMi = gizli;
            foreach (var rend in GetComponentsInChildren<Renderer>(true)) rend.enabled = !gizli;
        }

        byte r = Renk;
        if (r != uygulananRenk)
        {
            uygulananRenk = r;
            var govde = GetComponentInChildren<Renderer>();
            if (govde != null) govde.material.color = Renkler.Al(r);
        }

        if (!IsOwner || OyunDurumu.Instance == null) return;
        var k = Keyboard.current;
        if (k == null) return;

        if (OyunDurumu.Beklemede)
        {
            if (k.rKey.wasPressedThisFrame) HazirDegistirRpc();
            if (k.tKey.wasPressedThisFrame && OyunDurumu.TakimModu) TakimDegistirRpc();
            if (k.escapeKey.wasPressedThisFrame) OyunYonetici.Instance?.MenuyeDon(); // maç başlamadı, çıkmak serbest
        }
        else if (OyunDurumu.GeriSayimda)
        {
            if (k.rKey.wasPressedThisFrame) HazirDegistirRpc();
        }
        else if (OyunDurumu.Bitti)
        {
            if (k.escapeKey.wasPressedThisFrame) OyunYonetici.Instance?.MenuyeDon(); // maç bitti, çıkmak serbest
        }
        else if (OyunDurumu.Oynaniyor || OyunDurumu.Durdu)
        {
            if (k.escapeKey.wasPressedThisFrame) DurdurDegistirRpc();
            if (OyunDurumu.Durdu && k.qKey.wasPressedThisFrame) CikisDegistirRpc();
        }
    }

    // Lobi ekranındaki butonlar çağırır (klavyedeki R ve T ile aynı işi yapar)
    public void HazirDegistirIstek() { if (IsOwner) HazirDegistirRpc(); }
    public void TakimDegistirIstek() { if (IsOwner && OyunDurumu.TakimModu) TakimDegistirRpc(); }

    [Rpc(SendTo.Server)]
    void HazirDegistirRpc()
    {
        if (OyunDurumu.Beklemede || OyunDurumu.GeriSayimda)
            hazir.Value = !hazir.Value;
    }

    [Rpc(SendTo.Server)]
    void TakimDegistirRpc()
    {
        if (!OyunDurumu.Beklemede || !OyunDurumu.TakimModu) return;

        byte diger = takim.Value == 1 ? (byte)2 : (byte)1;
        if (TakimSayisi(diger, this) >= 2) return; // karşı takım dolu

        takim.Value = diger;
        hazir.Value = false; // takım değişince yeniden hazır olsun
    }

    [Rpc(SendTo.Server)]
    void DurdurDegistirRpc()
    {
        if (OyunDurumu.Oynaniyor || OyunDurumu.Durdu)
            durdur.Value = !durdur.Value;
    }

    [Rpc(SendTo.Server)]
    void CikisDegistirRpc()
    {
        if (OyunDurumu.Durdu)
            cikis.Value = !cikis.Value;
    }
}
