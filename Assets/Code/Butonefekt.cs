// ============================================================================
// DECKORATE · Butonefekt.cs
// Mekanik: Buton efekti: üstüne gelince büyür, basınca küçülür, istenirse nabız atar.
// Neden:   Butonların tıklanabilir olduğunu hissettirmek için; MenuAnimasyon bunu tüm butonlara
//          ekler.
// ============================================================================

using UnityEngine;
using UnityEngine.EventSystems;

// DECKORATE - Buton efekti: üstüne gelince büyür, basınca küçülür, istenirse nabız atar
// MenuAnimasyon bunu bütün butonlara otomatik ekler.
public class ButonEfekt : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public bool nabiz;                 // dikkat çeksin diye hafifçe büyüyüp küçülsün
    [SerializeField] float ustundeOlcek = 1.08f;
    [SerializeField] float basinceOlcek = 0.94f;

    Vector3 ilkOlcek;
    float hedef = 1f, mevcut = 1f;
    bool ustunde;

    void Awake() => ilkOlcek = transform.localScale;

    public void OnPointerEnter(PointerEventData e) { ustunde = true; hedef = ustundeOlcek; ArayuzSesi.Cal(ArayuzSesi.Tur.Ustune); }
    public void OnPointerClick(PointerEventData e) => ArayuzSesi.Cal(ArayuzSesi.Tur.Tik);
    public void OnPointerExit(PointerEventData e)  { ustunde = false; hedef = 1f; }
    public void OnPointerDown(PointerEventData e)  { hedef = basinceOlcek; }
    public void OnPointerUp(PointerEventData e)    { hedef = ustunde ? ustundeOlcek : 1f; }

    void OnDisable()
    {
        ustunde = false;
        hedef = mevcut = 1f;
        transform.localScale = ilkOlcek;
    }

    void Update()
    {
        mevcut = Mathf.Lerp(mevcut, hedef, 1f - Mathf.Exp(-15f * Time.unscaledDeltaTime));
        float n = nabiz && !ustunde ? 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.035f : 1f;
        transform.localScale = ilkOlcek * (mevcut * n);
    }
}
