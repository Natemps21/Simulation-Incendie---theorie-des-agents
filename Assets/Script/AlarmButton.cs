using UnityEngine;

public class AlarmButton : MonoBehaviour
{
    private bool isActivated = false;

    public void Activate()
    {
        if (isActivated) return;

        Debug.Log(">>> BOUTON : J'ai été activé physiquement !");
        isActivated = true;

        // 1. Changement visuel
        Renderer rend = GetComponent<Renderer>();
        if (rend != null) rend.material.color = Color.red;

        // 2. APPEL AU MANAGER (C'est ici que ça se joue)
        if (SimulationManager.Instance != null)
        {
            Debug.Log(">>> BOUTON : J'appelle le Manager pour sonner l'alerte !");
            SimulationManager.Instance.TriggerAlarm();
        }
        else
        {
            Debug.LogError(">>> ERREUR : Je ne trouve pas le SimulationManager !");
        }
    }

    void OnMouseDown()
    {
        Activate();
    }
}