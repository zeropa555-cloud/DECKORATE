using UnityEngine;

public class TileClick : MonoBehaviour
{
    public Material kirmiziMat;
    public Material maviMat; // Mavi oyuncu için yeni kutumuz

    // OnMouseOver, farenin imleci bu küpün üzerindeyken sürekli olarak çalışır.
    void OnMouseOver()
    {
        // Input.GetMouseButtonDown(0) -> Farenin SOL tuşuna basıldı mı?
        if (Input.GetMouseButtonDown(0))
        {
            GetComponent<Renderer>().material = kirmiziMat;
        }
        
        // Input.GetMouseButtonDown(1) -> Farenin SAĞ tuşuna basıldı mı?
        else if (Input.GetMouseButtonDown(1))
        {
            GetComponent<Renderer>().material = maviMat;
        }
    }
}