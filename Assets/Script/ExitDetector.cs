using UnityEngine;

public class ExitDetector : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        // Si c'est un humain (Prof ou Eleve)
        if (other.CompareTag("Prof") || other.CompareTag("Eleve"))
        {
            // On incrémente le compteur de sauvés
            if (SimulationManager.Instance != null)
            {
                SimulationManager.NbSauves++;
            }

            // On détruit l'agent pour alléger la simulation (il est "sorti")
            Destroy(other.gameObject);
        }
    }
}