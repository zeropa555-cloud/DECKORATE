// ============================================================================
// DECKORATE · Oyunculobi.cs
// Mekanik: Oyuncunun hazır durumu, takımı, rengi, logosu ve oyları: [R] hazır, [T] takım değiştir,
//          [ESC] durdurma oyu, [Q] çıkış oyu.
// Neden:   Online oyunda tek kişinin oyunu durduramaması için kararlar oylamayla alınıyor.
// ============================================================================

using System.Collections.Generic;
using Unity.Collections;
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
    public NetworkVariable<FixedString32Bytes> isim = new NetworkVariable<FixedString32Bytes>(); // oyuncunun yazdığı isim
    public NetworkVariable<byte> logo = new NetworkVariable<byte>(0);                             // lobide seçtiği logo

    // Parti modu
    public NetworkVariable<int> partiPuani = new NetworkVariable<int>(0);  // toplam parti puanı
    public NetworkVariable<int> sonTurPuani = new NetworkVariable<int>(0); // son turda kazandığı
    public NetworkVariable<int> sonTurSira = new NetworkVariable<int>(0);  // son turda kaçıncı oldu

    // Ekranda görünen isim: yazdığı isim, boşsa "Oyuncu 2"
    public string Ad
    {
        get
        {
            string s = isim.Value.ToString();
            return string.IsNullOrWhiteSpace(s) ? Dil.T("oyuncu_n", Numara) : s;
        }
    }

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
        if (IsOwner)
        {
            IsimGonderRpc(Profil.Ad);              // menüde yazdığım ismi herkese bildir
            LogoGonderRpc((byte)Profil.Logo);      // son seçtiğim logo
        }
    }

    public override void OnNetworkDespawn()
    {
        Hepsi.Remove(this);
        if (etiket != null) Destroy(etiket.gameObject);
    }

    // Lobideki logo seçim paneli çağırır
    public void LogoSecIstek(int i)
    {
        if (!IsOwner) return;
        Profil.Logo = i;
        LogoGonderRpc((byte)Profil.Logo);
    }

    [Rpc(SendTo.Server)]
    void LogoGonderRpc(byte i) => logo.Value = (byte)Mathf.Clamp(i, 0, Logolar.SAYI - 1);

    [Rpc(SendTo.Server)]
    void IsimGonderRpc(string ad) => isim.Value = new FixedString32Bytes(Profil.Temizle(ad));

    // ---------------- Kafanın üstündeki isim etiketi ----------------
    TMPro.TextMeshPro etiket;
    Renderer govdeRend;

    void LateUpdate()
    {
        if (etiket == null)
        {
            var go = new GameObject("IsimEtiketi");
            go.transform.SetParent(transform, false);
            etiket = go.AddComponent<TMPro.TextMeshPro>();
            etiket.fontSize = 4.5f;
            etiket.fontStyle = TMPro.FontStyles.Bold;
            etiket.alignment = TMPro.TextAlignmentOptions.Center;
            etiket.outlineWidth = 0.25f;
            etiket.outlineColor = new Color32(0, 0, 0, 230);
            etiket.rectTransform.sizeDelta = new Vector2(8f, 1.2f);
            etiket.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        }

        // Blok modunda karakterler yok, etiket de yok
        bool goster = !OyunDurumu.BlokModu && OyunDurumu.Instance != null;
        if (etiket.gameObject.activeSelf != goster) etiket.gameObject.SetActive(goster);
        if (!goster) return;

        if (govdeRend == null)
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.gameObject.name != "IsimEtiketi" && r.gameObject.name != "BenimHalkam") { govdeRend = r; break; }

        float tepe = govdeRend != null ? govdeRend.bounds.max.y : transform.position.y + 1f;
        etiket.transform.position = new Vector3(transform.position.x, tepe + 0.55f, transform.position.z);
        var kamera = Camera.main;
        if (kamera != null) etiket.transform.rotation = kamera.transform.rotation;

        etiket.text = IsOwner ? $"{Ad} <size=70%><color=#ffe066>{Dil.T("sen_etiket")}</color></size>" : Ad;
        etiket.color = Color.Lerp(Renkler.Al(Renk), Color.white, 0.35f);
    }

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
            if (govde != null && govde.GetComponent<TMPro.TextMeshPro>() == null) govde.material.color = Renkler.Al(r);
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
            // Maç bitti, çıkmak serbest (partide sadece son turdan sonra, tur arasında yanlışlıkla çıkılmasın)
            if (k.escapeKey.wasPressedThisFrame && (!OyunDurumu.Parti || OyunDurumu.PartiSonTur))
                OyunYonetici.Instance?.MenuyeDon();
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
        // Partide 2. turdan itibaren geri sayım kendiliğinden, hazır iptal edilemez
        if (OyunDurumu.Beklemede || (OyunDurumu.GeriSayimda && !OyunDurumu.PartiDevamEdiyor))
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
