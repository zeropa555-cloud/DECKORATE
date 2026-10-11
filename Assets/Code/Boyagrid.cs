using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// DECKORATE - Kare kare boyanan savaş alanı
// Karoların kime ait olduğu sunucuda tutulur, herkese otomatik senkronlanır.
public class BoyaGrid : NetworkBehaviour
{
    public static BoyaGrid Instance { get; private set; }

    [SerializeField] int genislik = 20;
    [SerializeField] int yukseklik = 30;
    [SerializeField] float hucreBoyutu = 1f;

    [Tooltip("Boş bırakılırsa URP/Lit ile otomatik oluşturulur. İstersen ZeminMat gibi bir materyal sürükle.")]
    [SerializeField] Material karoMateryali;

    NetworkList<byte> hucreler;
    Renderer[] karolar;

    void Awake()
    {
        Instance = this;
        hucreler = new NetworkList<byte>();
        KarolariOlustur();
    }

    // Build'de mor (pembe) görünmesin diye karolara URP uyumlu materyal veriyoruz.
    // CreatePrimitive'in kendi materyali eski "Standard" shader'ı kullanıyor, URP build'inde o yok -> mor çıkar.
    Material KaroMateryali()
    {
        if (karoMateryali != null) return karoMateryali;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (shader == null) shader = Shader.Find("Standard"); // URP yoksa (Built-in proje)

        karoMateryali = new Material(shader) { name = "KaroMateryali (otomatik)" };
        return karoMateryali;
    }

    void KarolariOlustur()
    {
        var materyal = KaroMateryali();
        karolar = new Renderer[genislik * yukseklik];
        Vector3 bas = Baslangic();

        for (int z = 0; z < yukseklik; z++)
        for (int x = 0; x < genislik; x++)
        {
            var karo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(karo.GetComponent<Collider>()); // fiziğe gerek yok
            karo.name = $"Karo_{x}_{z}";
            karo.transform.SetParent(transform, false);
            karo.transform.position = bas + new Vector3(x * hucreBoyutu, -0.1f, z * hucreBoyutu);
            karo.transform.localScale = new Vector3(hucreBoyutu * 0.94f, 0.2f, hucreBoyutu * 0.94f);

            var r = karo.GetComponent<Renderer>();
            r.sharedMaterial = materyal;
            karolar[x + z * genislik] = r;
            KaroyuBoya(x + z * genislik, Renkler.BOS, false);
        }

        ZeminVeKenarOlustur(materyal);
    }

    // Arenanın altında koyu bir taban ve etrafında beyaz kenarlık (tahta oyun gibi görünsün)
    void ZeminVeKenarOlustur(Material materyal)
    {
        float w = genislik * hucreBoyutu, h = yukseklik * hucreBoyutu;

        Parca("Taban", new Vector3(0, -0.45f, 0), new Vector3(w + 1.4f, 0.5f, h + 1.4f), new Color(0.16f, 0.19f, 0.33f));

        var kenarRengi = new Color(0.95f, 0.96f, 1f);
        float k = 0.5f, y = -0.08f, ky = 0.3f;
        Parca("KenarSol", new Vector3(-(w + k) / 2f, y, 0), new Vector3(k, ky, h + 2 * k), kenarRengi);
        Parca("KenarSag", new Vector3((w + k) / 2f, y, 0), new Vector3(k, ky, h + 2 * k), kenarRengi);
        Parca("KenarAlt", new Vector3(0, y, -(h + k) / 2f), new Vector3(w, ky, k), kenarRengi);
        Parca("KenarUst", new Vector3(0, y, (h + k) / 2f), new Vector3(w, ky, k), kenarRengi);

        void Parca(string ad, Vector3 konum, Vector3 olcek, Color renk)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = ad;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = konum;
            go.transform.localScale = olcek;
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = materyal;
            rend.material.color = renk;
        }
    }

    // ---------------- Boyanınca karonun "zıplama" animasyonu ----------------
    float[] zipla;                       // her karonun kalan zıplama süresi
    readonly List<int> ziplayanlar = new List<int>();
    const float ZIPLAMA_SURESI = 0.3f;

    void Update()
    {
        for (int n = ziplayanlar.Count - 1; n >= 0; n--)
        {
            int i = ziplayanlar[n];
            zipla[i] -= Time.deltaTime;
            float t = Mathf.Clamp01(1f - zipla[i] / ZIPLAMA_SURESI);
            float yukseklik = 0.2f * (1f + 2.2f * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f));

            var tr = karolar[i].transform;
            var sc = tr.localScale; sc.y = yukseklik; tr.localScale = sc;
            var p = tr.localPosition; p.y = -0.2f + yukseklik / 2f; tr.localPosition = p;

            if (zipla[i] <= 0f)
            {
                sc.y = 0.2f; tr.localScale = sc;
                p.y = -0.1f; tr.localPosition = p;
                ziplayanlar.RemoveAt(n);
            }
        }
    }

    Vector3 Baslangic() => transform.position + new Vector3(
        -(genislik - 1) * hucreBoyutu / 2f, 0f, -(yukseklik - 1) * hucreBoyutu / 2f);

    public override void OnNetworkSpawn()
    {
        if (IsServer && hucreler.Count == 0)
            for (int i = 0; i < karolar.Length; i++) hucreler.Add(Renkler.BOS);

        hucreler.OnListChanged += Degisti;
        TumunuYenile(); // sonradan katılan herkes mevcut boyayı görsün (zıplamadan)
    }

    public override void OnNetworkDespawn()
    {
        hucreler.OnListChanged -= Degisti;
    }

    void Degisti(NetworkListEvent<byte> e)
    {
        if (e.Type == NetworkListEvent<byte>.EventType.Value ||
            e.Type == NetworkListEvent<byte>.EventType.Add)
            KaroyuBoya(e.Index, e.Value, e.Type == NetworkListEvent<byte>.EventType.Value);
        else
            TumunuYenile();
    }

    void TumunuYenile()
    {
        for (int i = 0; i < hucreler.Count && i < karolar.Length; i++)
            KaroyuBoya(i, hucreler[i], false);
    }

    void KaroyuBoya(int i, byte renk, bool ziplat)
    {
        if (i < 0 || i >= karolar.Length) return;

        // Dama tahtası etkisi: her ikinci karo bir tık koyu
        int x = i % genislik, z = i / genislik;
        Color c = Renkler.Al(renk);
        if ((x + z) % 2 == 1) c = new Color(c.r * 0.9f, c.g * 0.9f, c.b * 0.9f, 1f);
        karolar[i].material.color = c;

        if (ziplat && renk != Renkler.BOS)
        {
            zipla ??= new float[karolar.Length];
            if (zipla[i] <= 0f) ziplayanlar.Add(i);
            zipla[i] = ZIPLAMA_SURESI;
        }
    }

    // SADECE SUNUCU çağırır: merkezin etrafındaki karoları boyar
    // yaricap 1 = 3x3, yaricap 2 = 5x5
    public void Boya(Vector3 merkez, int yaricap, byte renk)
    {
        if (!IsServer) return;

        Vector3 bas = Baslangic();
        int cx = Mathf.RoundToInt((merkez.x - bas.x) / hucreBoyutu);
        int cz = Mathf.RoundToInt((merkez.z - bas.z) / hucreBoyutu);

        for (int dz = -yaricap; dz <= yaricap; dz++)
        for (int dx = -yaricap; dx <= yaricap; dx++)
        {
            int x = cx + dx, z = cz + dz;
            if (x < 0 || x >= genislik || z < 0 || z >= yukseklik) continue;

            int i = x + z * genislik;
            if (hucreler[i] != renk) hucreler[i] = renk;
        }
    }

    public int ToplamKaro => genislik * yukseklik;

    public int Say(byte renk)
    {
        int n = 0;
        for (int i = 0; i < hucreler.Count; i++)
            if (hucreler[i] == renk) n++;
        return n;
    }
}
