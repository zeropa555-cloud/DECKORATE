// ============================================================================
// DECKORATE · ModIkonu.cs
// Mekanik: Oyun modu kartındaki simge: hafifçe sallanır, mod seçiliyse büyür.
// Neden:   Hangi modun seçili olduğunu yazı okumadan görmek için.
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

// DECKORATE - Oyun modu kartındaki emoji tarzı simge
// Resim "Assets/Resources/Ikonlar/<ikon>.png" dosyasından yüklenir (içe aktarma ayarı fark etmez).
// Hafifçe sallanır; kartın modu seçiliyse biraz büyür.
[RequireComponent(typeof(Image))]
public class ModIkonu : MonoBehaviour
{
    [SerializeField] public string ikon = "mod_herkes";
    [SerializeField] public int mod = -1; // hangi modun simgesi (seçiliyse büyür)

    Image img;
    float faz, olcek = 1f;

    void Awake()
    {
        img = GetComponent<Image>();
        img.raycastTarget = false;
        faz = Random.value * 10f;

        var doku = Resources.Load<Texture2D>("Ikonlar/" + ikon);
        if (doku == null)
        {
            Debug.LogWarning($"[DECKORATE] Simge bulunamadı: Resources/Ikonlar/{ikon}.png");
            img.enabled = false;
            return;
        }
        img.sprite = Sprite.Create(doku, new Rect(0, 0, doku.width, doku.height), new Vector2(0.5f, 0.5f), 100f);
        img.preserveAspect = true;
        img.color = Color.white;
    }

    void Update()
    {
        bool secili = mod >= 0 && (int)ModAyari.Secili == mod;
        olcek = Mathf.Lerp(olcek, secili ? 1.18f : 1f, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        float t = Time.unscaledTime * (secili ? 3.5f : 1.8f) + faz;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t) * (secili ? 8f : 4f));
        transform.localScale = Vector3.one * olcek * (1f + Mathf.Sin(t * 1.3f) * 0.03f);
    }
}
