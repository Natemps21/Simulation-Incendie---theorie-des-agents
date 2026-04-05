using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class DoorBehavior : MonoBehaviour
{
    [Header("Paramètres")]
    [SerializeField] private float rayonDetection = 2f; // Distance à laquelle la porte détecte les personnages
    [SerializeField] private float tempsFermeture = 2f; // Temps avant de fermer la porte après le passage
    [SerializeField] private bool porteOuverte = false;
    
    [Header("Animation (Optionnel)")]
    [SerializeField] private bool utiliserAnimation = false;
    [SerializeField] private Transform porteVisuelle; // GameObject à animer (si null, utilise le transform actuel)
    [SerializeField] private float vitesseOuverture = 90f; // Degrés par seconde
    [SerializeField] private float angleOuverture = 90f; // Angle d'ouverture en degrés
    [Tooltip("Rotation initiale de la porte (position fermée). Si (0,0,0), utilise la rotation actuelle au Start")]
    [SerializeField] private Vector3 rotationInitialeManuelle = Vector3.zero;
    
    private NavMeshObstacle navMeshObstacle;
    private Collider doorCollider; // Collider physique pour bloquer
    private Collider triggerCollider; // Collider trigger pour la détection
    private List<GameObject> personnagesProches = new List<GameObject>();
    private float tempsDerniereDetection = 0f;
    private Vector3 rotationInitiale;
    private Transform transformAAnimer; // Transform à animer
    private bool enAnimation = false;
    private List<Transform> tousLesTransformsAAnimer = new List<Transform>(); // Tous les transforms à animer (pour les portes doubles)
    private Dictionary<Transform, Vector3> rotationsInitiales = new Dictionary<Transform, Vector3>(); // Rotations initiales de chaque transform

    [Header("Navigation (Points d'approche)")]
    [SerializeField] private float offsetApproche = 1.2f; // distance de part et d'autre de la porte
    [SerializeField] private float rayonSampleNavMesh = 2.0f; // rayon pour trouver un point sur le NavMesh

    void Start()
    {
        // Récupérer ou créer le NavMesh Obstacle
        navMeshObstacle = GetComponent<NavMeshObstacle>();
        if (navMeshObstacle == null)
        {
            navMeshObstacle = gameObject.AddComponent<NavMeshObstacle>();
            navMeshObstacle.shape = NavMeshObstacleShape.Box;
            // Propriétés "carving" (les noms changent selon versions Unity)
            navMeshObstacle.carveOnlyStationary = true;
            navMeshObstacle.carvingMoveThreshold = 0.1f;
            navMeshObstacle.carvingTimeToStationary = 0.5f;
        }

        // IMPORTANT: pour "rebake" dynamiquement, il faut activer le carving.
        // Le NavMeshObstacle mettra à jour le NavMesh localement quand on l'active/désactive.
        navMeshObstacle.carving = true;
        // Réduction du délai de mise à jour (porte = obstacle stationnaire)
        navMeshObstacle.carveOnlyStationary = true;
        navMeshObstacle.carvingTimeToStationary = 0f;
        
        // Le NavMeshObstacle sera activé/désactivé selon l'état de la porte
        // Fermé = obstacle activé (bloque le pathfinding)
        // Ouvert = obstacle désactivé (permet le pathfinding)
        navMeshObstacle.enabled = !porteOuverte;
        Debug.Log($"[Porte {gameObject.name}] NavMesh Obstacle initialisé - État: {(navMeshObstacle.enabled ? "ACTIVÉ (porte fermée)" : "DÉSACTIVÉ (porte ouverte)")}");
        
        // Récupérer ou créer le collider physique pour bloquer les personnages
        Collider[] colliders = GetComponents<Collider>();
        doorCollider = null;
        triggerCollider = null;
        
        foreach (Collider col in colliders)
        {
            if (col.isTrigger)
            {
                triggerCollider = col;
            }
            else
            {
                doorCollider = col; // Collider physique
            }
        }
        
        // Si pas de collider physique, en créer un
        if (doorCollider == null)
        {
            BoxCollider physicalCollider = gameObject.AddComponent<BoxCollider>();
            physicalCollider.isTrigger = false; // Collider physique pour bloquer
            doorCollider = physicalCollider;
            Debug.LogWarning($"[Porte {gameObject.name}] Collider physique ajouté automatiquement");
        }
        
        // Si pas de collider trigger, en créer un pour la détection
        if (triggerCollider == null)
        {
            BoxCollider trigger = gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            // Agrandir légèrement le trigger pour la détection
            if (doorCollider is BoxCollider boxCol)
            {
                trigger.size = boxCol.size * 1.5f;
            }
            triggerCollider = trigger;
            Debug.LogWarning($"[Porte {gameObject.name}] Collider trigger ajouté automatiquement");
        }
        
        // Initialiser l'état de la porte
        if (!porteOuverte)
        {
            // Porte fermée : activer le collider physique pour bloquer
            if (doorCollider != null)
            {
                doorCollider.enabled = true;
            }
            // S'assurer que la porte est visuellement fermée
            if (utiliserAnimation && tousLesTransformsAAnimer.Count > 0)
            {
                foreach (Transform t in tousLesTransformsAAnimer)
                {
                    if (t != null && rotationsInitiales.ContainsKey(t))
                    {
                        t.localEulerAngles = rotationsInitiales[t];
                    }
                }
            }
        }
        else
        {
            // Porte ouverte : désactiver le collider physique
            if (doorCollider != null)
            {
                doorCollider.enabled = false;
            }
        }
        
        // Déterminer quel(s) transform(s) animer
        tousLesTransformsAAnimer.Clear();
        
        if (porteVisuelle != null)
        {
            transformAAnimer = porteVisuelle;
            tousLesTransformsAAnimer.Add(porteVisuelle);
        }
        else
        {
            // Si non spécifié, chercher automatiquement TOUS les enfants avec un MeshRenderer
            // (pour gérer les portes doubles ou les portes avec plusieurs parties)
            MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>();
            
            // Filtrer pour ne garder que les enfants directs (pas le parent)
            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer.transform != transform && renderer.transform.parent == transform)
                {
                    tousLesTransformsAAnimer.Add(renderer.transform);
                }
            }
            
            if (tousLesTransformsAAnimer.Count > 0)
            {
                // Utiliser le premier pour la compatibilité avec l'ancien code
                transformAAnimer = tousLesTransformsAAnimer[0];
                Debug.Log($"[Porte {gameObject.name}] {tousLesTransformsAAnimer.Count} porte(s) visuelle(s) trouvée(s) automatiquement");
            }
            else
            {
                // Si aucun enfant trouvé, chercher dans tous les enfants (même indirects)
                foreach (MeshRenderer renderer in renderers)
                {
                    if (renderer.transform != transform)
                    {
                        tousLesTransformsAAnimer.Add(renderer.transform);
                    }
                }
                
                if (tousLesTransformsAAnimer.Count > 0)
                {
                    transformAAnimer = tousLesTransformsAAnimer[0];
                    Debug.Log($"[Porte {gameObject.name}] {tousLesTransformsAAnimer.Count} porte(s) visuelle(s) trouvée(s) (enfants indirects)");
                }
                else
                {
                    // Sinon, utiliser le transform actuel
                    transformAAnimer = transform;
                    tousLesTransformsAAnimer.Add(transform);
                    Debug.LogWarning($"[Porte {gameObject.name}] Aucune porte visuelle trouvée, utilisation du transform actuel");
                }
            }
        }
        
        // Sauvegarder la rotation initiale pour l'animation de chaque transform
        rotationsInitiales.Clear();
        
        // Si une rotation initiale manuelle est définie, l'utiliser
        bool utiliserRotationManuelle = rotationInitialeManuelle != Vector3.zero;
        
        foreach (Transform transformAAnimer in tousLesTransformsAAnimer)
        {
            if (transformAAnimer != null)
            {
                if (utiliserRotationManuelle)
                {
                    // Utiliser la rotation manuelle définie
                    rotationsInitiales[transformAAnimer] = rotationInitialeManuelle;
                    // Appliquer cette rotation immédiatement si la porte est fermée
                    if (!porteOuverte)
                    {
                        transformAAnimer.localEulerAngles = rotationInitialeManuelle;
                    }
                }
                else
                {
                    // Utiliser la rotation actuelle comme position fermée
                    rotationsInitiales[transformAAnimer] = transformAAnimer.localEulerAngles;
                }
            }
        }
        
        // Pour la compatibilité avec l'ancien code
        if (transformAAnimer != null)
        {
            if (utiliserRotationManuelle)
            {
                rotationInitiale = rotationInitialeManuelle;
                if (!porteOuverte)
                {
                    transformAAnimer.localEulerAngles = rotationInitialeManuelle;
                }
            }
            else
            {
                rotationInitiale = transformAAnimer.localEulerAngles;
            }
        }
        
        // Détecter si la porte est déjà visuellement ouverte au démarrage
        // Si la rotation actuelle correspond à la position ouverte, ajuster la rotation initiale
        if (transformAAnimer != null && !utiliserRotationManuelle && tousLesTransformsAAnimer.Count > 0)
        {
            // Calculer quelle serait la rotation ouverte avec la rotation initiale actuelle
            float rotationInitialeY = rotationInitiale.y;
            float rotationOuverteAttendue = rotationInitialeY + angleOuverture;
            
            // Normaliser les angles
            while (rotationOuverteAttendue < 0) rotationOuverteAttendue += 360f;
            while (rotationOuverteAttendue >= 360f) rotationOuverteAttendue -= 360f;
            
            float rotationYActuelle = transformAAnimer.localEulerAngles.y;
            while (rotationYActuelle < 0) rotationYActuelle += 360f;
            while (rotationYActuelle >= 360f) rotationYActuelle -= 360f;
            
            // Vérifier si la rotation actuelle correspond à la position ouverte
            float difference = Mathf.Abs(rotationYActuelle - rotationOuverteAttendue);
            if (difference > 180f) difference = 360f - difference;
            
            if (difference < 10f && !porteOuverte)
            {
                // La porte est visuellement ouverte mais le script pense qu'elle est fermée
                // Ajuster la rotation initiale pour que la position fermée soit (rotation actuelle - angleOuverture)
                float nouvelleRotationInitialeY = rotationYActuelle - angleOuverture;
                while (nouvelleRotationInitialeY < 0) nouvelleRotationInitialeY += 360f;
                while (nouvelleRotationInitialeY >= 360f) nouvelleRotationInitialeY -= 360f;
                
                rotationInitiale = new Vector3(rotationInitiale.x, nouvelleRotationInitialeY, rotationInitiale.z);
                foreach (Transform t in tousLesTransformsAAnimer)
                {
                    if (t != null && rotationsInitiales.ContainsKey(t))
                    {
                        Vector3 rot = rotationsInitiales[t];
                        rot.y = nouvelleRotationInitialeY;
                        rotationsInitiales[t] = rot;
                    }
                }
                
                Debug.LogWarning($"[Porte {gameObject.name}] Porte détectée comme visuellement ouverte au démarrage (Y={rotationYActuelle}°). Rotation initiale ajustée à Y={nouvelleRotationInitialeY}° (fermée)");
            }
        }
        
        Debug.Log($"[Porte {gameObject.name}] Initialisée - Rayon: {rayonDetection}, Temps fermeture: {tempsFermeture}s");
        Debug.Log($"[Porte {gameObject.name}] Animation: utiliserAnimation={utiliserAnimation}, {tousLesTransformsAAnimer.Count} transform(s) à animer");
        if (tousLesTransformsAAnimer.Count > 0)
        {
            foreach (Transform t in tousLesTransformsAAnimer)
            {
                if (t != null)
                {
                    Debug.Log($"[Porte {gameObject.name}] Transform à animer: {t.name}, Rotation: {t.localEulerAngles}");
                }
            }
        }
        else if (utiliserAnimation)
        {
            Debug.LogWarning($"[Porte {gameObject.name}] ATTENTION: Animation activée mais aucun transform trouvé! Assignez 'Porte Visuelle' manuellement.");
        }
    }

    void Update()
    {
        // Vérifier les personnages proches
        VerifierPersonnagesProches();
        
        // Gérer l'ouverture/fermeture
        if (personnagesProches.Count > 0)
        {
            // Des personnages sont proches, ouvrir la porte
            if (!porteOuverte)
            {
                OuvrirPorte();
            }
            tempsDerniereDetection = Time.time;
        }
        else
        {
            // Aucun personnage proche, vérifier si on doit fermer
            if (porteOuverte && Time.time - tempsDerniereDetection >= tempsFermeture)
            {
                FermerPorte();
            }
        }
        
        // Gérer l'animation si activée
        if (utiliserAnimation && enAnimation)
        {
            AnimerPorte();
        }
    }

    void VerifierPersonnagesProches()
    {
        // Nettoyer la liste des personnages null
        personnagesProches.RemoveAll(p => p == null);
        
        // Chercher tous les profs, élèves et serre-file
        List<GameObject> tousPersonnages = new List<GameObject>();
        
        // Ajouter les profs
        GameObject[] profs = GameObject.FindGameObjectsWithTag("Prof");
        tousPersonnages.AddRange(profs);
        
        // Ajouter les élèves
        GameObject[] eleves = GameObject.FindGameObjectsWithTag("Eleve");
        tousPersonnages.AddRange(eleves);
        
        // Ajouter le serre-file
        GameObject[] serreFiles = GameObject.FindGameObjectsWithTag("Serre-file");
        tousPersonnages.AddRange(serreFiles);
        
        // Vérifier la distance de chaque personnage
        foreach (GameObject personnage in tousPersonnages)
        {
            if (personnage == null) continue;
            
            float distance = Vector3.Distance(transform.position, personnage.transform.position);
            
            if (distance <= rayonDetection)
            {
                // Le personnage est dans le rayon
                if (!personnagesProches.Contains(personnage))
                {
                    personnagesProches.Add(personnage);
                    Debug.Log($"[Porte {gameObject.name}] Personnage détecté: {personnage.name} à {distance:F2} unités");
                }
            }
            else
            {
                // Le personnage est sorti du rayon
                if (personnagesProches.Contains(personnage))
                {
                    personnagesProches.Remove(personnage);
                }
            }
        }
    }

    public void OuvrirPorte()
    {
        porteOuverte = true;
        enAnimation = true;
        
        // Désactiver le collider physique pour permettre le passage
        if (doorCollider != null)
        {
            doorCollider.enabled = false;
        }
        
        // "Rebake" local via carving: désactiver l'obstacle pour ouvrir le passage
        if (navMeshObstacle != null)
        {
            navMeshObstacle.enabled = false;
        }
        
        // Si l'animation est activée, s'assurer que la porte commence depuis la position fermée
        if (utiliserAnimation && tousLesTransformsAAnimer.Count > 0)
        {
            foreach (Transform t in tousLesTransformsAAnimer)
            {
                if (t != null && rotationsInitiales.ContainsKey(t))
                {
                    // Forcer la porte à commencer depuis la position fermée pour l'animation
                    t.localEulerAngles = rotationsInitiales[t];
                }
            }
        }
        
        Debug.Log($"[Porte {gameObject.name}] Ouverture - Collider physique et NavMeshObstacle désactivés");
        Debug.Log($"[Porte {gameObject.name}] Animation: utiliserAnimation={utiliserAnimation}, enAnimation={enAnimation}, transforms={tousLesTransformsAAnimer.Count}");
        if (tousLesTransformsAAnimer.Count > 0 && transformAAnimer != null)
        {
            Debug.Log($"[Porte {gameObject.name}] Transform à animer: {transformAAnimer.name}, Rotation actuelle: {transformAAnimer.localEulerAngles}, Rotation initiale: {rotationInitiale}");
        }
    }

    public void FermerPorte()
    {
        porteOuverte = false;
        enAnimation = true;
        
        // Réactiver le collider physique pour bloquer physiquement
        if (doorCollider != null)
        {
            doorCollider.enabled = true;
        }
        
        // "Rebake" local via carving: activer l'obstacle pour fermer le passage
        if (navMeshObstacle != null)
        {
            navMeshObstacle.enabled = true;
        }
        
        Debug.Log($"[Porte {gameObject.name}] Fermeture - Collider physique et NavMeshObstacle activés (pathfinding bloqué)");
    }

    void AnimerPorte()
    {
        if (!utiliserAnimation)
        {
            return; // Pas besoin de log, c'est normal si l'animation est désactivée
        }
        
        if (tousLesTransformsAAnimer.Count == 0)
        {
            Debug.LogWarning($"[Porte {gameObject.name}] Aucun transform à animer (tousLesTransformsAAnimer est vide). Vérifiez que 'Porte Visuelle' est assigné ou qu'il y a des enfants avec MeshRenderer.");
            enAnimation = false; // Arrêter l'animation si aucun transform
            return;
        }
        
        Vector3 rotationCible;
        
        if (porteOuverte)
        {
            // Rotation pour ouvrir
            rotationCible = rotationInitiale + new Vector3(0, angleOuverture, 0);
        }
        else
        {
            // Rotation pour fermer (retour à la position initiale)
            rotationCible = rotationInitiale;
        }
        
        // Interpoler la rotation sur TOUS les transforms de la porte visuelle
        bool animationTerminee = true;
        
        foreach (Transform transformAAnimer in tousLesTransformsAAnimer)
        {
            if (transformAAnimer == null) continue;
            
            // Récupérer la rotation initiale de ce transform
            Vector3 rotationInitialeTransform = rotationInitiale; // Par défaut, utiliser celle du premier
            if (rotationsInitiales.ContainsKey(transformAAnimer))
            {
                rotationInitialeTransform = rotationsInitiales[transformAAnimer];
            }
            
            // Calculer la rotation cible pour ce transform
            Vector3 rotationCibleTransform;
            if (porteOuverte)
            {
                // Rotation pour ouvrir
                rotationCibleTransform = rotationInitialeTransform + new Vector3(0, angleOuverture, 0);
            }
            else
            {
                // Rotation pour fermer (retour à la position initiale)
                rotationCibleTransform = rotationInitialeTransform;
            }
            
            Quaternion rotationCibleQuaternion = Quaternion.Euler(rotationCibleTransform);
            
            transformAAnimer.localRotation = Quaternion.RotateTowards(
                transformAAnimer.localRotation,
                rotationCibleQuaternion,
                vitesseOuverture * Time.deltaTime
            );
            
            // Vérifier si l'animation est terminée pour ce transform
            float angleRestant = Quaternion.Angle(transformAAnimer.localRotation, rotationCibleQuaternion);
            if (angleRestant >= 0.1f)
            {
                animationTerminee = false;
            }
            else
            {
                // S'assurer que la rotation finale est exacte
                transformAAnimer.localRotation = rotationCibleQuaternion;
            }
        }
        
        // L'animation est terminée seulement si tous les transforms sont à leur position cible
        if (animationTerminee)
        {
            enAnimation = false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // Détection alternative via trigger
        if (other.CompareTag("Prof") || other.CompareTag("Eleve"))
        {
            if (!personnagesProches.Contains(other.gameObject))
            {
                personnagesProches.Add(other.gameObject);
                Debug.Log($"[Porte {gameObject.name}] Personnage entré dans le trigger: {other.name}");
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        // Quand un personnage sort du trigger
        if (other.CompareTag("Prof") || other.CompareTag("Eleve"))
        {
            if (personnagesProches.Contains(other.gameObject))
            {
                personnagesProches.Remove(other.gameObject);
            }
        }
    }

    // Méthodes publiques pour permettre aux agents de détecter et interagir avec les portes
    public bool EstOuverte()
    {
        return porteOuverte;
    }
    
    public Vector3 GetPosition()
    {
        return transform.position;
    }
    
    public bool EstDansRayon(Vector3 position)
    {
        return Vector3.Distance(transform.position, position) <= rayonDetection;
    }

    // Renvoie deux points (avant/après) sur le NavMesh autour de la porte.
    // Le prof peut aller au point "côté proche", attendre l'ouverture, puis viser le point "côté opposé".
    public void GetApproachPoints(out Vector3 pointA, out Vector3 pointB)
    {
        // On utilise l'axe "forward" de la porte comme axe de passage
        Vector3 a = transform.position + transform.forward * offsetApproche;
        Vector3 b = transform.position - transform.forward * offsetApproche;

        pointA = SampleOnNavMeshOrFallback(a);
        pointB = SampleOnNavMeshOrFallback(b);
    }

    public Vector3 GetApproachPointClosestTo(Vector3 fromPosition)
    {
        GetApproachPoints(out Vector3 a, out Vector3 b);
        return (Vector3.Distance(fromPosition, a) <= Vector3.Distance(fromPosition, b)) ? a : b;
    }

    public Vector3 GetApproachPointOppositeTo(Vector3 fromPosition)
    {
        GetApproachPoints(out Vector3 a, out Vector3 b);
        return (Vector3.Distance(fromPosition, a) <= Vector3.Distance(fromPosition, b)) ? b : a;
    }

    private Vector3 SampleOnNavMeshOrFallback(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, rayonSampleNavMesh, NavMesh.AllAreas))
        {
            return hit.position;
        }
        return position;
    }

    void OnDrawGizmosSelected()
    {
        // Dessiner le rayon de détection dans l'éditeur
        Gizmos.color = porteOuverte ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, rayonDetection);
    }
}

