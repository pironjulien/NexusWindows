# Reprise du dossier WindowsAgentArena (état au 22/12/2026)

Fichier de reprise pour Claude, Codex et Antigravity. Tout chiffre ci-dessous vient des dossiers `results/` de ce
répertoire (résumés `summary.md` / `summary.json`, registres `cost-ledger.jsonl`) et de `bench/results/`.

## 1. État

**Versions publiées de NexusWindows** : 3.20.15 à 3.20.19 (18/12), puis **3.20.20** (corrections de l'audit du 18/12 au
soir, §3 ter). Barrières de 3.20.20 : `test.ps1` vert (599 tests, 591 réussis, 8 ignorés hors `-Full`), banc scripté
60/60, 0 souris, 0 touche, 0 premier plan, médiane 274 ms (`bench/results/2026-12-18-nexuswindows-3.20.20`) ; WAA scripté
90/105 (90/90 hors Edge), 0 faux succès, 0 premier plan réellement tenu, dans les deux modes de démarrage ; rejeu des 64
tâches touchées (LibreOffice et VLC, enregistrement `full-strict`) contre la 3.20.19 publiée : 0 tâche perdue, 0 ✓ perdu
(§3 ter). Publiée le 18/12 (CI verte, 0 alerte), épinglée dans NexusSystem et dans `waa.ps1` (3.20.20, SHA-256
714edbb4…), installée sur ce poste ; essai à blanc passé avec elle (§3 bis).

**3.20.21** (19/12, menus Qt relus, §3 ter) : `test.ps1` vert (600 tests), banc scripté 60/60, 0/0/0, 287 ms
(`bench/results/2026-12-19-nexuswindows-3.20.21`), WAA scripté 90/105 (90/90 hors Edge) dans les deux modes, 0 faux
succès, 0 premier plan réellement tenu ; rejeu des 21 tâches VLC de `full-strict` contre 3.20.20 (`results/rp-vlc-strict-3.20.20`
contre `rp-vlc-strict-3.20.21`) : 6,1 → 6,1, 0 tâche perdue, 0 ✓ perdu, ✓ 0 → 2 (les menus maintenant prouvés). Publiée le 19/12
(CI verte, 0 alerte), épinglée dans NexusSystem et `waa.ps1` (SHA-256 d048f730…), installée sur ce poste.

**3.21.0 et 3.22.0** (21/12) : garde-fous de suppression définitive et douze langues, réponses en texte seul ; puis `act`
répond par ce qui a changé dans la fenêtre. 3.22.0 : `test.ps1` vert (642 tests), banc scripté 60/60, 0/0/0, 285 ms, WAA
scripté 90/105 (90/90 hors Edge), 0 faux succès. Rejeu des 64 tâches LibreOffice et VLC de `full-strict`
(`results/rp-lovlc-strict-3.20.20` contre `rp-lovlc-strict-3.22.0`) : 9,1 → 10,1, 0 tâche perdue, 0 ✓ perdu, ✓ 5 → 12. Dix
refus « Point is outside the observed window » viennent du rejeu (LibreOffice rouvert à 146 px de large au lieu de 946).

**3.23.0** (22/12) : menus de VS Code et sous-menus de LibreOffice en arrière-plan (§4, points 2 et 3), image jointe quand
une boîte de LibreOffice s'ouvre (défaut de la 3.22.0), suppressions définitives mieux reconnues. `test.ps1` vert (686
tests), banc scripté 60/60, 0/0/0, 287 ms, WAA scripté 90/105 (90/90 hors Edge), 0 faux succès. Publiée, épinglée dans
NexusSystem et `waa.ps1` (SHA-256 8188446a…), installée sur ce poste. Rejeu des 64 tâches LibreOffice et VLC : **aucune
perte due au moteur**, mais la note d'un rejeu bouge seule. Les 21 tâches VLC donnent 7,06 à chaque fois ; les 43 tâches
LibreOffice donnent 4, 3 et 1 avec la 3.22.0 (`rp-lovlc-strict-3.22.0`, `rp-lo-strict-3.22.0-2` et `-3`) et 3 et 2 avec la
3.23.0 (`rp-lovlc-strict-3.23.0` et `-2`), les écarts tenant aux trois mêmes tâches (Calc 4f07fbe9 et 7efeb4b1, Writer
4bcb1253). Cause : LibreOffice redémarre dans la VM (4 rejeux sur 5, les deux versions), avant Writer 936321ce ou pendant
0e47de2a, et sa « Document Recovery » cache les fenêtres suivantes. Un rejeu LibreOffice isolé ne départage donc pas deux
versions : en faire plusieurs de chaque.

**3.23.1** (22/12) : garde-fous revus depuis les gestes de tous les jours (un « Oui » jugé sur sa question, un mail ou un
fichier qui s'ouvre sans accord, Entrée jugée sur ce qu'elle active vraiment). `test.ps1` vert (748 tests), banc scripté
60/60, 0/0/0, 318 ms, WAA scripté 90/105 (90/90 hors Edge), 0 faux succès ; menus revus au labo. Publiée, épinglée dans
NexusSystem et `waa.ps1` (SHA-256 d6a76ec0…), installée sur ce poste. Pas de rejeu : seuls les garde-fous et la recherche
d'un article de menu ont changé.

**3.23.2** (22/12) : répare ce que les garde-fous de la 3.23.1 avaient cassé (liens de paiement ou d'envoi, choix d'un
moyen de paiement, questions de désinstallation). `test.ps1` vert (761 tests), banc scripté 60/60, 0/0/0, 296 ms, WAA
scripté 90/105 (90/90 hors Edge), 0 faux succès. Publiée, épinglée dans NexusSystem et `waa.ps1` (SHA-256 5ee6f851…),
installée sur ce poste. Pas de rejeu : seuls les garde-fous ont changé.

**3.23.3 et 3.23.4** (22/12) : la 3.23.3 redemande l'accord pour un lien qui valide une opération et pour Entrée dans la
boîte de publication de GitHub Desktop, et rouvre un sous-menu WPF fermé par un changement de premier plan ; la 3.23.4 ne
change que les guides (celui d'Antigravity dit la même chose que les deux autres). 3.23.4 : `test.ps1` vert (763 tests),
banc scripté 60/60, 296 ms (`bench/results/2026-12-22-nexuswindows-3.23.4`) ; ni WAA scripté ni rejeu. Publiée, épinglée dans
NexusSystem et `waa.ps1` (SHA-256 d3abeef0…), installée sur les deux PC ; essai à blanc passé avec elle.

**3.23.5** (22/12) : quand l'écran de la session n'est pas affiché, un menu WPF se referme aussitôt ouvert ; la réponse le
dit au lieu de « not found ». `test.ps1` vert (765 tests), réponse vérifiée aussi pendant une vraie coupure d'affichage. Pas de
banc : seule la réponse change, la VM du banc affiche toujours son écran. Publiée, épinglée dans NexusSystem et `waa.ps1`
(SHA-256 1571311d…), installée sur les deux PC ; essai à blanc passé avec elle.

**Agent des passages du 7 janvier : Claude Opus 5.6** (décision de Julien, 21/12), effort medium, mêmes prix qu'Opus 5.5.
Les registres d'avant le 21/12 comptent la lecture du cache à 0,40 $ au lieu de 0,20 $ : `full-normal` a coûté environ
41 $ et `full-strict` 45 $. L'écart avec les notes de décembre mêlera donc le modèle et NexusWindows ; le témoin (même
modèle, sans NexusWindows) dit ce que l'outil apporte.

**Passages officiels de décembre** (Claude Opus 5.5, effort medium, 15 étapes, protocole de l'arène inchangé) : aucun nouveau
depuis le 17/12 (crédit épuisé). Notes inchangées :

| Passage | Version | Note | Sans les 12 tâches de répétition | Faux succès | Coût |
|---|---|---|---|---|---|
| `full-normal` | 3.20.12 | 72,8/154 (47,3 %) | 66,0/142 | 12 | 48,23 $ |
| `full-strict` | 3.20.12 | 59,0/154 (38,3 %) | 52,0/142 | 5 | 53,82 $ |
| `full-normal-3.20.13` | 3.20.13 | **partiel** : 51,0/117 (43,6 %), arrêté au plafond | 46,0/109 | 13 | 36,78 $ |

Aucune note de 3.20.14 ni de 3.20.15 n'existe : les rejeux ci-dessous ne sont ni une note ni une projection.

**Crédit API** : épuisé jusqu'au 07/01/2027 (nouveau crédit de 200 $). La clé est dans le coffre NexusSecure (fichier
par défaut du paramètre `-KeyFile` de `waa.ps1`), **elle expire le 15/01/2027**. Ne jamais l'afficher, la copier ni la
committer.

## 2. Ce que 3.20.14 corrige (trouvé dans la VM de l'arène sans modèle, `lab.ps1`)

- **VLC (21 tâches)** : ses menus s'ouvraient bien en arrière-plan, mais la fenêtre de menu de Qt
  (`Qt5QWindowPopupDropShadowSaveBits`, titrée « vlc ») était prise pour une ombre : aucun outil ne la listait, l'agent
  croyait les menus morts. Elle est maintenant listée « (popup) » ; dans le labo, Outils > Préférences s'ouvre derrière
  le Bloc-notes, menu lu par nom. L'activation simulée (`WM_ACTIVATE`/`WM_NCACTIVATE`/`WM_SETFOCUS`) n'était donc pas
  nécessaire et n'a pas été ajoutée.
- **VLC, contrôles nommés** : dans Qt, l'identifiant UI Automation change à chaque lecture ; tout geste sur un nom
  (`checkbox:…`, `button:…`) échouait (« control identity changed », 32 fois dans les tâches VLC de `full-normal`).
  Clic, coche (prouvée par l'état relu par nom, « = » si déjà fait), saisie dans un champ (clic, effacement touche par
  touche, texte vers le focus, valeur relue) : vérifiés dans le labo sur les Préférences de VLC (dossier
  d'enregistrement, « Start in minimal view mode »). Liste déroulante Qt : refusée avec la marche à suivre (clic, puis
  l'option dans sa « (popup) »).
- **Chrome** : une fenêtre de plus de 4 096 éléments faisait échouer `look` et tout `act` (« Accessibility tree exceeds
  inspection bound », 3 appels perdus dans `full-normal`, tâche 44ee5668) ; l'arbre lu jusque-là est rendu, le reste
  marqué `unreadable`. Une lecture niveau par niveau s'arrête à 20 s. Le dépassement de 150 s de `look` avec
  `foreground:true` sur les pages `chrome://settings` (6 tâches du passage 3.20.13) **n'a pas été reproduit** dans le
  labo (0,2 à 0,5 s sur lonelyplanet, airbnb, bing, couverts ou non) : cause inconnue, la borne ne couvre qu'une piste.
- **VS Code** : texte et touches vers le champ qui a le focus même hors de vue (Monaco, `McpServer.FocusedInputSink`).
  Rejeu des 19 tâches VS Code contre le rejeu de référence 3.20.13 : 0 tâche gagnée ou perdue, 2 étapes en moins en
  échec, 0 en plus ; « Target still out of view after scrolling » 1 → 0.
- **Banc (pas le moteur)** : entre deux tâches, toute application qui ne répond plus est fermée
  (`close_leftovers`, `agent.py`). Labo : un Calc gelé (processus suspendu) répond « Unexpected HRESULT » à tout appel,
  exactement l'erreur du passage 3.20.13 ; le filtre `taskkill STATUS eq NOT RESPONDING` l'a raté, `Process.Responding`
  l'a trouvé, et la tâche suivante a rouvert un Calc sain. Dans le passage, le Calc gelé avait coûté les 5 dernières
  tâches Calc et 7 Writer. L'avis « N étapes restantes » ne pousse plus l'agent à abandonner (non vérifiable sans
  crédit). `scrub_results.ps1` ne plante plus quand une seule ligne est nettoyée.

**Non retenu : `ComUia.SelfDrawnPopup`** (branche `waa-wip`, « les menus de LibreOffice lus par UI Automation allument
son pont d'accessibilité et le figent ») : réfuté dans le labo. 30 lectures de menus « (popup) » d'un Calc avec
classeur, puis la lecture d'un menu : aucun blocage, et le pont d'accessibilité de LibreOffice (`UAccCOM.dll`) jamais
chargé. Le correctif aurait en plus retiré l'arbre des menus Qt de VLC, qui donne leurs éléments par nom. Cause du gel
du 17/12 : inconnue (il a suivi l'enregistrement Ctrl+S de l'évaluateur et la fermeture de l'arène, pas un geste
précis de l'agent) ; le banc le rattrape désormais au lieu de le subir.

## 3. Rejeux sans modèle de 3.20.14 (18/12)

| Rejeu | Moteur | LibreOffice (43) | VS Code (19) | Chrome (17) |
|---|---|---|---|---|
| enregistré (`full-normal-3.20.13`) | 3.20.13 | 6,0 | 10,0 | 4,0 |
| `replay-lo-3.20.13` / `replay-ref-3.20.13-vc` | 3.20.13 publiée | 6,0 | 4,0 | 2,0 |
| `replay-dev-3.20.14` | 3.20.14 (paquet local) | 5,0 | 4,0 | 2,0 |

- Rejeu fidèle seulement pour LibreOffice : VS Code et Chrome redonnent 4 et 2 avec le même moteur 3.20.13 (pages en
  direct, minutage) ; on compare donc 3.20.14 au rejeu de référence, jamais à l'enregistrement.
- Contre la référence : **0 tâche perdue** sur VS Code et Chrome ; LibreOffice : Calc 01b269ae 1 → 0 avec des marques
  identiques à chaque étape, et le rejeu de référence 3.20.13 du 17/12 au soir la donne aussi à 0 : bruit de
  l'environnement, pas le moteur. Étapes en échec : LibreOffice 8 de moins, 0 de plus ; VS Code 2 de moins, 0 de plus ;
  Chrome 5 de moins, 8 de plus, dans 4 tâches : 2 où la fenêtre de Chrome était désactivée par une boîte modale dès
  le début (état de la VM), 2 où la page n'était plus dans le même état ; aucune n'a changé de note.
- Un rejeu ne peut pas montrer les gains de VLC (menus vus, noms utilisables) ni ceux du Calc gelé : ils changent ce
  que l'agent verrait, donc ses gestes ; seul le passage du 7 les mesurera.

### Rejeux complets, appel par appel (nuit du 17 au 18/12, `replay_compare.py`)

Les trois passages complets rejoués avec 3.20.13 publiée puis 3.20.14 (`results/rp-*`). Les nombres sont des réponses
du moteur et des notes de rejeu, **pas une note WAA** : rejouer l'enregistrement 3.20.13 avec 3.20.13 elle-même donne
51 → 23 et fait perdre un ✓ à 73 appels (fenêtres et pages qui ne sont plus les mêmes). On ne compare donc que les deux
rejeux entre eux.

| Mode (source) | Tâches | Note de rejeu 3.20.13 → 3.20.14 | ✓ | ✗ | menus | raccourcis | garde-fous | coupe de lot | identité | fenêtre inconnue |
|---|---|---|---|---|---|---|---|---|---|---|
| STRICT (`full-strict`) | 153 | 29 → 29 (+1 Paint, −1 Edge) | 78 → 70 | 303 → 305 | 38 → 37 | 24 → 19 | 38 → 33 | 0 → 0 | 37 → 27 | 478 → 466 |
| NORMAL (`full-normal`) | 153 | 30 → 33 (+Calc 4f07fbe9, +Paint, +Réglages) | 78 → 75 | 179 → 173 | 15 → 16 | 16 → 16 | 32 → 36 | 0 → 0 | 37 → 31 | 583 → 583 |
| NORMAL 3.20.13 (`full-normal-3.20.13`) | 118 | 24 → 25 (+Chrome, +Edge, −Réglages) | 40 → 38 | 103 → 97 | 3 → 3 | 4 → 5 | 7 → 8 | 0 → 0 | 1 → 0 | 554 → 548 |

Les 17 appels qui perdent un ✓ (bloquants pour l'outil) ont tous été relus ; aucun ne vient du code de 3.20.14 :
- 7 dans Chrome où la fenêtre est **désactivée dès le premier `look`** (une boîte modale de Chrome à l'ouverture, avant
  tout geste), puis les index qui en découlent. Ça arrive aussi avec 3.20.13 (3 tâches Chrome sur 17 dans chacun des
  deux rejeux `rp-n13`, 1 sur 17 dans le vrai passage 3.20.13) : état de la VM, à éclaircir avant le 7 (§4.4).
- 4 « No window matches » : le rejeu redonne le numéro de fenêtre de l'enregistrement ; 1 dans Edge (hors périmètre,
  lu au premier plan).
- 3 où l'index rejoué désigne un autre élément (Explorateur : « Photos » au lieu de « SpecialProjects », donc « ~ »
  honnête ; Réglages, Horloge).
- 2 boîtes fermées par un clic (Writer 88fe4b2d, VLC fba2c100) : « ✓ fenêtre fermée » en 3.20.13, « ~ » en 3.20.14
  parce que la boîte s'est fermée juste après la relecture ; code de cette relecture identique dans les deux versions.
- Les tâches perdues changent de sens d'un rejeu à l'autre (Edge 1376d5e7, Réglages 46adf721) : bruit.
- Chrome : les 17 tâches de `rp-n13` et les 8 tâches enregistrées de `full-strict`/`full-normal` ont toutes été
  jouées (transcription présente). **Aucun rejeu Chrome à refaire**, mais la première tâche Chrome de chaque passage
  restait bloquée 20 min (relancée par `supervise.py`, 7 fois les 17-18/12) : cause trouvée au labo le 18/12, voir
  ci-dessous.

### Rejeu STRICT de 3.20.15 (18/12, `results/rp-strict-3.20.15`, préparation Chrome corrigée)

Contre `rp-strict-3.20.14` : note de rejeu 29 → 28 (+1 Paint 44dbac63 ; −1 Paint 15f8de6e, qui avait changé de sens
dans l'autre direction entre 3.20.13 et 3.20.14 ; −1 Explorateur f934d80d), ✓ 70 → 73, ✗ 305 → 272 ; garde-fous
33 → 25, identité 27 → 25, menus 37 → 35, raccourcis 19 → 30. **0 blocage relancé** (au lieu d'un par passage) et
**0 fenêtre Chrome désactivée au départ** (4 dans `rp-strict-3.20.14`). Les 12 appels qui perdent un ✓ : 8 « Text
input requires an editable field » et 2 « No ScrollItemPattern » viennent d'un seul décalage d'index dans
l'Explorateur (un dossier « MyFolder » épinglé dans l'accès rapide par une tâche précédente : la barre d'adresse passe
de [99] à [100], le rejeu redonne [99]) ; 1 numéro de fenêtre enregistré (VS Code) ; 1 cible absente qui en découle.
Aucun ne vient du code de 3.20.15 (seuls `HungApplication.cs` et la recherche OCR par rôle ont changé, aucun code de
lecture d'arbre).

### Écart déclaré au protocole de l'arène : Chrome `--no-first-run` (18/12)

Au premier démarrage de Chrome d'un passage (copie neuve de l'image), Chrome ouvre sa fenêtre « Sign in to Chrome »
(`chrome://intro`) à côté de la fenêtre de la tâche (labo du 18/12). La préparation des onglets s'y bloquait après le
premier onglet (20 min perdues par passage) et, dans 1 à 3 tâches Chrome sur 17, la fenêtre de la tâche était
désactivée dès le premier `look`, avec 3.20.13 comme avec 3.20.14. Le banc lance donc Chrome avec `--no-first-run`
(`patch_run.py`, avec un test). C'est une correction de l'état de la VM, **déclarée** : chaque `summary.md` et
`summary.json` liste les écarts du banc à la préparation d'origine, lus dans la préparation réellement utilisée
(délais de 180 s, profil de débogage par chemin pour Chrome 136+, `--no-first-run`, attente du port de débogage). Le
témoin Navi passe par exactement la même préparation (même `setup.py` corrigé), et `-DryRun` le vérifie pour chaque
passage, témoin compris (lancé avec une clé que l'API refuse : aucun appel payé). Toute comparaison aux notes
publiées doit citer ces écarts.

## 3 bis. Contrôles de bout en bout avant le 7 (18/12)

- **Essai à blanc** `run-2027-01-07.ps1 -DryRun` : passé le 18/12 avec 3.20.19 (audit, 10 min 53). Il refait
  maintenant aussi : le contrôle de clé du vrai départ avec une clé refusée (401 : rien ne part), la chaîne avec report
  des plafonds (STRICT 65 + 6 $ laissés par la répétition), l'arrêt du témoin dès le refus de l'API (raison `api` dans
  son résumé, chaîne arrêtée, code 4), le seuil de la répétition (la tâche rejouée est sous 9 : la chaîne s'arrête
  avant les passages payants, code 5) et la reprise. Chaque essai a ses propres noms de passages (`dry<horodatage>-…`) :
  un essai relancé avec la même version rejoue vraiment au lieu de reprendre les résultats laissés dans WSL par le
  précédent. **Passé le 18/12 à 22h20 avec 3.20.20 épinglée** (SHA-256 714edbb4…, 10 min 35, 0 $) : chaque contrôle
  OK, chaque tâche rejouée pour de bon (noms `dry1218220934-…`), report 65 + 6 = 71 $ sur le STRICT, témoin arrêté au
  401 (code 4), seuil non atteint (0 < 9, code 5), reprise qui saute tout. **Refait le 19/12 à 1h07 avec 3.20.21
  épinglée** (SHA-256 d048f730…, 10 min 36, 0 $) : mêmes contrôles, tous OK. **Refait le 21/12 à 23h09 avec 3.22.0
  épinglée et Opus 5.6 réglé** (SHA-256 70027127…, 12 min 17, 0 $) : tous OK. **Refait le 22/12 avec 3.23.0 épinglée**
  (SHA-256 8188446a…, 0 $) : tous OK, et **avec 3.23.1 épinglée**
  (SHA-256 d6a76ec0…, 0 $) puis **3.23.2** (SHA-256 5ee6f851…, 0 $), **3.23.4** (SHA-256 d3abeef0…, 0 $) et **3.23.5** (SHA-256 1571311d…, 0 $) : tous OK ; à refaire si une version plus récente est épinglée.
- **Mini-passage STRICT avec le modèle** (reste du crédit actuel, `results/mini-strict-3.20.14`, **pas une note**) :
  3 tâches jouées sur 5 avant la réserve du plafond (0,85 $ dépensés sur 2 $ : la réserve d'un appel au prix de repli
  bloque le reste). Calc ✓ ; Writer ✗ ; VLC ✗, faux succès **du modèle** (NexusWindows a répondu « ~ », jamais ✓) ;
  les menus de VLC apparaissent bien en « (popup) » et se cliquent par index. 0 souris, 0 touche ; 1 fenêtre devant
  dans Calc : la boîte « Confirm File Format » de LibreOffice ouverte par son propre Ctrl+S. Chaîne de bout en bout
  vérifiée : VM, épinglage, clé, agent, mode strict.

## 3 ter. 3.20.20 : corrections de l'audit du 18/12 au soir (labo sans modèle, `lab.ps1`)

- **VLC, saisie qui ajoute** : reproduit. Champ « Record directory or filename » réglé à « ...\recordings\monday »,
  puis `type` « \clip.mp4 » : 3.20.19 donne « ...\recordings\mond\clip.mp4ay » (le clic au milieu du champ y pose le
  curseur). 3.20.20 : « ...\recordings\monday\clip.mp4 », Bloc-notes resté devant. Fin est envoyée et traitée avant le
  texte (une touche postée devant des caractères aurait pris le premier comme texte, comme les retours arrière),
  seulement dans un champ d'une ligne (Fin dans une liste déroulante choisirait son dernier article).
- **LibreOffice, article grisé** : reproduit avec « Edit > Redo » (rien à refaire ; « Edit > Paste » grisé n'est même
  pas lu par l'OCR). 3.20.19 : « The menu stayed open… », le menu Édition reste ouvert, et l'appel suivant « Sheet >
  Insert Sheet at End... » échoue (« Window has no size »). 3.20.20 : le menu est refermé, l'étape dit que la commande
  n'a sans doute pas tourné (« ~ »), et l'appel suivant ouvre bien « Append Sheet ». Un menu Édition laissé ouvert par
  un clic posté sur la barre est refermé (Échap) avant le parcours, qui réussit. Les menus de VCL appartiennent au
  cadre (propriétaire relu au labo) : seuls ceux de la fenêtre visée reçoivent Échap.
- **Journal** : « within: element absent… » n'est plus coupé à « within » ; l'issue du rendu du premier plan après
  la réponse (fenêtre ouverte par le geste, Chrome qui s'active) est notée dans le journal partagé
  (`foreground-watch:restored`, `kept-by-user`…).
- **Rejeu** des 64 tâches LibreOffice et VLC de `full-strict` (`results/rp-lovlc-strict-3.20.19` contre
  `rp-lovlc-strict-3.20.20`) : 9,1 → 10,1 (+1 Calc 4f07fbe9, qui a déjà changé de sens entre deux rejeux), 0 tâche
  perdue par le moteur, 0 ✓ perdu. Dans le rejeu 3.20.20, LibreOffice a été relancé entre deux tâches (après Writer
  0b17a146, où le moteur n'a rien envoyé : toutes ses étapes visent une fenêtre absente) et a ouvert sa « Document
  Recovery » devant les 13 tâches Writer suivantes (1 perdue, Writer 4bcb1253). Ces 16 tâches Writer, rejouées seules
  sur une VM neuve (`rp-writer-strict-3.20.20`) : 2,0 → 2,0, 0 perdue, 0 ✓ perdu.
- **Menus de VLC avec une autre fenêtre devant** (vu le 18/12 au soir, traité en **3.20.21**, demande de Julien du
  19/12) : une fois, le clic sur « Tools » a fait prendre le premier plan à VLC ; le moteur l'a rendu au Bloc-notes, ce
  qui a refermé le menu, et l'étape disait « ~ envoyé ». **Non reproduit le 19/12** dans le labo malgré huit états :
  VLC neuf ou déjà utilisé, avec ou sans la boîte « Privacy », Bloc-notes, Calc, une boîte de Calc ou le bureau devant,
  délai de verrou du premier plan à 0, menu déjà ouvert. Chaque fois, le menu s'ouvre derrière sans rien prendre
  (posté, `foregroundTaken:false`), et « Preferences » s'y clique. La cause de la seule occurrence reste inconnue.
  Ce que 3.20.21 change : un clic sur un article de la barre de menus Qt est relu. Si le menu s'affiche, c'est un ✓ qui
  donne la fenêtre « (popup) » du menu. Si aucun menu ne s'affiche, c'est un ✗ qui dit pourquoi : premier plan pris puis
  rendu (le menu s'est refermé ; voie en arrière-plan : le raccourci de la commande), menu déjà ouvert refermé par le
  clic, ou rien d'ouvert. Il n'y a plus de « ~ » trompeur. Labo : ✓ sur « Tools », ✗ juste quand un second clic le
  referme, Bloc-notes resté devant.

## 4. Reste à faire, classé par gain attendu en mode STRICT (consigne de Julien, 17/12/2026)

Règles : aucun correctif qui rende NexusWindows plus visible (souris réelle, touches injectées, premier plan pris) pour
gagner des points en mode normal ; un correctif n'est retenu que s'il sert un vrai utilisateur hors du banc ; une
régression d'usage réel compte plus qu'un point WAA. Ce qui ne gagne qu'en mode normal passe en dernier.

1. **Abandons de l'agent** (« blocked » 52/117 en 3.20.13, souvent « pas de route en arrière-plan ») : gain direct en
   strict ; vérifier dans la répétition du 7 que l'avis corrigé ne fait plus abandonner.
2. **LibreOffice** (43 tâches) : menus, boîtes de dialogue, enregistrement « Keep current format », tous en arrière-plan.
   **3.20.18** : les menus dessinés de LibreOffice passent en arrière-plan (`menu` « Sheet > Insert Sheet at End... »
   etc., refusés « No Win32 menu bar » dans 14 tâches) : article lu par OCR dans la barre puis dans le menu ouvert,
   clic posté, Bloc-notes resté devant (labo : Insert Sheet at End, Rename Sheet, Format > Cells, Format > Paragraph,
   Insert > Page Break ; un article mal nommé referme le menu et liste ce qu'il montre ; un dialogue ouvert refuse avant
   tout envoi). Les sous-menus (3 niveaux : Fill Cells, Calculate) ne s'ouvraient pas en arrière-plan (ni clic ni
   survol postés, VCL suit le vrai pointeur). **3.23.0** : ils s'ouvrent par des flèches postées, l'article lancé
   seulement une fois vu surligné (labo du 22/12 : « Format > Rows > Height... » ouvre sa boîte, Bloc-notes devant ; un
   LibreOffice tout juste lancé passe devant 0,3 s à la première commande). Rejeu STRICT
   des 43 tâches (`rp-lo-strict-3.20.18`) : refus de menus 14 → 0, raccourcis refusés 29 → 7 ; 1 tâche perdue
   (Writer 4bcb1253) dont l'étape 1 ne trouve déjà plus la fenêtre enregistrée, avant tout geste : l'état de la VM.
   Reste : « Keep current format » (le bouton OCR par rôle de 3.20.15 le couvre), raccourcis refusés quand
   quelqu'un vient de toucher la VM (rejeu sans délai après la préparation de l'arène).
3. **VS Code** (24) : menus de la barre de titre en arrière-plan (Electron, sans premier plan). **Réglé en 3.23.0**
   (labo du 22/12) : l'action par défaut MSAA de l'article le clique sans premier plan, à toute profondeur (« File >
   New Text File », « View > Appearance > Zoom In », « File > Open File... », Bloc-notes devant). Ce qui suit est
   l'état d'avant. Labo du 18/12 : pas de route trouvée, rien de publié. Les menus sont bien lus (`menubar` et `menuitem` « File », « Edit »…
   dans l'arbre), mais ces éléments n'exposent aucun motif UI Automation (ni Invoke, ni ExpandCollapse, ni action par
   défaut) : `click` sur `menuitem:File` est refusé (« Needs the foreground », rien d'envoyé) et `menu` « File >
   Preferences > Settings » aussi (« No Win32 menu bar », message trompeur pour un menu HTML). Un clic posté
   (WM_LBUTTONDOWN/UP au point de « File », Bloc-notes devant) n'ouvre pas le menu et ne change pas le premier plan.
   Les touches (Alt, F10) prendraient le premier plan à la première entrée d'Electron : exclu en strict.
   **3.20.16** (demande de Julien) : ce refus dit maintenant ce qui est vrai, avant tout envoi, avec la liste de
   commandes de la fenêtre quand l'arbre en offre une qui se clique en arrière-plan (« This window's menu bar is drawn
   by the application (no accessibility pattern): it cannot be opened in the background; nothing was sent. In the
   background, its commands are in [32] button "Open Quick Access"… »), pour `menu` comme pour un clic sur
   `menuitem:File`. Labo : le clic sur [32] ouvre la boîte de commandes par UI Automation, Bloc-notes resté devant ;
   `setValue` « >Preferences: Open Settings (UI) » y affiche la commande. Reste ouvert : la lancer en arrière-plan
   (Entrée prendrait le premier plan ; un clic sur l'entrée déjà sélectionnée répond « = », rien d'envoyé).
   Rejeu des tâches VS Code (`rp-vc-strict-3.20.16`, 24 ; `rp-vc-n13-3.20.16`, 19) : menus 4 → 0 et 1 → 0 ; normal
   4 → 4 ; strict 3 → 2 par la tâche 4e60007a-2, dont les réponses du moteur sont identiques appel par appel (aucun
   geste n'atteint VS Code dans les deux rejeux) : l'état de la VM (Pylance installé ou non), pas le moteur ; 2 ✓
   perdus, tous deux des numéros de fenêtre enregistrés.
4. **Chrome** (16) : la cause des `look` de plus de 150 s sur `chrome://settings` (à reproduire avec la tâche telle
   que l'arène la prépare) ; la fenêtre qui désactivait Chrome dès l'ouverture est réglée par `--no-first-run`
   (écart déclaré, ci-dessus) ; les lectures de page qui exigent aujourd'hui `foreground:true` ne comptent qu'en normal.
5. **3.20.15** (prouvée au labo le 18/12) : un Calc gelé (processus suspendu) donne en 6 s ✗ « The application is not
   responding: soffice.bin (pid 4692), window "lab.xlsx — LibreOffice Calc". Nothing was read or sent » au `look` comme
   à l'`act`, puis tout repart à la reprise du processus. Dans « Confirm File Format » de LibreOffice (aucun bouton
   pour UI Automation), `button:Use Excel 2007-365 Format` est le texte OCR « use Excel 2007—365 Format » (mêmes mots,
   casse et tirets à part ; jamais une partie des mots) : clic en arrière-plan, boîte fermée (✓ fenêtre fermée relue),
   fichier enregistré. La boîte elle-même s'était mise devant toute seule (Ctrl+S de LibreOffice).
6. **Faux succès du modèle** (12 et 13) : détail dans `failures-full.md` ; aucun ne vient d'un ✓ de NexusWindows.
7. En dernier : tout ce qui ne gagne qu'en mode normal (premier plan agréé, Edge lu au premier plan).
8. **3.20.17 — l'étoile Gmail (session NexusBrowser, 18/12)**.
   - (c) **corrigé et prouvé** : un `expect` écrit sur l'index d'un élément que la page recrée sous un nouveau nom se
     lit sur l'élément à sa place (même rôle, mêmes ancêtres, même endroit). Labo : deux lignes avec un bouton « Off »
     chacune, celui de la première recréé en « On » au clic : ✓ en `background:uia` (3.20.16 répondait « Ambiguous
     postcondition target »). Le nom garde la main quand il désigne un seul élément des mêmes ancêtres (rejeu Chrome :
     une radio dont la page bouge restait ✓ seulement ainsi).
   - (a) **non reproduit** : au labo, Chrome 159 (profil normal et navigation privée, page non lisible en arrière-plan
     ou lisible, cibles à `pointerup`, `mousedown` et `click`, Chrome en partie couvert, Bloc-notes devant), chaque clic
     posté par le moteur ou à la main a eu son effet, sur le cadre comme sur `Chrome_RenderWidgetHostHWND`, sans
     prendre le premier plan. Le refus prévu aurait donc supprimé une route qui marche : pas publié. Seule
     l'honnêteté est livrée : sur une page non lisible, le « ~ » dit « its effect cannot be verified » et comment
     vérifier (image, ou `foreground:true` avec l'accord). Cause réelle de l'échec sur Gmail : inconnue (compte et
     page réels non reproductibles au labo sans connexion).
   - (b) **écrit, pas publié** : relire la fenêtre après l'activation agréée puis cliquer l'élément sous le point par
     UIA. Le labo n'a pas pu remettre Chrome dans l'état « page non lisible puis activation » (le processus était déjà
     amorcé, la page lisible) : sans preuve, retiré de 3.20.17.

## 5. Méthode

- Un correctif moteur est retenu seulement s'il gagne sans perdre ailleurs : labo (`lab.ps1`) pour le prouver sur
  l'application, rejeu de référence avec la version publiée (`waa.ps1 -Replay`, sans `-NexusZip`), rejeu du correctif
  avec `-NexusZip` (paquet local, `commun/package.ps1`), comparaison tâche par tâche et étape par étape. Ensuite les
  barrières : `test.ps1` et, seulement si la version change la façon de cliquer, de taper ou d'ouvrir les menus
  (`AGENTS.md`, « Decisions »), banc scripté (`bench/run.ps1 -Tools nexuswindows`, 60/60, 0/0/0), WAA scripté
  (`bench/run.ps1 -Suite waa -WaaStart user` et `nexus`, 90/90 hors Edge), CI verte, publication selon
  `NexusSystem/RELEASING.md`.
- Une seule VM à la fois (moitié des cœurs) ; le labo garde la distribution WSL éveillée tant que son conteneur tourne
  (WSL l'arrêtait 5 min après le dernier `wsl.exe`) ; les copies de disque de VM sont libérées après chaque passage
  (`lab.ps1 -Action stop`).
- Règles : 0 faux succès venant de NexusWindows (un effet non relu est « ~ », jamais ✓) ; rien de propre à une tâche ;
  jamais une note partielle présentée comme finale.

## 6. Plan du 7 janvier 2027

`waa.ps1` est épinglé sur la version dont `$NexusVersion` et `$NexusSha256` portent la valeur (SHA-256 du
`SHA256SUMS.txt` de la release ; `-DryRun` le revérifie). Le 7 janvier ou après, une seule commande (refuse de partir
avant) :

```powershell
pwsh -NoProfile -File C:\Nexus\NexusHarness\NexusWindows\bench\waa-agent\run-2027-01-07.ps1
```

Elle enchaîne, dans cet ordre de priorité, avec ces plafonds : répétition normale **6 $** → passage complet **STRICT
65 $** (la note qui porte l'argument « sans jamais toucher ta souris ni ton écran », en premier sur consigne de Julien
du 17/12) → passage complet NORMAL 60 $ → témoin Navi **64 $** ; 195 $ sur 200 $. **Report** (`waa-chain.ps1
-CarryOver`) : ce qu'un passage n'a pas dépensé sous son plafond s'ajoute au plafond du suivant (la répétition laisse
2 à 3 $ au STRICT, qui peut donc aller vers 67-68 $ ; le NORMAL et le témoin récupèrent ce que les précédents ont
laissé), le total ne dépassant jamais 195 $ (test : ce qui est reporté et dépensé est décompté). La répétition passe de
5 à 6 $ parce que le seuil ci-dessous exige ses 12 tâches notées (2,69 à 3,53 $ mesurés, plus la réserve d'un appel au
prix de repli, environ 1,2 $) ; le dollar vient du témoin, qui récupère les reports. La même commande reprend ce qui
n'est pas fini. Un passage arrêté par son plafond n'est pas une note finale.

Garde-fous automatiques (audit du 18/12, testés par `tests/WaaChainTests.cs`, `test_run_stop.py` et l'essai à blanc) :
- **Contrôle de la clé et du crédit** avant tout : un appel au modèle de quelques jetons (une fraction de centime).
  401, 402, 403 ou « credit balance » : rien ne part, avec la raison. **Non prouvé sans payer** : le cas où la clé
  passe (aucun appel payant avant le 7) ; le cas refusé (401) est prouvé à chaque essai à blanc.
- **Pendant un passage**, une clé ou un compte refusé par l'API (401, 402, 403, crédit épuisé) arrête le passage
  aussitôt (`run-stop.json`, raison `api`, au lieu de noter tâche après tâche), puis la chaîne.
- **Seuil après la répétition** : STRICT ne part que si la répétition a noté ses 12 tâches, fait au moins **9**, et n'a
  aucun faux succès juste après un ✓ de NexusWindows (le dernier `act` avant « done » avait une étape ✓). Sinon la
  chaîne s'arrête (code 5) avec la raison dans son journal. Ce critère est volontairement prudent : il signale aussi un
  ✓ exact suivi d'une mauvaise réponse du modèle (r19 : Edge 98cfcec4, la bonne case cochée pour le mauvais réglage ;
  sur les répétitions passées, seules r2, r3, r9 et r19 atteignaient 9, et r19 aurait été arrêtée par ce critère).
  Après lecture de `results\r20-<version>-normal\summary.md`, relancer **sans le seuil** :
  `pwsh -NoProfile -File ...\run-2027-01-07.ps1 -AcceptRehearsal` (la répétition, complète, est sautée).
- **Erreur** : un passage qui finit en erreur (conteneur, VM, `docker stop`…) arrête la chaîne ; un passage arrêté à
  son plafond la laisse continuer. Une VM déjà en route (un autre passage, le labo, un essai à blanc) fait refuser le
  départ au lieu d'être supprimée.
- **Arrêter la chaîne** (remplace l'ancienne consigne `docker stop`, qui laissait partir le passage suivant) :

  ```powershell
  pwsh -NoProfile -File C:\Nexus\NexusHarness\NexusWindows\bench\waa-agent\waa-chain.ps1 -Stop
  ```

  Le passage en cours finit sa tâche, s'arrête avant la suivante (résumé écrit), et aucun autre ne démarre. Le journal
  de la chaîne est `%USERPROFILE%\.nexus\waa\chain.log`. Relancer la commande du 7 reprend (un ancien fichier
  d'arrêt n'arrête pas une nouvelle chaîne).

Le 7, avant de lancer : vérifier dans la console que le crédit de 200 $ est arrivé et qu'aucun moyen de paiement ni
rechargement automatique n'est actif (invisible d'ici).
