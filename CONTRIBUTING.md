# Contribuer à Freefall pour Windows

Une correction de deux lignes, un essai sur un autre écran ou une explication plus claire peuvent débloquer quelqu’un. Les tickets et les pull requests (PR) sont bienvenus en français ou en anglais. [English quick start](#english-quick-start).

## Choisir une contribution

| Vous voulez… | Par où commencer |
| --- | --- |
| Envoyer une première PR | Parcourir les [tickets pour débuter](https://github.com/Wissko/Freefall-Windows/issues?q=is%3Aissue%20is%3Aopen%20label%3A%22good%20first%20issue%22). Chacun indique les fichiers concernés et le résultat attendu. |
| Tester une application ou un écran | [Partager un test de compatibilité](https://github.com/Wissko/Freefall-Windows/issues/new?template=compatibility.yml), même si tout fonctionne. |
| Signaler un problème | Chercher dans les [tickets existants](https://github.com/Wissko/Freefall-Windows/issues?q=is%3Aissue), puis [décrire le bug](https://github.com/Wissko/Freefall-Windows/issues/new?template=bug.yml) si besoin. |
| Ajouter une commande ou une intégration | [Proposer une idée](https://github.com/Wissko/Freefall-Windows/issues/new?template=feature.yml) avec une phrase concrète, le résultat attendu et un cas où Freefall devrait s’arrêter. |
| Signaler une faille | Utiliser le [canal privé](SECURITY.md). |

Pour éviter deux travaux identiques, laissez un commentaire sur le ticket avec votre approche. Une petite correction peut aussi arriver directement en PR. Pour une évolution importante, discutons d’abord de son périmètre, surtout si elle concerne le micro, les permissions ou les actions réelles.

## Envoyer sa première PR

**Pour corriger du texte depuis le navigateur**, ouvrez le fichier sur GitHub, cliquez sur le crayon, modifiez le texte et vérifiez l’aperçu. Suivez les indications pour créer votre copie du dépôt et proposer les changements. Vérifiez que la destination est bien `Wissko/Freefall-Windows`, branche `main`.

**Pour développer en local**, créez votre [fork sur GitHub](https://github.com/Wissko/Freefall-Windows/fork). Un fork est une copie sur votre compte. Vous pouvez y publier votre branche sans droit d’écriture sur le dépôt principal.

Dans PowerShell, pour un fork qui conserve le nom du projet, partez de la version actuelle de `main`.

```powershell
$compte = Read-Host "Votre identifiant GitHub"
git clone "https://github.com/$compte/Freefall-Windows.git"
Set-Location Freefall-Windows
git remote add upstream https://github.com/Wissko/Freefall-Windows.git
git fetch upstream
git switch --no-track -c ma-contribution upstream/main
```

Modifiez les fichiers concernés, puis faites les [vérifications adaptées](#que-tester). Voici un exemple pour une modification de `Panel.xaml`. Remplacez le chemin et le message selon votre contribution.

```powershell
git status --short
git add -- Panel.xaml
git diff --cached --check
git diff --cached
git commit -m "Nommer le champ de commande pour les lecteurs d’écran"
git push -u origin ma-contribution
```

1. Sur GitHub, choisissez **Compare & pull request**. Au besoin, ouvrez [la comparaison](https://github.com/Wissko/Freefall-Windows/compare) et choisissez **compare across forks**.
2. À gauche, sélectionnez **Wissko/Freefall-Windows · main**. À droite, sélectionnez **votre fork · ma-contribution**.
3. Expliquez le problème et comment vérifier la solution. Pour fermer un ticket à la fusion, écrivez par exemple `Closes #123` avec son vrai numéro. Pour une contribution partielle, utilisez `Refs #123`.
4. Relisez **Files changed**. Retirez les fichiers générés, enregistrements, données privées et changements sans rapport. Utilisez **Draft** si vous cherchez un avis avant de terminer.

Le mainteneur relit la proposition et décide de sa fusion. Si des modifications sont demandées, ajoutez des commits sur la même branche puis faites `git push`. La PR se mettra à jour.

## Que tester

| Changement | Vérification utile |
| --- | --- |
| Documentation | Relire l’aperçu et ouvrir les liens. Aucune compilation nécessaire. |
| Interface ou goutte | [Compiler](README.md#compiler), vérifier l’état « Micro fermé », lancer **Démo du 7**, puis recommencer en appuyant sur **Arrêter** pendant le vol. Indiquer l’échelle de l’écran. |
| Voix | Distinguer les tests de niveau, la voix de synthèse et une phrase réellement reconnue au micro. Une mesure de niveau ne teste pas la transcription. |
| Action Windows | Utiliser une fenêtre de test sans données privées. Vérifier la bonne cible, un seul appui et l’annulation lorsque la cible change. Séparer « appui transmis » et « résultat vérifié ». |

Sans matériel compatible, décrivez ce que vous avez vérifié, ce qui manque et le test à reproduire sur ARM64. Une PR de documentation ou une demande de test ne nécessite ni microphone ni application tierce.

## Repères dans le code

| Zone | Fichiers |
| --- | --- |
| Panneau, goutte et animation | [Panel.xaml](Panel.xaml), [Drop.xaml](Drop.xaml), [Companion.cs](Companion.cs) |
| Raccourcis et zone de notification | [Desktop.cs](Desktop.cs) |
| Entrée audio et reconnaissance | [Microphone.cs](Microphone.cs), [Voice.cs](Voice.cs) |
| Phrases, confirmations et contrôles accessibles | [Actions.cs](Actions.cs), [WindowsAccess.cs](WindowsAccess.cs) |
| Scénario spécial du 7 et compilation | [bridge.py](bridge.py), [build.ps1](build.ps1), [compile.cmd](compile.cmd) |

Si vous créez un fichier C#, ajoutez-le à la liste explicite de `compile.cmd`. Préservez le fonctionnement local, l’arrêt, le consentement et la vérification des cibles. Ne joignez aucun audio personnel, jeton, titre de fenêtre privé ou capture complète du bureau. Utilisez des exemples fictifs.

Les contributions suivent la [licence MIT](LICENSE) du projet. Conservez les crédits des sources adaptées et indiquez la provenance des ressources ajoutées. Consultez les [règles de participation](CODE_OF_CONDUCT.md).

## English quick start

Freefall for Windows is an independent Windows ARM64 adaptation. The voice commands currently use French. English issues, reviews and pull requests are welcome.

1. Pick a [good first issue](https://github.com/Wissko/Freefall-Windows/issues?q=is%3Aissue%20is%3Aopen%20label%3A%22good%20first%20issue%22) or [report a bug or compatibility result](https://github.com/Wissko/Freefall-Windows/issues/new/choose). For a larger change, describe the use case before coding.
2. [Fork the repository](https://github.com/Wissko/Freefall-Windows/fork), create a topic branch from the latest upstream `main`, and push your changes to your fork. Small documentation fixes can be made in GitHub’s web editor.
3. Open a PR against **Wissko/Freefall-Windows → main**. Include the issue number, what changed, what you tested and what still needs ARM64 testing. Documentation work needs no special hardware.
4. For a local build, use Windows ARM64, PowerShell 7, .NET Framework 4.8.1 and .NET 8 Desktop Runtime ARM64. Run `.\build.ps1`, then `.\FreefallCompanion.exe`. The **Démo du 7** button runs a simulation. **Autoriser l’action** can affect real applications.

Keep audio, personal data and secrets out of public reports. [Report vulnerabilities privately](https://github.com/Wissko/Freefall-Windows/security/advisories/new). Please respect the [community guidelines](CODE_OF_CONDUCT.md) and [MIT license](LICENSE).
