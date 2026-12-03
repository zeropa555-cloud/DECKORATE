// ============================================================================
// DECKORATE · Baglantimenusu.cs
// Mekanik: Bağlantı: LAN'da Host / IP ile Katıl, online'da Unity Relay ile Oda Kur / Kodla Katıl;
//          en fazla 4 oyuncu, maç başlayınca oda kilitlenir.
// Neden:   Hem aynı ağdaki arkadaşlarla hem de farklı internetlerden oynanabilsin diye (port açmaya
//          gerek kalmadan Relay).
// ============================================================================

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

// DECKORATE - Menu sahnesi
// LAN:    Host / IP ile Katıl (aynı ağ)
// ONLINE: Online Oda Kur / Kodla Katıl (Unity Relay, farklı internetlerden)
public class BaglantiMenusu : MonoBehaviour
{
    [Header("LAN")]
    [SerializeField] TMP_InputField ipInput;

    [Header("Online")]
    [SerializeField] TMP_InputField kodInput;
    [SerializeField] TMP_InputField odaAdiInput;
    [SerializeField] TMP_Text odaTuruYazi;      // "AÇIK ODA" / "ÖZEL ODA"
    [SerializeField] UnityEngine.UI.Image odaTuruArka;

    bool acikOda = true; // true = listede herkes görür, false = sadece kodla girilir

    [Header("Ortak")]
    [SerializeField] TMP_Text bilgiText;
    [SerializeField] string oyunSahnesi = "Oyun";

    const ushort PORT = 7777;
    const int MAX_OYUNCU = 4;

    // Sahne değişse de kaybolmasın diye static
    public static ISession AktifOturum { get; private set; }
    public static string KatilmaKodu => AktifOturum?.Code;
    public static string OdaAdi => AktifOturum?.Name;

    NetworkManager NM => NetworkManager.Singleton;
    UnityTransport Transport => NM.GetComponent<UnityTransport>();
    bool mesgul;

    void Start()
    {
        // 4 kişiden fazlasını ve maç başladıktan sonra geleni içeri alma
        NM.NetworkConfig.ConnectionApproval = true;
        NM.ConnectionApprovalCallback = (istek, cevap) =>
        {
            var nm = NetworkManager.Singleton;
            bool yerVar = nm.ConnectedClientsIds.Count < MAX_OYUNCU;
            bool basladi = OyunDurumu.Instance != null &&
                           OyunDurumu.Instance.asama.Value != OyunAsamasi.Bekleme;

            cevap.Approved = yerVar && !basladi;
            cevap.CreatePlayerObject = false; // oyuncuları oyun sahnesindeki spawner oluşturacak
            if (!yerVar) cevap.Reason = Dil.T("oda_dolu");
            else if (basladi) cevap.Reason = Dil.T("oyun_basladi");
        };

        NM.OnClientDisconnectCallback += BaglantiKoptu;

        OdaTuruGoster();
        Dil.Degisti += OdaTuruGoster; // dil değişince "AÇIK ODA" yazısı da değişsin

        // Kod kutusu: sadece harf/rakam, hepsi büyük harf (abc12 -> ABC12)
        if (kodInput != null)
            kodInput.onValidateInput += (metin, sira, harf) =>
                char.IsLetterOrDigit(harf) ? char.ToUpperInvariant(harf) : '\0';
    }

    void OnDestroy()
    {
        Dil.Degisti -= OdaTuruGoster;
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= BaglantiKoptu;
    }

    // =====================================================================
    //  LAN (aynı ağ)
    // =====================================================================
    public void HostOl()
    {
        if (mesgul) return;
        Transport.SetConnectionData("127.0.0.1", PORT, "0.0.0.0");

        if (NM.StartHost())
            NM.SceneManager.LoadScene(oyunSahnesi, LoadSceneMode.Single);
        else
            bilgiText.text = Dil.T("host_baslatilamadi");
    }

    public void Katil()
    {
        if (mesgul) return;
        string ip = string.IsNullOrWhiteSpace(ipInput.text) ? "127.0.0.1" : ipInput.text.Trim();
        Transport.SetConnectionData(ip, PORT);

        if (NM.StartClient())
            bilgiText.text = Dil.T("baglaniliyor", ip);
    }

    // =====================================================================
    //  ONLINE (Unity Relay - farklı internetler)
    // =====================================================================
    // "AÇIK ODA" / "ÖZEL ODA" butonu
    public void OdaTuruDegistir()
    {
        acikOda = !acikOda;
        OdaTuruGoster();
    }

    void OdaTuruGoster()
    {
        if (odaTuruYazi != null) odaTuruYazi.text = Dil.T(acikOda ? "acik_oda" : "ozel_oda");
        if (odaTuruArka != null)
            odaTuruArka.color = acikOda ? new Color(0.20f, 0.62f, 0.75f) : new Color(0.55f, 0.30f, 0.75f);
    }

    public async void OnlineOdaKur()
    {
        if (mesgul) return;
        mesgul = true;
        bilgiText.text = Dil.T(acikOda ? "acik_kuruluyor" : "ozel_kuruluyor");

        try
        {
            await ServisleriHazirla();

            string odaAdi = odaAdiInput != null ? odaAdiInput.text.Trim() : "";
            if (string.IsNullOrEmpty(odaAdi)) odaAdi = Dil.T("oda_varsayilan", Random.Range(100, 1000));
            odaAdi = $"[{ModAyari.Etiket(ModAyari.Secili)}] {odaAdi}"; // listede mod görünsün: [2v2] / [FFA]

            var secenekler = new SessionOptions
            {
                Name = odaAdi,
                MaxPlayers = MAX_OYUNCU,
                IsPrivate = !acikOda // özel oda listede görünmez, sadece kodla girilir
            }.WithRelayNetwork();

            AktifOturum = await MultiplayerService.Instance.CreateSessionAsync(secenekler);

            // Oturum kurulunca host otomatik başlıyor, oyun sahnesine geç
            if (NM.IsServer)
                NM.SceneManager.LoadScene(oyunSahnesi, LoadSceneMode.Single);
            else
                Hata(Dil.T("host_yok"));
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Hata(Dil.T("oda_kurulamadi", e.Message));
        }
    }

    public async void KodlaKatil()
    {
        if (mesgul) return;

        string kod = kodInput.text.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(kod))
        {
            bilgiText.text = Dil.T("kod_yaz");
            return;
        }

        mesgul = true;
        bilgiText.text = Dil.T("odaya_baglaniliyor", kod);

        try
        {
            await ServisleriHazirla();
            AktifOturum = await MultiplayerService.Instance.JoinSessionByCodeAsync(kod);
            // Client otomatik başlıyor, host'un sahnesine kendiliğinden geçeceğiz
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Hata(Dil.T("kod_hatali"));
        }
    }

    // Açık odaları listele (OdaListesi kullanır)
    public async Task<System.Collections.Generic.IList<ISessionInfo>> AcikOdalariGetir()
    {
        await ServisleriHazirla();
        var sonuc = await MultiplayerService.Instance.QuerySessionsAsync(new QuerySessionsOptions());
        return sonuc.Sessions;
    }

    // Listeden seçilen odaya kodsuz katıl
    public async void OdayaKatil(string odaId, string odaAdi)
    {
        if (mesgul) return;
        mesgul = true;
        bilgiText.text = Dil.T("odaya_baglaniliyor", odaAdi);

        try
        {
            await ServisleriHazirla();
            AktifOturum = await MultiplayerService.Instance.JoinSessionByIdAsync(odaId);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Hata(Dil.T("oda_kapandi"));
        }
    }

    // Maç başlayınca host odayı kilitler: listeden kaybolur, yeni kimse giremez
    public static async void OdayiKilitle()
    {
        var oturum = AktifOturum;
        if (oturum == null || !oturum.IsHost) return;

        try
        {
            var host = oturum.AsHost();
            host.IsLocked = true;
            await host.SavePropertiesAsync();
        }
        catch (Exception e) { Debug.LogWarning("Oda kilitlenemedi: " + e.Message); }
    }

    // Unity servislerini başlat ve anonim giriş yap (hesap gerektirmez)
    static async Task ServisleriHazirla()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            // Her açılışta farklı profil: aynı bilgisayarda (Multiplayer Play Mode)
            // birden fazla oyuncu açınca kimlikler karışmasın
            var secenek = new InitializationOptions().SetProfile("oyuncu" + Random.Range(0, 1000000));
            await UnityServices.InitializeAsync(secenek);
        }

        while (UnityServices.State == ServicesInitializationState.Initializing)
            await Task.Yield();

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    // Oyundan çıkarken çağrılır (OyunYonetici)
    public static async void OturumdanCik()
    {
        var oturum = AktifOturum;
        AktifOturum = null;
        if (oturum == null) return;

        try { await oturum.LeaveAsync(); }
        catch (Exception e) { Debug.LogWarning("Oturumdan çıkarken: " + e.Message); }
    }

    // =====================================================================
    //  Ortak
    // =====================================================================
    void BaglantiKoptu(ulong id)
    {
        // Menüdeyken bağlanamazsak sebebini göster
        if (NM != null && !NM.IsServer && bilgiText != null)
        {
            string sebep = string.IsNullOrEmpty(NM.DisconnectReason) ? Dil.T("host_bulunamadi") : NM.DisconnectReason;
            Hata(Dil.T("baglanamadi", sebep));
        }
    }

    void Hata(string mesaj)
    {
        mesgul = false;
        if (bilgiText != null) bilgiText.text = mesaj;
        OturumdanCik();
    }

    public static string YerelIpBul()
    {
        var ip = Dns.GetHostEntry(Dns.GetHostName()).AddressList
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
        return ip != null ? ip.ToString() : "bulunamadı (cmd > ipconfig)";
    }
}
