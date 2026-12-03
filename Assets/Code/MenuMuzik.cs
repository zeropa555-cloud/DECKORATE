// ============================================================================
// DECKORATE · MenuMuzik.cs
// Mekanik: Menü müziği: açılışta yavaşça yükselir, ayarlardaki müzik sesine göre çalar.
// Neden:   Menüye ani bir ses patlamasıyla girmemek için.
// ============================================================================

using UnityEngine;

// DECKORATE - Menü müziği
// Menüdeki bir objeye (ör. MenuYonetici) ekle, "Muzik" alanına DeckorateMenu.ogg dosyasını sürükle.
// Ses seviyesi Ayarlar'daki "Müzik" kaydırıcısına göre anında değişir. Açılışta yavaşça yükselir.
[RequireComponent(typeof(AudioSource))]
public class MenuMuzik : MonoBehaviour
{
    [SerializeField] AudioClip muzik;
    [SerializeField] float acilisSuresi = 1.5f; // sesin sıfırdan yükselme süresi

    AudioSource kaynak;
    float carpan;

    void Awake()
    {
        kaynak = GetComponent<AudioSource>();
        kaynak.clip = muzik;
        kaynak.loop = true;
        kaynak.playOnAwake = false;
        kaynak.spatialBlend = 0f; // 2D ses, kamera nerede olursa olsun aynı
        kaynak.volume = 0f;
    }

    void Start()
    {
        if (kaynak.clip != null) kaynak.Play();
    }

    void Update()
    {
        // Yavaşça aç (fade in), sonra ayardaki müzik sesine göre çal
        carpan = Mathf.MoveTowards(carpan, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, acilisSuresi));
        kaynak.volume = Ayarlar.MuzikSesi * carpan;
    }
}
