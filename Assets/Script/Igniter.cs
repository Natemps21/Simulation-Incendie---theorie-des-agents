using UnityEngine;
using System.Collections.Generic;

public class Igniter : MonoBehaviour
{
    public GameObject firePrefab;
    public GameObject smokePrefab;
    public List<Transform> startPoints;

    void Start()
    {
        Invoke("StartFire", 1.0f);
    }

    void StartFire() // Ou le nom de votre fonction
    {
        if (startPoints.Count > 0)
        {
            Transform p = startPoints[Random.Range(0, startPoints.Count)];

            Instantiate(firePrefab, p.position, Quaternion.identity);
            RapportManager.NbFeu++; // <--- AJOUTER CECI

            Instantiate(smokePrefab, p.position + Vector3.up * 0.5f, Quaternion.identity);
            RapportManager.NbFume++; // <--- AJOUTER CECI
        }
    }
}