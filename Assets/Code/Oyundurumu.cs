using Unity.Netcode;
using UnityEngine;

public enum OyunAsamasi : byte { Bekleme, GeriSayim, Oynaniyor, Durduruldu }

// DECKORATE - Oyun akışı
// Bekleme: en az 2 oyuncu + herkes [R] ile hazır -> 3-2-1 -> Oynaniyor
// Oynaniyor: herkes [ESC] basarsa -> Durduruldu
// Durduruldu: herkes tekrar [ESC] basarsa devam, herkes [Q] basarsa herkes menüye döner
public class OyunDurumu : NetworkBehaviour
{
    public static OyunDurumu Instance { get; private set; }

    public const int MIN_OYUNCU = 2;
    public const int MAX_OYUNCU = 4;

    [SerializeField] int geriSayimSuresi = 3;

    public NetworkVariable<OyunAsamasi> asama = new NetworkVariable<OyunAsamasi>(OyunAsamasi.Bekleme);
    public NetworkVariable<int> kalan = new NetworkVariable<int>(0);

    public static bool Oynaniyor => Instance != null && Instance.asama.Value == OyunAsamasi.Oynaniyor;
    public static bool GeriSayimda => Instance != null && Instance.asama.Value == OyunAsamasi.GeriSayim;
    public static bool Durdu => Instance != null && Instance.asama.Value == OyunAsamasi.Durduruldu;
    public static bool Beklemede => Instance != null && Instance.asama.Value == OyunAsamasi.Bekleme;

    float sayac;
    float baslaYazisiBitis;
    bool cikiliyor;

    void Awake() => Instance = this;

    public override void OnNetworkSpawn() => asama.OnValueChanged += AsamaDegisti;
    public override void OnNetworkDespawn() => asama.OnValueChanged -= AsamaDegisti;

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    void AsamaDegisti(OyunAsamasi eski, OyunAsamasi yeni)
    {
        // Sadece maç başında "BAŞLA!" yaz, duraklatmadan dönünce yazma
        if (yeni == OyunAsamasi.Oynaniyor && eski == OyunAsamasi.GeriSayim)
            baslaYazisiBitis = Time.time + 1.5f;
    }

    // ---------------- Sunucu mantığı ----------------
    void Update()
    {
        if (!IsServer || cikiliyor) return;

        switch (asama.Value)
        {
            case OyunAsamasi.Bekleme:
                if (HerkesHazir())
                {
                    kalan.Value = geriSayimSuresi;
                    sayac = 1f;
                    asama.Value = OyunAsamasi.GeriSayim;
                }
                break;

            case OyunAsamasi.GeriSayim:
                if (!HerkesHazir())
                {
                    asama.Value = OyunAsamasi.Bekleme;
                    break;
                }
                sayac -= Time.deltaTime;
                if (sayac <= 0f)
                {
                    sayac = 1f;
                    kalan.Value--;
                    if (kalan.Value <= 0) asama.Value = OyunAsamasi.Oynaniyor;
                }
                break;

            case OyunAsamasi.Oynaniyor:
                if (OySayisi(o => o.durdur.Value) == OyuncuSayisi && OyuncuSayisi > 0)
                {
                    foreach (var o in OyuncuLobi.Hepsi) o.cikis.Value = false;
                    asama.Value = OyunAsamasi.Durduruldu;
                }
                break;

            case OyunAsamasi.Durduruldu:
                if (OyuncuSayisi > 0 && OySayisi(o => o.cikis.Value) == OyuncuSayisi)
                {
                    // Herkes çıkmaya oy verdi: host kapatınca herkes menüye düşer
                    cikiliyor = true;
                    OyunYonetici.Instance?.MenuyeDon();
                }
                else if (OySayisi(o => o.durdur.Value) == 0)
                {
                    foreach (var o in OyuncuLobi.Hepsi) o.cikis.Value = false;
                    asama.Value = OyunAsamasi.Oynaniyor;
                }
                break;
        }
    }

    bool HerkesHazir()
    {
        var liste = NetworkManager.ConnectedClientsList;
        if (liste.Count < MIN_OYUNCU) return false;

        foreach (var c in liste)
        {
            if (c.PlayerObject == null) return false;
            var lobi = c.PlayerObject.GetComponent<OyuncuLobi>();
            if (lobi == null || !lobi.hazir.Value) return false;
        }
        return true;
    }

    static int OyuncuSayisi => OyuncuLobi.Hepsi.Count;

    static int OySayisi(System.Func<OyuncuLobi, bool> kosul)
    {
        int n = 0;
        foreach (var o in OyuncuLobi.Hepsi) if (kosul(o)) n++;
        return n;
    }

    // ---------------- Test arayüzü ----------------
    GUIStyle ortaStil, buyukStil, ipButonStil, bantStil;
    Texture2D arkaPlan;
    string hostIp;
    float kopyalandiBitis;

    void OnGUI()
    {
        if (!IsSpawned) return;
        GUI.depth = -10; // diğer yazıların üstünde çizilsin

        int boyut = Mathf.Max(18, Mathf.RoundToInt(Screen.height / 26f));
        StilleriHazirla(boyut);

        var ekran = new Rect(0, 0, Screen.width, Screen.height);

        switch (asama.Value)
        {
            case OyunAsamasi.Bekleme:
                GUI.DrawTexture(ekran, arkaPlan);
                BeklemeEkrani(boyut);
                break;

            case OyunAsamasi.GeriSayim:
                GUI.Label(ekran, kalan.Value.ToString(), buyukStil);
                break;

            case OyunAsamasi.Oynaniyor:
                if (Time.time < baslaYazisiBitis) GUI.Label(ekran, "BAŞLA!", buyukStil);

                // Biri durdurmak isterse üstte oylama bandı çıkar
                int durdurOy = OySayisi(o => o.durdur.Value);
                if (durdurOy > 0)
                    GUI.Label(new Rect(0, Screen.height * 0.02f, Screen.width, boyut * 1.8f),
                        $"⏸ Durdurma oylaması: <b>{durdurOy}/{OyuncuSayisi}</b>   —   katılmak/iptal için [ESC]", bantStil);
                break;

            case OyunAsamasi.Durduruldu:
                GUI.DrawTexture(ekran, arkaPlan);
                DurdurulduEkrani(boyut);
                break;
        }
    }

    void StilleriHazirla(int boyut)
    {
        ortaStil ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true };
        ortaStil.fontSize = boyut;
        ortaStil.normal.textColor = Color.white;

        buyukStil ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        buyukStil.fontSize = Mathf.RoundToInt(Screen.height / 4f);

        ipButonStil ??= new GUIStyle(GUI.skin.button) { richText = true };
        ipButonStil.fontSize = Mathf.RoundToInt(boyut * 0.8f);

        bantStil ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, richText = true };
        bantStil.fontSize = Mathf.RoundToInt(boyut * 0.8f);

        if (arkaPlan == null)
        {
            arkaPlan = new Texture2D(1, 1);
            arkaPlan.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.18f, 0.96f));
            arkaPlan.Apply();
        }
    }

    // ---- Bekleme odası ----
    void BeklemeEkrani(int boyut)
    {
        float w = Screen.width, h = Screen.height;
        int alt = Mathf.RoundToInt(boyut * 0.8f);

        GUI.Label(new Rect(0, h * 0.06f, w, h * 0.18f), $"<size={boyut * 3}><b>DECKORATE</b></size>", ortaStil);

        if (IsHost)
        {
            hostIp ??= BaglantiMenusu.YerelIpBul();
            bool kopyalandi = Time.time < kopyalandiBitis;
            string ipYazi = kopyalandi
                ? "<color=#5f5><b>✓ Kopyalandı!</b></color>"
                : $"<color=#fd5>Host IP:  <b>{hostIp}</b></color>   <color=#aab>(kopyalamak için tıkla)</color>";

            float bw = Mathf.Min(w * 0.8f, alt * 26f), bh = alt * 2.2f;
            if (GUI.Button(new Rect((w - bw) / 2f, h * 0.24f, bw, bh), ipYazi, ipButonStil))
            {
                GUIUtility.systemCopyBuffer = hostIp;
                kopyalandiBitis = Time.time + 1.5f;
            }
        }

        var oyuncular = SiraliOyuncular();
        string yazi = $"<color=#9ab>OYUNCULAR BEKLENİYOR  ({oyuncular.Count}/{MAX_OYUNCU})</color>\n\n";

        OyuncuLobi ben = null;
        foreach (var o in oyuncular)
        {
            string durum = o.hazir.Value ? "<color=#5f5><b>HAZIR</b></color>" : "<color=#888>bekliyor...</color>";
            yazi += $"{OyuncuAdi(o)}     {durum}\n";
            if (o.IsOwner) ben = o;
        }
        for (int i = oyuncular.Count; i < MAX_OYUNCU; i++)
            yazi += "<color=#445>□  boş yer</color>\n";

        yazi += "\n";
        if (oyuncular.Count < MIN_OYUNCU)
            yazi += $"<size={alt}><color=#fa5>Başlamak için en az {MIN_OYUNCU} oyuncu gerekli</color></size>\n";

        if (ben != null)
            yazi += ben.hazir.Value
                ? $"<size={alt}><color=#ccc>[R] Hazırı iptal et</color></size>\n"
                : $"<size={alt}><b>[R] HAZIR OL</b></size>\n";

        yazi += $"<size={alt}><color=#778>[ESC] Menüye dön</color></size>";

        GUI.Label(new Rect(0, h * 0.37f, w, h * 0.6f), yazi, ortaStil);
    }

    // ---- Duraklatma ekranı: boyama durumu + oylama ----
    void DurdurulduEkrani(int boyut)
    {
        float w = Screen.width, h = Screen.height;
        int alt = Mathf.RoundToInt(boyut * 0.8f);
        var grid = BoyaGrid.Instance;
        int toplam = grid != null ? grid.ToplamKaro : 1;

        string yazi = $"<size={boyut * 2}><b>OYUN DURDURULDU</b></size>\n\n";
        yazi += "<color=#9ab>BOYAMA DURUMU</color>\n\n";

        OyuncuLobi ben = null;
        int bos = toplam;
        foreach (var o in SiraliOyuncular())
        {
            int n = grid != null ? grid.Say(o.Renk) : 0;
            bos -= n;
            int yuzde = n * 100 / toplam;

            // Basit yüzde çubuğu: ▮▮▮▮▯▯▯▯▯▯
            int dolu = Mathf.Clamp(Mathf.RoundToInt(yuzde / 10f), 0, 10);
            string hex = ColorUtility.ToHtmlStringRGB(Renkler.Al(o.Renk));
            string cubuk = $"<color=#{hex}>{new string('▮', dolu)}</color><color=#334>{new string('▯', 10 - dolu)}</color>";

            string oylar = (o.durdur.Value ? "" : "  <color=#5f5>▶ devam</color>") +
                           (o.cikis.Value ? "  <color=#f66>✖ çıkış</color>" : "");

            yazi += $"{OyuncuAdi(o)}   {cubuk}  <b>%{yuzde}</b>  <color=#889>({n} karo)</color>{oylar}\n";
            if (o.IsOwner) ben = o;
        }
        yazi += $"<color=#667>Boş alan: %{Mathf.Max(0, bos) * 100 / toplam}</color>\n\n";

        int devamOy = OySayisi(o => !o.durdur.Value);
        int cikisOy = OySayisi(o => o.cikis.Value);
        yazi += $"<size={alt}>Devam etmek için herkes <b>[ESC]</b>   ({devamOy}/{OyuncuSayisi})</size>\n";
        yazi += $"<size={alt}>Oyundan çıkmak için herkes <b>[Q]</b>   ({cikisOy}/{OyuncuSayisi})</size>\n";

        if (ben != null)
        {
            string benimOy = !ben.durdur.Value ? "devam" : ben.cikis.Value ? "çıkış" : "henüz oy vermedin";
            yazi += $"\n<size={alt}><color=#aab>Senin oyun: {benimOy}</color></size>";
        }

        GUI.Label(new Rect(0, h * 0.08f, w, h * 0.9f), yazi, ortaStil);
    }

    static System.Collections.Generic.List<OyuncuLobi> SiraliOyuncular()
    {
        var liste = OyuncuLobi.Hepsi;
        liste.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
        return liste;
    }

    static string OyuncuAdi(OyuncuLobi o)
    {
        string hex = ColorUtility.ToHtmlStringRGB(Renkler.Al(o.Renk));
        string sen = o.IsOwner ? " <color=#ccc>(sen)</color>" : "";
        return $"<color=#{hex}>■  <b>{Renkler.Isim(o.Renk)}</b></color>{sen}";
    }
}