using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;

public class RapportManager : MonoBehaviour
{
    public string nomFichier = "Rapport_Simulation.csv";

    // Compteurs
    public static int NbFeu = 0;
    public static int NbFume = 0;

    private float tempsDebut;
    private int numeroSimu;
    private string chemin;

    void Start()
    {
        NbFeu = 0;
        NbFume = 0;
        chemin = Application.dataPath + "/" + nomFichier;
        tempsDebut = Time.time;

        // On calcule le numéro tout de suite
        numeroSimu = GetNextID();
        Debug.Log($"Simulation {numeroSimu} démarrée.");
    }

    int GetNextID()
    {
        if (!File.Exists(chemin)) return 1;

        // On lit tout et on ne garde que les vraies lignes (pas les vides)
        var lignes = File.ReadAllLines(chemin).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();

        if (lignes.Length <= 1) return 1; // Juste l'entête ou vide

        // On prend la dernière vraie ligne
        string lastLine = lignes[lignes.Length - 1];
        string[] cols = lastLine.Split(';');

        if (cols.Length > 0 && int.TryParse(cols[0], out int id))
        {
            return id + 1;
        }
        return 1;
    }

    void OnApplicationQuit()
    {
        Sauvegarder();
    }

    public void Sauvegarder()
    {
        float duree = Time.time - tempsDebut;
        string date = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        string nouvelleLigne = $"{numeroSimu};{duree:F2};{date};{NbFeu};{NbFume}";

        List<string> lignesFinales = new List<string>();

        // 1. Si le fichier existe, on le récupère
        if (File.Exists(chemin))
        {
            lignesFinales = File.ReadAllLines(chemin).ToList();
        }

        // 2. NETTOYAGE RADICAL : On supprime TOUTES les lignes vides du fichier
        // (Que ce soit au début, au milieu ou à la fin)
        lignesFinales.RemoveAll(ligne => string.IsNullOrWhiteSpace(ligne));

        // 3. Si on a tout supprimé (ou fichier neuf), on remet l'entête
        if (lignesFinales.Count == 0)
        {
            lignesFinales.Add("Numero Simulation;Duree (s);Date;Nb Feu;Nb Fume");
        }

        // 4. On ajoute la nouvelle ligne à la fin
        lignesFinales.Add(nouvelleLigne);

        // 5. On écrase le fichier avec la version propre
        File.WriteAllLines(chemin, lignesFinales);

        Debug.Log("Sauvegarde effectuée.");
    }
}