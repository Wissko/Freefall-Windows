<p align="center"><img src="mark.png" width="104" alt="Goutte orange Freefall avec trois barres de voix"></p>

# Freefall pour Windows ARM64

Adaptation Windows indépendante et non officielle de [Freefall](https://github.com/walidboulanouar/freefall), sous licence MIT. Cette interface WPF reprend la goutte orange du client macOS et communique avec le moteur Windows existant. Le premier scénario permet de voir où Freefall va agir avant de vérifier le résultat dans la Calculatrice.

<p align="center"><img src="preview.png" width="390" alt="La goutte pointe vers la touche 7 dans la démo Windows"></p>

## Essayer le prototype

Ce prototype cible Windows 11 ARM64 avec le runtime de bureau .NET 8 ARM64. La reconnaissance vocale nécessite le moteur Windows fr-FR. La démo fonctionne sans installer Freefall. L’appui réel nécessite aussi le [client Windows de Freefall](#comment-fonctionne-laction-réelle).

**Depuis GitHub**, cloner le dépôt ou extraire l’archive de sources obtenue avec **Code → Download ZIP**, puis [compiler le projet](#compiler). Lancer ensuite **FreefallCompanion.exe** en gardant les DLL, le fichier de configuration et `bridge.py` dans le même dossier. Le lanceur est indépendant du raccourci Freefall installé. Le micro et la capture restent fermés au démarrage.

## Accès depuis les applications Windows

Une fois lancé, le compagnon reste accessible sur le bureau Windows, y compris depuis un navigateur. Aucun module de navigateur à installer. L’accès au panneau est global, mais la seule action prise en charge cible le bouton **7** de la Calculatrice.

| Action | Raccourci ou geste |
| --- | --- |
| Afficher le panneau | **Ctrl + Alt + F** ou clic sur la goutte près de l’horloge |
| Parler depuis une autre application | Maintenir **Ctrl + Alt + F8** et relâcher pour transcrire |
| Masquer le panneau et arrêter la commande en attente | Bouton **−** |
| Retrouver le panneau masqué | Relancer le même exécutable ou utiliser le raccourci global |
| Quitter et libérer les raccourcis | **×** ou clic droit sur la goutte puis **Quitter Freefall** |

Si le raccourci d’ouverture est occupé, Freefall essaie **Ctrl + Maj + F8**. Le panneau affiche la combinaison disponible. Si la touche vocale est occupée, choisir F9 ou F10 dans la liste. Une fois masqué, Freefall suspend son animation et attend les messages de Windows. Le lancement automatique à l’ouverture de session reste désactivé.

## Première commande

1. **Démo animée** déplace la goutte vers le 7 du panneau. Seul le panneau passe de 0 à 7.
2. **Voix** — maintenir **Ctrl + Alt + F8** ou simplement **F8** quand le panneau est actif. Dire « Ouvre la Calculatrice et appuie sur sept », puis relâcher. La session d’écoute est limitée à 30 secondes. Le moteur Windows fr-FR utilise le micro par défaut et une grammaire limitée. Vérifier la transcription avant de continuer. La saisie accepte aussi « Appuie sur 7 ».
3. **Autoriser 1 appui** lance une action réelle limitée à la Calculatrice française. Utiliser une seule fenêtre standard à zéro, visible sur l’écran principal. Si elle est fermée, le compagnon tente de l’ouvrir. Avant un autre essai, remettre manuellement à zéro avec C. Si le résultat est incertain, examiner la fenêtre avant toute nouvelle demande.
4. **Arrêter** ou deux pressions sur Échap en moins de 650 ms annulent le travail en attente. Un appui déjà transmis peut avoir eu lieu. La croix ferme le compagnon. Déplacer le panneau par son titre.

## Comment fonctionne l’action réelle

Le mode réel nécessite Freefall Windows 0.3.0 installé dans %LOCALAPPDATA%\Programs\Freefall avec bin\freefall-windows.exe et brain\python\python.exe. Fermer tout autre client Freefall Windows avant le test. La démo fonctionne sans cette installation.

La passerelle ouvre une session privée temporaire sur 127.0.0.1, en mode background limité à CalculatorApp. Le bouton d’autorisation vaut consentement pour cette session, y compris la capture ciblée et un appui. Le client reçoit --yes après ce choix. Le fournisseur de test fake:scripted produit un plan déterministe. Le client Rust effectue l’action. Aucun LLM ni service distant ne choisit la cible.

Le panneau lit CalculatorResults et la position du bouton par UI Automation. La passerelle recherche num7Button avec le rôle button et le nom Sept dans la table courante. Après le vol, le panneau vérifie à nouveau processus, fenêtre, position et valeur initiale. La passerelle autorise une seule instruction press puis le panneau vérifie le 7. Pas de nouvelle tentative automatique. La session utilise un répertoire temporaire supprimé à la fermeture normale. Aucun enregistrement audio ou capture permanente demandé par le panneau.

## Compiler

Sur Windows ARM64, installer le runtime Windows Desktop .NET 8 et disposer de .NET Framework 4.8.1 avec csc.exe. Dans PowerShell 7, depuis le dossier des sources, lancer `.\build.ps1`. Le script récupère deux paquets Microsoft NuGet, contrôle leurs SHA-256, compile le code IL avec les ressources XAML et prépare un lanceur ARM64 pour .NET 8. La compilation seule de compile.cmd ne suffit pas. Le binaire est expérimental et non signé. Pour une compilation hors ligne, fournir `-Cache` avec les archives host.zip et speech.zip déjà téléchargées par le script.

## Comparaison et essais

Le raccourci Ctrl + Alt + F a rouvert le panneau masqué depuis une application de test, micro fermé. Un second lancement a réveillé la même instance. Un test de masquage en cours de démo a confirmé que la simulation restait à zéro. L’enregistrement du raccourci vocal a réussi avec F8 et F9. L’essai de bout en bout avec une personne parlant au micro reste à faire.

| [Démo originale macOS](https://github.com/walidboulanouar/freefall/blob/67d375713405aab12cea4bc5eadab121d822af71/assets/freefall-hook-talk-small.gif) | [Scène Windows](preview.png) |
| --- | --- |
| La goutte rejoint une recherche dans Directory. | Elle rejoint la touche du panneau neutre ou le vrai bouton de la Calculatrice. |
| Pointe en (3, 3) dans un carré de 28 points, reflet blanc et bord clair. | Tracé vectoriel et dégradé orange adaptés en XAML. |
| Courbe quadratique, accélération cubique et traînée. | Vol de 0,55 à 1,2 s avec douze échantillons, conversion des pixels écran en unités WPF. |

Essais sur ARM64 à 200 %, sans Ollama actif. Deux premiers essais après réouverture se sont arrêtés à 0, un sous émulation puis un sous ARM64. Après ajout d’un délai de démarrage, trois essais texte ARM64 et trois essais avec voix française de synthèse en mémoire ont chacun donné 0 → 7. Le test de synthèse utilise la reconnaissance synchrone puis la commande réelle. Il ne couvre ni le micro physique ni le cycle asynchrone de la touche vocale. Un contrôle supplémentaire via les boutons de l’exécutable final a confirmé la démo et l’appui réel.

Pour reproduire les tests d’arrêt, partir de zéro puis interrompre le vol avant l’arrivée, par le bouton, par double Échap, en déplaçant la fenêtre ou en la fermant. Le bouton et le gestionnaire de double Échap ont laissé 0, comme le déplacement. La fermeture a interrompu la tâche. Les deux appels au gestionnaire Échap ont été simulés dans le banc de test. Vérifier séparément le clavier physique.

Restent à vérifier le micro réel, les échelles 125 % et 150 %, l’exclusion de la surcouche selon le mode de capture et une exécution réseau débranché. Pas de pilotage global drive, de commandes libres, de mode sombre ni de sélection de micro dans cette version. Le mode privé dépend des interfaces internes de Freefall 0.3.0.

## Origine et licence

Portage partiel de BuddyViews.swift, Theme.swift et Flight.swift de [Freefall, révision 67d3757](https://github.com/walidboulanouar/freefall/tree/67d375713405aab12cea4bc5eadab121d822af71). Copyright © 2026 Freefall contributors. Voir [LICENSE](LICENSE). Les images et le moteur du dépôt original ne sont pas redistribués ici. L’aperçu est un rendu du prototype. Les notices Microsoft sont copiées lors de la compilation.
