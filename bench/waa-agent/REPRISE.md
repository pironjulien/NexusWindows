# Reprise du dossier WindowsAgentArena (état au 17/12/2026)

Fichier de reprise pour Claude, Codex et Antigravity. Tout chiffre ci-dessous vient des dossiers `results/` de ce
répertoire (résumés `summary.md` / `summary.json`, registres `cost-ledger.jsonl`).

## 1. État

**Versions publiées de NexusWindows** : 3.20.12 (16/12) et 3.20.13 (17/12, stable, épinglée dans NexusSystem). Barrières
de 3.20.13 : banc scripté 60/60, 0 souris, 0 touche, 0 premier plan, médiane 294 ms ; WAA scripté 90/105 (90/90 hors
Edge), 0 faux succès, 0 premier plan réellement tenu (`bench/results/2026-12-17-*-3.20.13*`).

**Passages officiels** (Claude Opus 5.5, effort medium, 15 étapes, protocole de l'arène inchangé) :

| Passage | Version | Note | Sans les 12 tâches de répétition | Faux succès | Souris réelle | Touches injectées | Autre fenêtre devant | Coût |
|---|---|---|---|---|---|---|---|---|
| `full-normal` | 3.20.12 | 72,8/154 (47,3 %) | 66,0/142 | 12 | 12 tâches | 53 tâches | 56 tâches | 48,23 $ |
| `full-strict` | 3.20.12 | 59,0/154 (38,3 %) | 52,0/142 | 5 | 1 tâche (Paint, 4 év.) | 0 | 26 tâches | 53,82 $ |
| `full-normal-3.20.13` | 3.20.13 | **partiel** : 51,0/117 (43,6 %), arrêté au plafond | 46,0/109 | 13 | 9 tâches | 16 tâches | 45 tâches | 36,78 $ |

- Le passage 3.20.13 n'est **pas une note finale** : 37 tâches non jouées (vs_code 5, msedge 3, vlc 21, windows_calc 3,
  clock 4). Il a régressé sur LibreOffice (Calc 5/24, Writer 1/19, contre 8/24 et 7/19 en 3.20.12), voir §3.
- 9 tâches Chrome n'avaient pas pu démarrer dans les deux passages 3.20.12 (Chrome 159 ignore le port de débogage sur le
  profil par défaut) ; corrigé dans le banc (jonction `C:\Users\Docker\ChromeDebugProfile`, `patch_run.py`, `deploy_vm.py`) :
  les 16 tâches Chrome se jouent depuis, 4/16 réussies.
- Répétition 3.20.13 (`r19-3.20.13-normal`) : 9,1/12, 3,22 $. Témoin (agent Navi de l'arène, même modèle) : mesure sur
  3 tâches, 3/3, 0,36 $ par tâche (`control-probe`), passage complet non lancé.

**Crédit API** : 197,68 $ dépensés sur les 200 $ du crédit actuel (registres) ; le reste (~2 $) expire le 06/01/2027.
Nouveau crédit de 200 $ le 07/01/2027. La clé est dans le coffre NexusSecure (le fichier par défaut du paramètre
`-KeyFile` de `waa.ps1`), sur une organisation sans moyen de paiement ; **elle expire le 15/01/2027**. Ne jamais l'afficher, la copier ni la committer : `waa.ps1` la lit et la passe par
l'environnement.

## 2. Corrigé et vérifié

Dans 3.20.13 (publiée) : Alt+lettre en arrière-plan (menus LibreOffice), Ctrl/Maj vers une appli au premier plan quand
personne ne tape, menus « (popup) » listés et cliquables, garde-fous limités au geste, suites qui continuent après un
« ~ » vers un point de la dernière image, clics `[N]` au centre visible dans Qt (VLC). Chaque correctif a son test
(`tests/WaaFullRunFixesTests.cs`, `NativeObservationTests.cs`). Banc : Chrome réparé, processus OpenWith fermés entre les
tâches, réserve du plafond corrigée (les images ne comptent plus comme du texte), chaîne de passages détachée et
reprenable (`waa-chain.ps1`), arrêt propre de la VM.

**Rejeu sans modèle** (`waa.ps1 -Replay <dossier de résultats>`, `replay_compare.py`) : vérifié fidèle. Rejouer les 43
tâches LibreOffice du passage 3.20.13 avec le moteur 3.20.13 redonne exactement les mêmes notes (6,0/43, 0 gagnée, 0
perdue, `results/replay-lo-3.20.13`).

## 3. Non validé (branche `waa-wip`, non publié)

- **Régression LibreOffice de 3.20.13** : la lecture des menus « (popup) » de LibreOffice par UI Automation envoie
  `WM_GETOBJECT(OBJID_CLIENT)` (prouvé par `tests/SelfDrawnPopupTests.cs`), ce qui allume le pont d'accessibilité de
  LibreOffice ; dans le passage, après quelques menus lus, Calc a répondu « Unexpected HRESULT » à toute lecture, s'est
  figé, et la remise à zéro de l'arène a échoué ensuite (« Access is denied », 53 fois) : toutes les tâches Calc et
  Writer suivantes ont échoué. Correctif écrit (`ComUia.SelfDrawnPopup` : ces menus sont lus sur leur image seulement) et
  testé, mais **le rejeu n'a pas reproduit le blocage** (0 « HRESULT » au rejeu de référence) : cause seulement probable,
  correctif non validé, 3.20.14 non publiée. Le rejeu du correctif (`replay-lo-dev`) a été arrêté après 2 tâches.
- Banc : fermeture des applications qui ne répondent plus entre les tâches (`close_leftovers`).
- VS Code : texte et touches vers un champ qui a le focus mais hors de vue (zone de saisie de Monaco) sans le faire
  défiler (`McpServer.FocusedInputSink`, testé, non rejoué).
- Agent : l'avis « N étapes restantes » faisait abandonner l'agent (« blocked » dans 52/117 tâches, plus aucune tâche
  à court d'étapes) ; il ne demande plus que d'enregistrer et de continuer. Non vérifiable sans crédit.

## 4. Reste à faire, par tâches gagnées (estimations sur les passages)

1. **LibreOffice** (43 tâches ; 15 réussies au mieux) : valider le correctif ci-dessus en reproduisant le blocage dans
   la VM de test (`look` répété sur les menus d'un Calc avec un gros classeur), puis rejouer Calc et Writer ; ensuite les
   menus, boîtes de dialogue et l'enregistrement « Keep current format ».
2. **Abandons de l'agent** (« blocked » 52/117 en 3.20.13) : vérifier au premier passage payant que l'avis corrigé ne
   fait plus abandonner.
3. **VLC** (21 tâches, ~7,8) : les menus Qt ne s'ouvrent pas en arrière-plan (ni Alt+M ni clic) ; piste : activation
   simulée (`WM_ACTIVATE`/`WM_NCACTIVATE`) comme pour Chromium, à tester dans la VM.
4. **Chrome** (16 tâches, 4) : `look` avec `foreground:true` dépasse 150 s sur les pages lourdes (lonelyplanet, airbnb)
   ouvertes par la préparation ; borner la lecture UI Automation dans le temps et rendre un arbre partiel. Règle de la
   première saisie au premier plan : par conception.
5. **VS Code** (24, 10 à 14) : correctif Monaco ci-dessus à rejouer ; menus de la barre de titre.
6. **Faux succès du modèle** (12 et 13) : tâches impossibles déclarées faites (VS Code), réglages Edge relus comme faits
   mais contredits par l'évaluateur (profil probable), évaluateurs qui ne peuvent pas réussir (détail dans
   `failures-full.md`). Aucun faux succès ne vient d'un ✓ de NexusWindows.

## 5. Méthode

- Un correctif est retenu seulement s'il gagne au rejeu sans perdre ailleurs : rejeu de référence avec la version
  publiée, rejeu du correctif avec `-NexusZip` (paquet local, `commun/package.ps1`), puis
  `python3 replay_compare.py <référence> <correctif>` (dans WSL). Ensuite les barrières : `test.ps1`, banc scripté
  (`bench/run.ps1 -Tools nexuswindows`, 60/60, 0/0/0), WAA scripté (`bench/run.ps1 -Suite waa -WaaStart user` et
  `nexus`, 90/90 hors Edge), CI verte, publication selon `NexusSystem/RELEASING.md` (épinglage `pin-plugin.ps1`,
  installation locale par la tâche « NexusSystem Update » lancée par WMI).
- Un seul VM à la fois (moitié des cœurs) ; les passages tournent par `waa-chain.ps1` (détaché, reprenable, journal
  `~\.nexus\waa\chain.log`) ; les copies de disque de VM sont libérées après chaque passage.
- Règles : 0 faux succès venant de NexusWindows (un effet non relu est « ~ », jamais ✓) ; rien de propre à une tâche ;
  jamais une note partielle présentée comme finale.

## 6. Plan du 7 janvier 2027

Avant : publier la version validée, épingler `waa.ps1` dessus (`$NexusVersion`, `$NexusSha256` du `SHA256SUMS.txt` de
la release). Puis, le 7 janvier ou après, une seule commande (refuse de partir avant) :

```powershell
pwsh -NoProfile -File C:\Nexus\NexusHarness\NexusWindows\bench\waa-agent\run-2027-01-07.ps1
```

Elle enchaîne, dans cet ordre de priorité et avec ces plafonds (195 $ sur 200 $) : répétition normale 5 $ → passage
complet NORMAL 60 $ → passage complet STRICT 65 $ → témoin Navi 65 $. La même commande reprend ce qui n'est pas fini.
Un passage arrêté par son plafond n'est pas une note finale. Vérifier la répétition (≥ 9/12, 0 faux succès NexusWindows)
avant de laisser filer les passages complets ; en cas de problème, arrêter la chaîne (`docker stop winarena-nexus` dans
WSL) et corriger avant de relancer.
