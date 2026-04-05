# EseoBrule

Simulation Unity d’**évacuation** dans un bâtiment type école : incendie, fumée, agents (élèves / professeurs) avec **NavMesh**, déclenchement d’**alarme** et export d’un **rapport CSV**.

## Prérequis

- [Unity **6000.2.6f2**](https://unity.com/releases/editor/archive) (Unity 6), ou une version compatible indiquée dans `ProjectSettings/ProjectVersion.txt`
- Modules utilisés par le projet : **Universal Render Pipeline (URP)**, **AI Navigation**, **Input System**, **TextMeshPro** (gérés via le Package Manager à l’ouverture du projet)

## Lancer le projet

1. Cloner ou ouvrir le dossier du projet dans Unity Hub.
2. Laisser Unity importer les assets et régénérer `Library/` (non versionné).
3. Ouvrir la scène principale : `Assets/projet.unity` (ou la scène de travail configurée dans l’éditeur).
4. Lancer la **Play** : le menu de simulation permet de démarrer, mettre en pause et régler les paramètres (nombre de personnes, densité, vitesse, alarme forcée, etc.).

## Fonctionnement (aperçu)

| Élément | Rôle |
|--------|------|
| **SimulationManager** | Orchestration : UI, pause, spawn profs/élèves, alarme, compteurs globaux, enregistrement CSV. |
| **HumanAgent** | Comportement des personnages : errance, détection du danger, course vers le bouton d’alarme ou panique, suivi d’un guide (tag `Prof`). |
| **AlarmButton** | Déclenchement physique de l’alarme (clic souris sur l’objet). |
| **Igniter** | Départ du feu / fumée sur des points de départ aléatoires. |
| **SmartPropagator** | Propagation contrôlée des effets (paramètres liés à la vitesse et au nombre max d’enfants dans `SimulationManager`). |
| **ExitDetector** | Détection des sorties : incrémente les « sauvés » et retire l’agent de la scène. |
| **RapportManager** | À la fermeture de l’application, complète un fichier CSV avec durée, date et compteurs feu/fumée. |

Les tags **`Prof`** et **`Eleve`** sont utilisés pour distinguer les types d’agents.

## Rapport CSV

Fichier par défaut : `Assets/Rapport_Simulation.csv`

Lors de la sauvegarde via **SimulationManager**, les colonnes sont :

`Numero;Duree;Date;Nb Feu;Nb Fume;Nb Profs;Nb Eleves;Nb Sauves;Scenario;Lieu Depart Feu`

(`Scenario` distingue notamment le mode « Bouton physique » vs alerte immédiate.)

Si un **RapportManager** est présent sur la scène, il peut également écrire dans ce fichier à la fermeture de l’application (format plus court : durée, feu, fumée).

## Structure utile

- `Assets/Script/` — logique C# principale  
- `Assets/ScriptJojo/` — scripts additionnels (ex. portes)  
- `ProjectSettings/` — configuration Unity du projet  
- `Packages/manifest.json` — dépendances officielles  

## Notes

- Le dossier **`Library/`** et d’autres fichiers générés sont exclus par `.gitignore` : chaque machine les recrée à l’ouverture du projet.
- Le fichier **`TheorieDesAgents.zip`** (s’il est présent localement) est volontairement **hors dépôt** (taille > limite GitHub).  
- Plusieurs **assets tiers** (personnages, effets, environnement) peuvent être soumis à des **licences** Asset Store ou auteur : vérifier les conditions avant publication publique du dépôt.

## Licence

À définir par les auteurs du projet (non spécifiée dans ce dépôt).
