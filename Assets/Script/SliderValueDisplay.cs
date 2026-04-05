using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SliderValueDisplay : MonoBehaviour
{
    public TMP_Text textToUpdate;
    public string prefix = "";
    public string suffix = "";

    [Header("Format du nombre")]
    [Tooltip("Mettez '0' pour un entier, '0.0' pour 1 chiffre après la virgule, '0.00' pour 2 chiffres...")]
    public string numberFormat = "0.0";

    public void UpdateText(float value)
    {
        if (textToUpdate != null)
        {
            // On utilise la variable numberFormat pour décider de l'aspect
            textToUpdate.text = prefix + value.ToString(numberFormat) + suffix;
        }
    }
}