using UnityEngine;

public class NpcMovement : MonoBehaviour
{
    public float speed;
    public NpcTrafficSystem trafficZone;

    private Animator animator;

    void Start()
    {
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (NpcTrafficSystem.IsPaused)
        {
            if (animator != null) animator.speed = 0f; // On gèle l'animation
            return; // On arrête l'exécution de l'Update ici
        }

        // Si ce n'est pas en pause, on reprend normalement
        if (animator != null) animator.speed = 1f; // On remet l'animation à sa vitesse normale
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // --- Logique de destruction ---

        Vector3 npcLocalPosition = trafficZone.transform.InverseTransformPoint(transform.position);
        Bounds localBounds = new Bounds(trafficZone.spawnArea.center, trafficZone.spawnArea.size);

        if (!localBounds.Contains(npcLocalPosition))
        {
            // On se désinscrit de la liste avant de se détruire
            trafficZone.UnregisterNpc(this);
            Destroy(gameObject);
        }
    }
}