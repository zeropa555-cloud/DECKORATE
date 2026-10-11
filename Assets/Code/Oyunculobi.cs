using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine.InputSystem;

// DECKORATE - Oyuncunun hazır durumu ve oyları (Oyuncu prefab'ına eklenir)
// Bekleme:     [R] hazır / iptal,  [ESC] menüye dön
// Oynanıyor:   [ESC] durdurma oyu ver / geri al
// Durduruldu:  [ESC] devam oyu ver / geri al,  [Q] çıkış oyu ver / geri al
public class OyuncuLobi : NetworkBehaviour
{
    public static readonly List<OyuncuLobi> Hepsi = new List<OyuncuLobi>();

    public NetworkVariable<bool> hazir = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> durdur = new NetworkVariable<bool>(false); // true = durmasını istiyor
    public NetworkVariable<bool> cikis = new NetworkVariable<bool>(false);  // true = çıkmak istiyor

    public byte Renk => Renkler.OyuncuRengi(OwnerClientId);

    public override void OnNetworkSpawn() => Hepsi.Add(this);
    public override void OnNetworkDespawn() => Hepsi.Remove(this);

    void Update()
    {
        if (!IsOwner || OyunDurumu.Instance == null) return;
        var k = Keyboard.current;
        if (k == null) return;

        if (OyunDurumu.Beklemede)
        {
            if (k.rKey.wasPressedThisFrame) HazirDegistirRpc();
            if (k.escapeKey.wasPressedThisFrame) OyunYonetici.Instance?.MenuyeDon(); // maç başlamadı, çıkmak serbest
        }
        else if (OyunDurumu.GeriSayimda)
        {
            if (k.rKey.wasPressedThisFrame) HazirDegistirRpc();
        }
        else if (OyunDurumu.Oynaniyor || OyunDurumu.Durdu)
        {
            if (k.escapeKey.wasPressedThisFrame) DurdurDegistirRpc();
            if (OyunDurumu.Durdu && k.qKey.wasPressedThisFrame) CikisDegistirRpc();
        }
    }

    [Rpc(SendTo.Server)]
    void HazirDegistirRpc()
    {
        if (OyunDurumu.Beklemede || OyunDurumu.GeriSayimda)
            hazir.Value = !hazir.Value;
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