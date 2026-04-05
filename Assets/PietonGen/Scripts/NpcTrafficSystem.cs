using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class NpcTrafficSystem : MonoBehaviour
{
    [Header("Configuration de la zone")]
    public BoxCollider spawnArea;

    [Header("Configuration du trafic")]
    public TrafficDirection trafficDirection = TrafficDirection.TwoWay;
    [Range(0.1f, 10f)]
    public float density = 1f;
    public float npcSpeed = 2f;

    [Header("PNJ et probabilités d'apparition")]
    public List<NpcToSpawn> npcPrefabs;

    [Header("Contrôle du Système")]
    [Tooltip("Permet d'activer ou de désactiver le système au démarrage.")]
    public bool isSystemActive = true;

    // --- VARIABLES DE CONTRÔLE ---

    // Variable statique : partagée par tous les scripts de ce type.
    // Si on met en pause, TOUS les PNJ de TOUTES les zones s'arrêtent.
    public static bool IsPaused { get; private set; } = false;

    // Liste pour suivre les PNJ que ce système a créés
    private List<NpcMovement> activeNpcs = new List<NpcMovement>();
    private Coroutine spawningCoroutine;

    private TrafficControls inputActions;

    // --- MÉTHODES DE DÉMARRAGE ET DE CONTRÔLE ---
    private void Awake()
    {
        // On initialise notre objet d'actions
        inputActions = new TrafficControls();

        // On s'abonne aux événements : quand une action est "performed" (effectuée),
        // on appelle la méthode correspondante.
        inputActions.TrafficSystem.TogglePause.performed += ctx => TogglePauseState();
        inputActions.TrafficSystem.ToggleSystem.performed += ctx => ToggleSystemState();
    }

    // On active les actions quand l'objet est activé
    private void OnEnable()
    {
        inputActions.TrafficSystem.Enable();
    }

    // On désactive les actions quand l'objet est désactivé (très important !)
    private void OnDisable()
    {
        inputActions.TrafficSystem.Disable();
    }

    private void Start()
    {
        if (spawnArea == null) spawnArea = GetComponent<BoxCollider>();

        // Active le système au démarrage si la case est cochée
        if (isSystemActive)
        {
            StartSpawning();
        }
    }

    private void Update() { }

    private void TogglePauseState()
    {
        IsPaused = !IsPaused;
        Debug.Log(IsPaused ? "PNJ en Pause" : "Reprise du mouvement des PNJ");
    }

    private void ToggleSystemState()
    {
        if (isSystemActive)
        {
            DisableSystem();
        }
        else
        {
            EnableSystem();
        }
    }

    public void EnableSystem()
    {
        if (isSystemActive) return; // Déjà actif

        isSystemActive = true;
        StartSpawning();
        Debug.Log("Système de trafic activé.", this);
    }

    public void DisableSystem()
    {
        if (!isSystemActive) return; // Déjà inactif

        isSystemActive = false;
        StopSpawning();
        ClearAllNpcs();
        Debug.Log("Système de trafic désactivé et PNJ supprimés.", this);
    }

    // --- LOGIQUE D'APPARITION (SPAWNING) ---

    private void StartSpawning()
    {
        // On s'assure qu'il n'y a pas déjà une coroutine qui tourne
        if (spawningCoroutine == null)
        {
            spawningCoroutine = StartCoroutine(SpawnNpcs());
        }
    }

    private void StopSpawning()
    {
        if (spawningCoroutine != null)
        {
            StopCoroutine(spawningCoroutine);
            spawningCoroutine = null;
        }
    }

    private System.Collections.IEnumerator SpawnNpcs()
    {
        while (true)
        {
            float waitTime = 1f / density;
            yield return new WaitForSeconds(waitTime);

            // On ne fait apparaître des PNJ que si le système n'est pas en pause
            if (!IsPaused && isSystemActive)
            {
                SpawnSingleNpc();
            }
        }
    }

    private void SpawnSingleNpc()
    {
        if (npcPrefabs == null || npcPrefabs.Count == 0) return;

        GameObject npcPrefab = GetRandomNpc();
        if (npcPrefab == null) return;

        bool spawnOnStartSide = (trafficDirection == TrafficDirection.OneWay) || (Random.value > 0.5f);
        Vector3 spawnPosition = GetSpawnPosition(spawnOnStartSide);
        Quaternion spawnRotation = Quaternion.LookRotation(spawnOnStartSide ? transform.forward : -transform.forward);

        GameObject newNpc = Instantiate(npcPrefab, spawnPosition, spawnRotation);
        NpcMovement npcMovement = newNpc.AddComponent<NpcMovement>();
        npcMovement.speed = this.npcSpeed;
        npcMovement.trafficZone = this;

        // On ajoute le PNJ fraîchement créé à notre liste de suivi
        activeNpcs.Add(npcMovement);
    }

    // --- GESTION DE LA LISTE DE PNJ ---

    // Appelée par NpcMovement juste avant sa destruction
    public void UnregisterNpc(NpcMovement npc)
    {
        if (activeNpcs.Contains(npc))
        {
            activeNpcs.Remove(npc);
        }
    }

    private void ClearAllNpcs()
    {
        // On parcourt la liste en sens inverse car on la modifie en même temps
        for (int i = activeNpcs.Count - 1; i >= 0; i--)
        {
            if (activeNpcs[i] != null) // Sécurité
            {
                Destroy(activeNpcs[i].gameObject);
            }
        }
        activeNpcs.Clear(); // On vide la liste
    }

    // Le reste du script (GetRandomNpc, GetSpawnPosition, OnDrawGizmos...) reste inchangé
    private GameObject GetRandomNpc()
    {
        if (npcPrefabs == null || npcPrefabs.Count == 0) return null;
        int randomIndex = Random.Range(0, npcPrefabs.Count);
        return npcPrefabs[randomIndex].npcPrefab;
    }

    private Vector3 GetSpawnPosition(bool onStartSide)
    {
        Vector3 localCenter = spawnArea.center;
        Vector3 localSize = spawnArea.size;
        float randomLocalX = Random.Range(localCenter.x - localSize.x / 2, localCenter.x + localSize.x / 2);
        float localY = localCenter.y;
        float localZ = onStartSide ? (localCenter.z - localSize.z / 2) : (localCenter.z + localSize.z / 2);
        Vector3 localSpawnPoint = new Vector3(randomLocalX, localY, localZ);
        return transform.TransformPoint(localSpawnPoint);
    }

    private void OnDrawGizmos()
    {
        if (spawnArea == null) return;
        Gizmos.color = isSystemActive ? new Color(0, 1, 0, 0.3f) : new Color(1, 0, 0, 0.3f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(spawnArea.center, spawnArea.size);
    }
}

// Les classes de support restent les mêmes
public enum TrafficDirection { OneWay, TwoWay }

[System.Serializable]
public struct NpcToSpawn
{
    public GameObject npcPrefab;
    [Range(1, 100)]
    public int spawnWeight;
}