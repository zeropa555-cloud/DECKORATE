// ============================================================================
// DECKORATE · OyunSesi.cs
// Mekanik: Oyun içi sesler: konumlu (yakındaki yüksek, uzaktaki kısık) ve konumsuz (geri sayım,
//          başla).
// Neden:   4 kişilik kaosta neyin sana yakın olduğunu sesle de anlayabilmek için.
// ============================================================================

using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// DECKORATE - Oyun içi sesler
// Ses dosyaları "Assets/Resources/Sesler/" klasöründe olmalı (oyun_*.wav)
// Kendine yakın olan sesleri yüksek, uzaktakileri daha kısık duyarsın.
// Ses seviyesi Ayarlar'daki "Efektler" kaydırıcısına bağlı.
public static class OyunSesi
{
    public enum Tur : byte
    {
        Kart, Altin, Boya, AltinBoya, It, Tut, Firlat, Dusme, AltinSacil, Bip, Basla, Patlama,
        Atil, Kalkan, KalkanSekme, Sok
    }

    static readonly Dictionary<Tur, string> dosyalar = new Dictionary<Tur, string>
    {
        { Tur.Kart,       "oyun_kart" },
        { Tur.Altin,      "oyun_altin" },
        { Tur.Boya,       "oyun_boya" },
        { Tur.AltinBoya,  "oyun_altin_boya" },
        { Tur.It,         "oyun_it" },
        { Tur.Tut,        "oyun_tut" },
        { Tur.Firlat,     "oyun_firlat" },
        { Tur.Dusme,      "oyun_dusme" },
        { Tur.AltinSacil, "oyun_altin_sacil" },
        { Tur.Bip,        "oyun_bip" },
        { Tur.Basla,      "oyun_basla" },
        { Tur.Patlama,    "oyun_patlama" },
        { Tur.Atil,       "oyun_atil" },
        { Tur.Kalkan,     "oyun_kalkan" },
        { Tur.KalkanSekme,"oyun_kalkan_sekme" },
        { Tur.Sok,        "oyun_sok" },
    };

    static readonly Dictionary<Tur, AudioClip> sesler = new Dictionary<Tur, AudioClip>();
    static AudioSource kaynak;

    // Konumsuz (herkese aynı yükseklikte): geri sayım, başla
    public static void Cal(Tur tur) => Oynat(tur, 1f);

    // Konumlu: kendi karakterine yakınsa yüksek, uzaksa kısık
    public static void Cal(Tur tur, Vector3 konum)
    {
        float carpan = 1f;
        var ben = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClient?.PlayerObject : null;
        if (ben != null)
        {
            float mesafe = Vector3.Distance(ben.transform.position, konum);
            carpan = Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(2f, 25f, mesafe));
        }
        Oynat(tur, carpan);
    }

    static void Oynat(Tur tur, float carpan)
    {
        if (kaynak == null)
        {
            var go = new GameObject("OyunSesi");
            Object.DontDestroyOnLoad(go);
            kaynak = go.AddComponent<AudioSource>();
            kaynak.playOnAwake = false;
            kaynak.spatialBlend = 0f;
        }

        if (!sesler.TryGetValue(tur, out var ses))
        {
            ses = Resources.Load<AudioClip>("Sesler/" + dosyalar[tur]);
            sesler[tur] = ses;
            if (ses == null) Debug.LogWarning($"[DECKORATE] Ses bulunamadı: Resources/Sesler/{dosyalar[tur]}.wav");
        }
        if (ses == null) return;

        kaynak.PlayOneShot(ses, Ayarlar.EfektSesi * carpan);
    }
}
