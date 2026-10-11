using System.Linq;
using System.Net;
using System.Net.Sockets;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

// DECKORATE - Menu sahnesi: Host / Katıl
// Host olunca oyun sahnesini yükler, katılanlar otomatik o sahneye geçer.
public class BaglantiMenusu : MonoBehaviour
{
    [SerializeField] TMP_InputField ipInput;
    [SerializeField] TMP_Text bilgiText;
    [SerializeField] string oyunSahnesi = "Oyun";

    const ushort PORT = 7777;
    const int MAX_OYUNCU = 4;

    NetworkManager NM => NetworkManager.Singleton;
    UnityTransport Transport => NM.GetComponent<UnityTransport>();

    void Start()
    {
        // 4 kişiden fazlasını içeri alma
        NM.NetworkConfig.ConnectionApproval = true;
        NM.ConnectionApprovalCallback = (istek, cevap) =>
        {
            var nm = NetworkManager.Singleton;
            bool yerVar = nm.ConnectedClientsIds.Count < MAX_OYUNCU;
            bool basladi = OyunDurumu.Instance != null &&
                           OyunDurumu.Instance.asama.Value != OyunAsamasi.Bekleme;

            cevap.Approved = yerVar && !basladi;
            cevap.CreatePlayerObject = false; // oyuncuları oyun sahnesindeki spawner oluşturacak
            if (!yerVar) cevap.Reason = "Oda dolu (4/4)";
            else if (basladi) cevap.Reason = "Oyun başladı, sonraki maçı bekle";
        };

        NM.OnClientDisconnectCallback += BaglantiKoptu;
    }

    void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= BaglantiKoptu;
    }

    public void HostOl()
    {
        // Ağdaki tüm cihazlardan gelen bağlantıları dinle
        Transport.SetConnectionData("127.0.0.1", PORT, "0.0.0.0");

        if (NM.StartHost())
            NM.SceneManager.LoadScene(oyunSahnesi, LoadSceneMode.Single);
        else
            bilgiText.text = "Host başlatılamadı (port dolu olabilir)";
    }

    public void Katil()
    {
        string ip = string.IsNullOrWhiteSpace(ipInput.text) ? "127.0.0.1" : ipInput.text.Trim();
        Transport.SetConnectionData(ip, PORT);

        if (NM.StartClient())
            bilgiText.text = "Bağlanılıyor: " + ip + " ...";
    }

    void BaglantiKoptu(ulong id)
    {
        // Menüdeyken bağlanamazsak sebebini göster
        if (NM != null && !NM.IsServer)
        {
            string sebep = string.IsNullOrEmpty(NM.DisconnectReason) ? "Host bulunamadı" : NM.DisconnectReason;
            bilgiText.text = "Bağlanamadı: " + sebep;
        }
    }

    public static string YerelIpBul()
    {
        var ip = Dns.GetHostEntry(Dns.GetHostName()).AddressList
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
        return ip != null ? ip.ToString() : "bulunamadı (cmd > ipconfig)";
    }
}