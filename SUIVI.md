# Suivi du polish (audit #210–#394) : où on en est au 08/12/2026

Cette branche orpheline (`suivi/revue-polish`) ne contient pas le jeu : elle garde le suivi, la page de revue et les outils
qui ont servi, pour reprendre depuis n'importe quel PC. Elle ne se fusionne jamais.

```
git fetch origin suivi/revue-polish
git worktree add ../TTU-suivi suivi/revue-polish   # ou : git show origin/suivi/revue-polish:SUIVI.md
```

- `revue/TTU_Review.html` : la page de revue (ouvrir dans un navigateur, les médias sont dans `revue/media`) ; `build.py` la
  régénère depuis `issues.json` et `media/`.
- `revue/minimap_212_variantes.jpg` : les 3 variantes à choisir pour #212 ; `revue/fleche_279.png` : la nouvelle flèche.
- `outils/` : les scripts de la revue (voir en bas).

Le backlog lui-même reste les issues GitHub (`gh issue list`) ; ce fichier dit dans quel ordre les reprendre.

## Ce qui est fusionné dans `anniversary-edition`

| Fusion | Branches | Issues fermées |
|---|---|---|
| 3951881d (PR #407) | outils, textes, compendium (Journal), menus, combat + suites de revue (Journal aussi dans l'Originale, rotation Maj dans les deux éditions, plus de description de l'ennemi au survol, graines de l'historique corrigées) | 86 |
| d76afcfa (PR #408) | ennemis, audio, monde, build | 62 + 250, 339, 369 |

Les deux builds Steam (beta `anniversary-edition`) sont vertes.

## Branches encore ouvertes

| Branche | Sur | Contenu | Bloqué par |
|---|---|---|---|
| `polish/combat-2` | anniversary-edition | auras de statut et d'armure sur les corps (#227, #232), déplacement mis en file pendant les sorts (#261), **flèche de déplacement en pointillés jusqu'à un carré en pointillés** (#279, d4ff743f, à valider), refus en gris neutre (#280), déploiement côté entrée (#273), pas deux fois la même salle (#266) | **#227 : les auras ne sont pas assez belles, à repolir avant de fusionner** |
| `polish/attaques` | polish/combat-2 | VFX Anniversaire et marques au sol des attaques ennemies (#228, #229), bannière de la phase 2 de Drareg (#258), portail et minimap violets vers le jardin (#272), recovery d'EchoBomb (#214), Hantise dégâts puis statut (#234), hook des banques Wwise (#392 en partie) | validée en revue ; elle est au-dessus de combat-2 (son `pairs.json` en dépend). Pour la fusionner avant, la rebaser sur anniversary-edition en sortant ce qui dépend de combat-2 |
| `manette` | — | travail manette (#132), pas de cette série | — |

Fusion = fast-forward avec les mêmes SHA : ouvrir la PR, puis `git push origin <sha>:anniversary-edition` sur le go de Bastien,
fermer les issues avec `gh issue close <n> --comment "… <sha>"`, supprimer la branche.

## Décisions attendues de Bastien

1. **#212 minimap** : quelle variante garder ? (`revue/minimap_212_variantes.jpg`, de gauche à droite : salles coupées par le
   bord, estompées à 0.3 (l'actuelle, déjà fusionnée), seulement les salles entières.) Le réglage est l'opacité des salles du
   bord dans le style de la minimap (`outils/Edge.cs` la change en direct).
2. **#215** : un statut de 1 tour posé sur soi est retiré au début de son tour suivant (`EntityStats.CountDownStatuses`) ; il
   sert pour le tour où on le lance et tient pendant le tour des ennemis. C'est le comportement voulu (« mana pour ce tour ») :
   confirmer, puis fermer l'issue.
3. **#279** : valider la flèche en jeu (Poussée, Ruée sur un ennemi). Réglages dans le prefab `Gameplay`, composant
   `MovePreview` : `arrowWidth` 0.13, `dashesPerMeter` 3.5, `headLength` 0.24, `squareInset` 0.42.
4. **#227** : repolir les auras de statut et d'armure, puis fusionner combat-2 (et attaques derrière).
5. **#267** : choisir parmi les 10 propositions de salle au trésor (commentaire de l'issue) ; **#268** : décider sur les
   captures des lumières de cristal.

## Reste à faire (issues ouvertes)

- Demandent des assets : #230, #244, #252, #254 (ennemis), #253 (gestes du joueur).
- Build / plateformes : #360 → #402 (vue amis du classement), #394 (GraphicsStateCollection, branche à part), #400
  (Steamworks à la main), #401 (tester en build ; #392 et #393 en dépendent), #189, #187, #182, #181, #180, #138, #201.
- À écouter / juger : #398 (réglages audio), #196, #195, #145.
- Bugs et suivis notés en route : #396 (panneau d'info sur l'aperçu des dégâts), #397 (survol de Drareg phase 2), #403
  (déplacement en file), #404 (attaque de base de Drareg), #406 (anciens prefabs VFX), #395, #399.
- Non faites : #331 (échanger deux pièces), #304 (texte de zone, à confirmer), #210 (lettre rognée en 720p, à voir sur Deck),
  #265 (mesurée, < 1 ms, à fermer avec combat-2), #205, #183, #132 (branche `manette`), #130.

## Règles de travail rappelées

- Travail sur branches `polish/*`, docs mises à jour dans le même commit, `coverage.py` de `classic-restore` avant un commit
  visuel, chaque changement visuel avec sa réponse Classic.
- Avant un playtest, sauvegarder `settings-editor.json` et `runs-editor.json`
  (`~/Library/Application Support/TTU Games/Towards The Unknown/` sur Mac, `%USERPROFILE%\AppData\LocalLow\TTU Games\Towards The Unknown\`
  sur Windows) ; après, les restaurer et supprimer `run.json` et `display-editor.json`.
- Compiler avec le Play mode arrêté (`bash .claude/skills/unity-compile/scripts/compile.sh`), sinon ça bloque.
- La CI Steam tourne sur le runner `corsair-ttu` (tâche planifiée `ttu-runner`) : s'il tombe en pleine build (vu le 08/12),
  le relancer (`Start-ScheduledTask ttu-runner`) et `gh run rerun <id>`.

## Outils (`outils/`)

Écrits pour le Mac de la session : les chemins en tête de `rv.sh` (`ROOT`, `OUT`, `RAW`) sont à adapter sur un autre PC.
`source outils/rv.sh` donne `P` (playtest.sh), `U <fichier.cs> <Type.Méthode> '[args]'` (script run), `GAME`, `SHOT <nom>`,
`REC`/`STOP` (vidéo, `Rec2.cs`), `BACKUP`/`RESTORE` (réglages), `RM` (room.sh).

| Script | Rôle |
|---|---|
| `Aim.cs` | viser l'artefact n de la barre |
| `Arw.cs` | régler la flèche de `MovePreview` en direct |
| `Jour.cs`, `PJour.cs` | ouvrir le Journal (menu principal, pause), changer de page |
| `Edge.cs` | opacité des salles au bord de la minimap (#212) |
| `Imp.cs` | réimporter un USS pendant le Play mode |
| `Insp.cs`, `Scr.cs`, `Seed.cs`, `QMove2.cs`, `Loud.cs`, `Vol.cs`, `Beep.cs` | sondes de la revue (UI, graine, file de déplacement, volume) |
| `Rec2.cs` | enregistrer une vidéo à la taille de l'écran |
| `resolve.py` | fusion mot à mot des blocs de conflit d'un rebase (docs) |
| `close.sh`, `close2.sh` | fermeture des issues des deux fusions (exemple) |
