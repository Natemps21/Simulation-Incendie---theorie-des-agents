using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class HumanAgent : MonoBehaviour
{
    public enum AgentType { Visiteur, Guide }

    [Header("Identité")]
    public AgentType role = AgentType.Visiteur;

    [Header("Déplacement")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6.0f;
    public float wanderRadius = 10f;

    [Header("Sens (Vision)")]
    public LayerMask dangerLayer;
    public LayerMask obstructionLayer;
    public float detectionRadius = 15f;

    [Header("Comportement Social")]
    public string guideTag = "Prof";
    public float guideDetectionRadius = 20f;
    public float distanceArretGuide = 2.0f;

    private NavMeshAgent agent;
    private Animator animator;

    private bool isPanicking = false;
    private bool isGoingToAlarm = false;

    private Transform currentGuide;
    private Transform targetAlarmButton;
    private float wanderTimer = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        agent.speed = walkSpeed;

        if (SimulationManager.Instance != null)
        {
            SimulationManager.Instance.OnAlarmTriggered += OnAlarmSounded;
        }
    }

    void OnDestroy()
    {
        if (SimulationManager.Instance != null)
        {
            SimulationManager.Instance.OnAlarmTriggered -= OnAlarmSounded;
        }
    }

    void Update()
    {
        // 1. PANIQUE
        if (isPanicking)
        {
            PanicBehavior();
            UpdateAnimation();
            return;
        }

        // 2. COURIR VERS BOUTON
        if (isGoingToAlarm)
        {
            GoToAlarmBehavior();
            UpdateAnimation();
            return;
        }

        // 3. PROMENADE
        WanderBehavior();

        if (CheckForDanger())
        {
            DecideActionOnDanger();
        }

        UpdateAnimation();
    }

    // --- C'EST ICI QUE LA LOGIQUE CHANGE ---
    void DecideActionOnDanger()
    {
        // Si l'alarme sonne déjà, je panique direct (je rejoins le mouvement)
        if (SimulationManager.Instance != null && SimulationManager.Instance.IsAlarmActive)
        {
            isPanicking = true;
            return;
        }

        // On regarde le réglage du Menu UI
        bool autorisationBoutonPhysique = true;
        if (SimulationManager.Instance != null)
        {
            autorisationBoutonPhysique = SimulationManager.Instance.CanAgentsTriggerAlarm;
        }

        if (autorisationBoutonPhysique)
        {
            // --- SCÉNARIO A : BOUTON PHYSIQUE ---
            // Je dois courir physiquement vers le bouton pour l'activer
            GameObject nearestButton = FindNearestObject("AlarmButton");

            if (nearestButton != null)
            {
                isGoingToAlarm = true;
                targetAlarmButton = nearestButton.transform;
                agent.speed = runSpeed;
                agent.SetDestination(targetAlarmButton.position);
                Debug.Log($"{name} a vu le feu et court vers le bouton !");
            }
            else
            {
                // Pas de bouton trouvé ? Je déclenche l'alerte à distance par sécurité (ou je crie)
                if (SimulationManager.Instance != null) SimulationManager.Instance.TriggerAlarm();
                isPanicking = true;
            }
        }
        else
        {
            // --- SCÉNARIO B : ALERTE À DISTANCE (Magique/Cri) ---
            // Je n'ai pas besoin d'aller au bouton.
            // Je préviens TOUT LE MONDE immédiatement.
            Debug.Log($"{name} a vu le feu et donne l'alerte immédiatement !");

            if (SimulationManager.Instance != null)
            {
                SimulationManager.Instance.TriggerAlarm(); // <--- C'est ça qui réveille les Profs !
            }

            isPanicking = true;
        }
    }

    void GoToAlarmBehavior()
    {
        if (targetAlarmButton == null) { isPanicking = true; isGoingToAlarm = false; return; }

        agent.speed = runSpeed;
        float dist = Vector3.Distance(transform.position, targetAlarmButton.position);

        // J'ai mis 3m pour faciliter l'appui
        if (dist < 3.0f)
        {
            AlarmButton buttonScript = targetAlarmButton.GetComponent<AlarmButton>();
            if (buttonScript != null) buttonScript.Activate(); // Déclenche l'alarme générale

            isGoingToAlarm = false;
            isPanicking = true;
        }
    }

    // --- LE RESTE NE CHANGE PAS ---

    void OnAlarmSounded()
    {
        if (isPanicking) return;
        isGoingToAlarm = false;
        isPanicking = true;
        agent.speed = runSpeed;
        agent.ResetPath();
    }

    void PanicBehavior()
    {
        agent.speed = runSpeed;

        if (role == AgentType.Guide)
        {
            RunToNearestExit();
        }
        else // VISITEUR
        {
            if (currentGuide != null)
            {
                agent.SetDestination(currentGuide.position);
                if (Vector3.Distance(transform.position, currentGuide.position) > guideDetectionRadius * 2f)
                    currentGuide = null;
            }
            else
            {
                GameObject potentialGuide = FindNearestGuide();
                if (potentialGuide != null)
                {
                    currentGuide = potentialGuide.transform;
                    agent.stoppingDistance = distanceArretGuide;
                }
                else
                {
                    agent.stoppingDistance = 0;
                    RunToNearestExit();
                }
            }
        }
    }

    void RunToNearestExit()
    {
        GameObject nearest = FindNearestObject("Exit");
        if (nearest != null)
        {
            agent.SetDestination(nearest.transform.position);
        }
        else
        {
            if (!agent.hasPath)
            {
                Vector3 panicPos = RandomNavSphere(transform.position, wanderRadius, -1);
                agent.SetDestination(panicPos);
            }
        }
    }

    bool CheckForDanger()
    {
        Collider[] dangers = Physics.OverlapSphere(transform.position, detectionRadius, dangerLayer);
        foreach (var danger in dangers)
        {
            Vector3 dirToDanger = (danger.transform.position - transform.position).normalized;
            float distToDanger = Vector3.Distance(transform.position, danger.transform.position);
            if (!Physics.Raycast(transform.position + Vector3.up, dirToDanger, distToDanger, obstructionLayer)) return true;
        }
        return false;
    }

    void WanderBehavior()
    {
        wanderTimer += Time.deltaTime;
        if (wanderTimer >= 5.0f)
        {
            Vector3 newPos = RandomNavSphere(transform.position, wanderRadius, -1);
            agent.SetDestination(newPos);
            wanderTimer = 0;
        }
    }

    GameObject FindNearestGuide()
    {
        GameObject[] guides = GameObject.FindGameObjectsWithTag(guideTag);
        GameObject nearest = null;
        float minDst = guideDetectionRadius;
        foreach (GameObject g in guides)
        {
            if (g == gameObject) continue;
            float dst = Vector3.Distance(transform.position, g.transform.position);
            if (dst < minDst) { minDst = dst; nearest = g; }
        }
        return nearest;
    }

    GameObject FindNearestObject(string tag)
    {
        GameObject[] objs = GameObject.FindGameObjectsWithTag(tag);
        GameObject nearest = null;
        float minDst = Mathf.Infinity;
        foreach (GameObject obj in objs)
        {
            float dst = Vector3.Distance(transform.position, obj.transform.position);
            if (dst < minDst) { minDst = dst; nearest = obj; }
        }
        return nearest;
    }

    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        Vector3 randDirection = Random.insideUnitSphere * dist;
        randDirection += origin;
        NavMeshHit navHit;
        NavMesh.SamplePosition(randDirection, out navHit, dist, layermask);
        return navHit.position;
    }

    void UpdateAnimation()
    {
        if (animator) animator.SetFloat("Speed", agent.velocity.magnitude);
    }
}