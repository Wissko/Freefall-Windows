<p align="center"><img src="mark.png" width="100" alt="Logo Freefall"></p>

# Freefall pour Windows ARM64

Compagnon vocal local pour Windows 11, adapté du [projet Freefall sous licence MIT](https://github.com/walidboulanouar/freefall). Cette version indépendante reprend la goutte animée de macOS. Elle reconnaît des phrases françaises, retrouve une application du menu Démarrer et peut agir sur les commandes que la fenêtre expose à Windows.

**Envie de contribuer ?** [Choisir un premier ticket](https://github.com/Wissko/Freefall-Windows/issues?q=is%3Aissue%20is%3Aopen%20label%3A%22good%20first%20issue%22) · [Envoyer une pull request](CONTRIBUTING.md) · [Signaler un bug ou proposer une idée](https://github.com/Wissko/Freefall-Windows/issues/new/choose)

Les contributions en français et en anglais sont bienvenues. Sans PC ARM64, vous pouvez améliorer les guides, relire une PR ou proposer un correctif en précisant ce qui reste à tester.

*English speakers are welcome. [Start contributing in English](CONTRIBUTING.md#english-quick-start).*

<p align="center"><img src="preview.png" width="430" alt="Panneau avec microphone, applications, fenêtres et boutons accessibles"></p>

## Essayer

Le projet cible Windows 11 ARM64 avec le runtime Windows Desktop .NET 8 ARM64. Pour la voix, installer le moteur de reconnaissance vocale Windows **fr-FR**. L’archive GitHub contient les sources. [Compiler le projet](#compiler) pour obtenir l’exécutable.

Lancer **FreefallCompanion.exe** en conservant les DLL, le fichier runtimeconfig.json et bridge.py dans le même dossier. Le panneau ne démarre ni enregistrement ni capture à l’ouverture. Aucun démarrage automatique à l’ouverture de session.

- **Ctrl + Alt + F** affiche le panneau depuis une application ordinaire. Si le raccourci est occupé, Freefall essaie Ctrl + Maj + F8. Le panneau indique la combinaison disponible. La goutte près de l’horloge permet aussi de le rouvrir.
- **Test 3 s** mesure le niveau du micro choisi, sans transcription ni commande. Une valeur de crête proche de 0 dBFS peut indiquer une saturation. Le test ne valide pas la compréhension de la parole.
- **Ctrl + Alt + F8** ouvre le micro tant que les touches sont enfoncées, dans la limite de 15 secondes. Attendre « Micro ouvert », prononcer une seule demande et relâcher. Dans le panneau actif, on peut aussi maintenir F8 seul ou le bouton **Maintenir pour parler**. F9 et F10 sont disponibles.
- **Autoriser l’action** valide la demande affichée. Pour certaines actions, le panneau propose aussi de maintenir à nouveau le raccourci et de dire **« Confirmer »** sous 25 secondes. Contrôler le nom de la cible avant chaque confirmation.
- **Arrêter** ou deux pressions sur Échap en moins de 650 ms annulent le travail en attente. Un appui déjà transmis peut avoir eu lieu. Le bouton **−** interrompt le travail en attente et masque le panneau. La croix quitte l’application.

## Exemples de commandes

| Demande en français | Effet attendu |
| --- | --- |
| « Ouvre Paint », « Ouvre la calculatrice », « Lance Chrome » | Recherche dans les applications installées, ouverture ou retour à une fenêtre reconnue. |
| « Liste les fenêtres », puis « Fenêtre deux » | Sélection de la deuxième fenêtre proposée. Vérifier la cible, puis confirmer pour l’afficher. |
| « Agrandis la fenêtre », « Réduis la fenêtre », « Restaure la fenêtre » | Modification et contrôle de l’état de la fenêtre sélectionnée. |
| « Montre les boutons » | Après autorisation, lecture des commandes accessibles de la fenêtre. Le bouton **Lire les boutons** lance aussi cette lecture. |
| « Clique sur Zoom avant » ou « Clique sur Zoom arrière » | Dans Paint, après lecture des boutons, confirmation vocale possible et vérification du curseur de zoom s’il est disponible. |
| « Bouton trois » ou « Clique sur » suivi du libellé exact | Sélection d’un élément de la liste courante. Autoriser manuellement l’appui dans le panneau. Relire les boutons après une action ou un changement d’écran. |
| « Ouvre la calculatrice et appuie sur sept » | Parcours spécial via le moteur Freefall, limité à une seule Calculatrice française standard à zéro. Contrôle du résultat par accessibilité. |
| « Annuler » | Abandon de la demande en attente de confirmation. Pendant une action, utiliser Arrêter ou double Échap. |

La saisie de texte reste disponible. La **Démo du 7** anime uniquement le panneau. Dans la vraie Calculatrice, remettre à zéro avec C avant de répéter le scénario.

## Portée et limites

L’accès depuis le bureau est global. La reconnaissance repose sur une grammaire de commandes, sans interprétation libre. Le nombre d’applications affiché correspond aux entrées retenues localement dans le menu Démarrer. Il ne garantit pas la compatibilité des commandes internes de ces applications.

Les ouvertures passent par le catalogue du shell Windows. Aucun texte dicté n’est interprété comme une commande système. Pour les fenêtres, le prototype vérifie le processus, son heure de démarrage, le titre et la fenêtre native. Pour les applications hébergées, il distingue le cadre de la fenêtre du processus qui porte les commandes.

La lecture utilise Windows UI Automation. Au plus 50 boutons, onglets ou entrées de menu compatibles sont proposés par lecture. La goutte rejoint le bouton choisi sur l’écran principal. Freefall recontrôle l’identité, la position et le premier plan avant de demander une invocation ou une sélection. Le panneau distingue l’appui transmis d’un résultat effectivement vérifié. Il n’y a pas de répétition automatique. En cas de chevauchement, déplacer le panneau par son titre.

Certaines fenêtres élevées, boîtes de dialogue, fenêtres de sécurité, zones de mot de passe et commandes sensibles sont filtrées. Le filtrage des libellés reste heuristique. Ne pas utiliser ce prototype pour gérer des secrets, des confirmations de sécurité, des paiements ou des opérations irréversibles. Aucune injection de clic à l’aveugle. Les interfaces personnalisées, certains navigateurs, les jeux et les applications sans accessibilité exploitable peuvent rester inaccessibles. Windows peut aussi refuser un changement de premier plan.

La voix utilise WinMM et System.Speech en local. L’audio PCM mono 16 kHz reste en mémoire pendant la demande. Les commandes de fenêtre n’envoient pas de capture à un modèle. Les applications ouvertes peuvent elles-mêmes accéder au réseau.

### Cas particulier de la Calculatrice

Le scénario qui appuie sur 7 nécessite en plus Freefall Windows 0.3.0 installé dans `%LOCALAPPDATA%\Programs\Freefall`. Les autres commandes Windows et la démonstration fonctionnent sans ce moteur.

Le pont Python établit une session privée temporaire sur 127.0.0.1 limitée à CalculatorApp. L’autorisation inclut la capture ciblée et un seul appui. Le client reçoit `--yes` après ce choix. Le fournisseur de test `fake:scripted` prépare un plan déterministe et le client Rust exécute l’action réelle. Le pont retrouve num7Button dans la table courante. Le panneau vérifie zéro puis sept. Aucun mode drive général n’est activé.

## Compiler

Utiliser PowerShell 7 sur Windows ARM64 avec .NET Framework 4.8.1, son compilateur csc.exe et le runtime Windows Desktop .NET 8 ARM64. Fermer le compagnon avant de recompiler.

```powershell
.\build.ps1
.\FreefallCompanion.exe
```

Le script vérifie les empreintes des deux paquets Microsoft NuGet, compile le code IL avec les ressources XAML et prépare le lanceur ARM64. Le binaire est expérimental et non signé. Pour une compilation hors ligne, utiliser le paramètre `-Cache` avec le dossier contenant host.zip et speech.zip déjà récupérés par le script.

## Vérifications réalisées

Sur Windows ARM64 à 200 %, des commandes françaises de synthèse ont été reconnues en mémoire. Les essais ont ouvert Paint et la Calculatrice, contrôlé l’agrandissement et la restauration de Paint, vérifié le zoom 100 % → 110 % → 100 % et confirmé le passage de 0 à 7 dans la Calculatrice. Sur une fenêtre de test, l’arrêt a interrompu une commande, un appui a été compté et le déplacement du bouton a empêché un deuxième appui. Les premiers essais ont aussi montré des refus de premier plan et une ouverture initialement non vérifiée.

Le test de niveau matériel et les essais de reconnaissance synthétique sont distincts. La chaîne complète avec une voix humaine reste à valider. Les autres échelles, la diversité des micros, les commandes de toutes les applications et le fonctionnement réseau débranché ne sont pas certifiés.

## Origine et licence

Portage partiel de BuddyViews.swift, Theme.swift et Flight.swift de [Freefall, révision 67d3757](https://github.com/walidboulanouar/freefall/tree/67d375713405aab12cea4bc5eadab121d822af71). La [démo macOS](https://github.com/walidboulanouar/freefall/blob/67d375713405aab12cea4bc5eadab121d822af71/assets/freefall-hook-talk-small.gif) montre une recherche dans Directory. La scène Windows conserve la pointe à (3, 3), le vol en courbe quadratique, l’accélération cubique et la traînée dans une démonstration neutre.

Copyright © 2026 Freefall contributors. Voir [LICENSE](LICENSE). Le moteur original reste installé séparément. Les notices Microsoft sont copiées lors de la compilation.
