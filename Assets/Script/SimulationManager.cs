using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System;

public class SimulationManager : MonoBehaviour
{
    public static SimulationManager Instance;

    [Header("Références UI")]
    public GameObject panelMenu;
    public TMP_Text textTimer;
    public TMP_Dropdown dropdownSpawn;
    public Slider sliderVitesse;
    public Slider sliderDensite;
    public TMP_InputField inputNbPersonnes;
    public Button btnStart, btnPause, btnBurger;

    [Header("Contrôle Alarme UI")]
    public Button btnForceAlarm;
    public Toggle toggleAgentAlarm;

    [Header("Paramètres Simulation")]
    public GameObject firePrefab;
    public GameObject smokePrefab;
    public List<Transform> spawnPoints;
    public GameObject prefabProf;
    public GameObject prefabEleve;
    public List<BoxCollider> humanSpawnZones;
    public int ratioProfEleve = 10;

    public float GlobalFireSpeed = 1.0f;
    public int GlobalMaxChildren = 3;
    public bool IsPaused = false;
    public bool IsRunning = false;

    public bool CanAgentsTriggerAlarm = true;

    public string nomFichierCSV = "Rapport_Simulation.csv";

    public static int NbFeu = 0;
    public static int NbFume = 0;
    public static int NbProfs = 0;
    public static int NbEleves = 0;
    public static int NbSauves = 0;

    public event Action OnAlarmTriggered;
    public bool IsAlarmActive = false;

    private float startTime;
    private float currentTime;
    private int numeroSimu;

    // --- NOUVELLE VARIABLE : Nom du lieu ---
    private string lieuDepartFeu = "Inconnu";

    void Awake() { Instance = this; }

    void Start()
    {
        if (btnStart) btnStart.onClick.AddListener(LancerSimulation);
        if (btnPause) btnPause.onClick.AddListener(TogglePause);
        if (btnBurger) btnBurger.onClick.AddListener(ToggleMenu);

        if (btnForceAlarm) btnForceAlarm.onClick.AddListener(TriggerAlarm);
        if (toggleAgentAlarm)
        {
            toggleAgentAlarm.isOn = true;
            toggleAgentAlarm.onValueChanged.AddListener(SetAgentAlarmPermission);
        }

        if (panelMenu) panelMenu.SetActive(true);
        Time.timeScale = 1;
        numeroSimu = GetNextID();
    }

    void Update()
    {
        if (IsRunning && !IsPaused)
        {
            currentTime = Time.time - startTime;
            if (textTimer != null)
            {
                int minutes = (int)(currentTime / 60);
                int seconds = (int)(currentTime % 60);
                int fraction = (int)((currentTime * 100) % 100);
                textTimer.text = string.Format("{0:00}:{1:00}:{2:00}", minutes, seconds, fraction);
            }

            // Arrêt automatique si tout le monde est sorti
            int totalPopulation = NbProfs + NbEleves;
            if (totalPopulation > 0 && NbSauves >= totalPopulation)
            {
                Debug.Log("TOUT LE MONDE EST SAUVÉ ! Arrêt de la simulation.");
                ArreterSimulation();
            }
        }
    }

    void OnApplicationQuit()
    {
        if (IsRunning) SauvegarderCSV();
    }

    public void SetAgentAlarmPermission(bool state)
    {
        CanAgentsTriggerAlarm = state;
    }

    void ToggleMenu()
    {
        if (panelMenu) panelMenu.SetActive(!panelMenu.activeSelf);
    }

    public void LancerSimulation()
    {
        if (IsRunning) return;

        if (sliderVitesse) GlobalFireSpeed = sliderVitesse.value;
        if (sliderDensite) GlobalMaxChildren = (int)sliderDensite.value;
        if (toggleAgentAlarm) CanAgentsTriggerAlarm = toggleAgentAlarm.isOn;

        NbFeu = 0; NbFume = 0; NbSauves = 0; NbProfs = 0; NbEleves = 0;
        IsAlarmActive = false;
        lieuDepartFeu = "Inconnu"; // Reset

        NettoyerScene();
        SpawnHumans();

        startTime = Time.time;
        IsRunning = true;
        IsPaused = false;
        Time.timeScale = 1;

        SpawnInitialFire();

        if (panelMenu) panelMenu.SetActive(false);
    }

    public void TogglePause()
    {
        IsPaused = !IsPaused;
        Time.timeScale = IsPaused ? 0 : 1;
    }

    public void ArreterSimulation()
    {
        if (!IsRunning) return;
        IsRunning = false;
        Time.timeScale = 0;
        SauvegarderCSV();
        if (panelMenu) panelMenu.SetActive(true);
    }

    public void TriggerAlarm()
    {
        if (IsAlarmActive) return;
        IsAlarmActive = true;
        Debug.Log("ALERTE GÉNÉRALE !");
        OnAlarmTriggered?.Invoke();
    }

    void SpawnHumans()
    {
        int totalPersonnes = 10;
        if (inputNbPersonnes != null && int.TryParse(inputNbPersonnes.text, out int result)) totalPersonnes = result;
        if (humanSpawnZones == null || humanSpawnZones.Count == 0) return;

        int nbProfsAGenerer = Mathf.Max(1, totalPersonnes / ratioProfEleve);
        int nbElevesAGenerer = totalPersonnes - nbProfsAGenerer;

        for (int i = 0; i < nbProfsAGenerer; i++) { SpawnSingleHuman(prefabProf); NbProfs++; }
        for (int i = 0; i < nbElevesAGenerer; i++) { SpawnSingleHuman(prefabEleve); NbEleves++; }
    }

    void SpawnSingleHuman(GameObject prefab)
    {
        BoxCollider zone = humanSpawnZones[UnityEngine.Random.Range(0, humanSpawnZones.Count)];
        Vector3 center = zone.transform.position + zone.center;
        float rx = UnityEngine.Random.Range(center.x - zone.size.x / 2, center.x + zone.size.x / 2);
        float rz = UnityEngine.Random.Range(center.z - zone.size.z / 2, center.z + zone.size.z / 2);
        Vector3 pos = new Vector3(rx, center.y, rz);

        UnityEngine.AI.NavMeshHit hit;
        if (UnityEngine.AI.NavMesh.SamplePosition(pos, out hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
            Instantiate(prefab, hit.position, Quaternion.identity);
        else
            Instantiate(prefab, zone.transform.position, Quaternion.identity);
    }

    void NettoyerScene()
    {
        foreach (var g in GameObject.FindGameObjectsWithTag("Prof")) Destroy(g);
        foreach (var g in GameObject.FindGameObjectsWithTag("Eleve")) Destroy(g);
        foreach (var g in GameObject.FindGameObjectsWithTag("Fire")) Destroy(g);
        foreach (var g in GameObject.FindGameObjectsWithTag("Smoke")) Destroy(g);
    }

    void SpawnInitialFire()
    {
        if (spawnPoints == null || spawnPoints.Count == 0) return;

        int choice = (dropdownSpawn != null) ? dropdownSpawn.value : 0;
        Transform selectedPoint = null;

        if (choice == 0) selectedPoint = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Count)];
        else if (choice - 1 < spawnPoints.Count) selectedPoint = spawnPoints[choice - 1];

        if (selectedPoint != null)
        {
            // --- ON ENREGISTRE LE NOM DU LIEU ---
            lieuDepartFeu = selectedPoint.name;
            // ------------------------------------

            if (firePrefab) { Instantiate(firePrefab, selectedPoint.position, Quaternion.identity); NbFeu++; }
            if (smokePrefab) { Instantiate(smokePrefab, selectedPoint.position + Vector3.up * 0.5f, Quaternion.identity); NbFume++; }
        }
    }

    int GetNextID()
    {
        string path = Application.dataPath + "/" + nomFichierCSV;
        if (!File.Exists(path)) return 1;
        var lines = File.ReadAllLines(path).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
        if (lines.Length <= 1) return 1;
        string last = lines[lines.Length - 1];
        string[] cols = last.Split(';');
        if (cols.Length > 0 && int.TryParse(cols[0], out int id)) return id + 1;
        return 1;
    }

    void SauvegarderCSV()
    {
        string path = Application.dataPath + "/" + nomFichierCSV;
        string date = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        string nomScenario = CanAgentsTriggerAlarm ? "Bouton Physique" : "Alerte Immédiate";

        // --- AJOUT DE LA COLONNE LIEU ---
        string line = $"{numeroSimu};{currentTime:F2};{date};{NbFeu};{NbFume};{NbProfs};{NbEleves};{NbSauves};{nomScenario};{lieuDepartFeu}";

        List<string> finalLines = new List<string>();
        if (File.Exists(path)) finalLines = File.ReadAllLines(path).ToList();

        finalLines.RemoveAll(l => string.IsNullOrWhiteSpace(l));

        // --- MISE A JOUR DE L'ENTÊTE ---
        if (finalLines.Count == 0)
            finalLines.Add("Numero;Duree;Date;Nb Feu;Nb Fume;Nb Profs;Nb Eleves;Nb Sauves;Scenario;Lieu Depart Feu");

        finalLines.Add(line);
        File.WriteAllLines(path, finalLines);

        Debug.Log($"Sauvegarde terminée. Lieu : {lieuDepartFeu}");
    }
}