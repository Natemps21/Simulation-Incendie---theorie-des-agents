using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class SmartPropagator : MonoBehaviour
{
    [Header("Configuration")]
    public GameObject childPrefab;
    public float baseTimeBetweenSpawns = 4.0f;

    [Header("Zone d'Apparition")]
    public float minSpawnRadius = 1.0f;
    public float maxSpawnRadius = 1.5f;

    [Header("Filtres")]
    public LayerMask obstacleLayer;
    public float checkRadius = 0.2f;

    private int childrenSpawned = 0;
    private int maxChildrenLimit;

    void Start()
    {
        if (childPrefab == null) return;

        // Récupération des paramètres globaux
        if (SimulationManager.Instance != null)
        {
            maxChildrenLimit = SimulationManager.Instance.GlobalMaxChildren;
            float speedFactor = SimulationManager.Instance.GlobalFireSpeed;
            if (speedFactor > 0.1f) baseTimeBetweenSpawns /= speedFactor;
        }
        else
        {
            maxChildrenLimit = 3;
        }

        StartCoroutine(LifeCycle());
    }

    IEnumerator LifeCycle()
    {
        yield return new WaitForSeconds(Random.Range(0f, 1f));

        while (childrenSpawned < maxChildrenLimit)
        {
            yield return new WaitForSeconds(baseTimeBetweenSpawns);

            // Pause
            while (SimulationManager.Instance != null && SimulationManager.Instance.IsPaused)
            {
                yield return null;
            }

            TryToSpawnChild();
        }
    }

    void TryToSpawnChild()
    {
        for (int i = 0; i < 5; i++)
        {
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            float randomDistance = Random.Range(minSpawnRadius, maxSpawnRadius);
            Vector3 randomOffset = new Vector3(randomDir.x, 0, randomDir.y) * randomDistance;
            Vector3 approximatePos = transform.position + randomOffset;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(approximatePos, out hit, 3.0f, NavMesh.AllAreas))
            {
                Vector3 finalTargetPos = hit.position;
                Vector3 rayStart = transform.position + Vector3.up * 0.5f;
                Vector3 rayEnd = finalTargetPos + Vector3.up * 0.5f;

                if (Physics.Linecast(rayStart, rayEnd, obstacleLayer)) continue;

                if (!IsSpaceOccupied(finalTargetPos))
                {
                    Spawn(finalTargetPos);
                    childrenSpawned++;
                    return;
                }
            }
        }
    }

    bool IsSpaceOccupied(Vector3 pos)
    {
        Collider[] hits = Physics.OverlapSphere(pos, checkRadius);
        foreach (var col in hits)
        {
            if (col.CompareTag(gameObject.tag)) return true;
        }
        return false;
    }

    void Spawn(Vector3 pos)
    {
        Instantiate(childPrefab, pos, Quaternion.identity);

        // --- COMPTAGE DIRECT (INFAILLIBLE) ---
        if (gameObject.CompareTag("Fire"))
        {
            SimulationManager.NbFeu++;
        }
        else if (gameObject.CompareTag("Smoke"))
        {
            SimulationManager.NbFume++;
        }
    }
}