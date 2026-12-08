#!/usr/bin/env python3
"""Builds TTU_Review.html: one section per polish branch, each issue with what was done, its media and a verdict."""
import html, json, os

HERE = os.path.dirname(os.path.abspath(__file__))
TITLES = {i['number']: i['title'] for i in json.load(open(os.path.join(HERE, 'issues.json')))}

# media: (file, caption). An .mp4 is a video (sound on), anything else an image.
BRANCHES = [
 dict(key='outils', name='polish/outils', sha='42aac2f9', resume="Commentaires et docs périmés corrigés. Rien de visible en jeu.", media=[], issues={
  221: ("combat.md décrit la recharge comme le code la calcule (N + 1 : le reste du tour et N tours).", None),
  370: ("L'infobulle de soundDelay parle de secondes de jeu (un hit stop la retient).", None),
  391: ("HudSounds ne dit plus qu'il n'y a pas d'événement de refus (RefuseCombat existe).", None),
  390: ("SkinnedMeshToMesh hache sa propriété Mesh une seule fois au lieu d'un nom en chaîne.", None)}),
 dict(key='textes', name='polish/textes', sha='9155fef1', resume="Les textes disent ce que fait le jeu, accords et typographie harmonisés en FR et EN.", media=[
   ('menus_options_0.jpg', "Options > Jeu : « 1 erreur enregistrée » et les libellés harmonisés")], issues={
  215: ("Un statut d'1 tour sur soi dure « jusqu'à votre prochain tour ».", None),
  216: ("Estoc : le malus de défense sert vos coups de ce tour ; Lame d'eau : le malus d'attaque, leur prochain tour.", None),
  217: ("Lame d'eau et Flaque disent qu'elles frappent une zone et leurs cibles ; la portée d'Estoc est une ligne.", None),
  301: ("Accords par chaînes « smart » : « Vaincu une fois », « Jamais vaincu ».", 'compendium_journal_1.jpg'),
  302: ("« 1 erreur enregistrée » au singulier dans les options.", 'menus_options_0.jpg'),
  305: ("Les intros de zone se coupent aux mêmes endroits en FR et en EN.", None),
  316: ("Double-clic : « équiper / retirer » partout.", None),
  317: ("Un seul nom par compteur (Salles visitées, Durée).", 'menus_pause.jpg'),
  318: ("« partie » et « graine » en français.", 'menus_menu_principal.jpg'),
  319: ("L'anglais de la victoire, de la salle au trésor et de la falaise dit la même chose que le français.", None),
  320: ("Apostrophes droites et … partout, minuscule après « Portée : », « la Faille ».", None),
  326: ("Les crédits nomment le Discord Social SDK.", None),
  349: ("L'avertissement du premier lancement devient un accueil qui présente l'Anniversaire et où trouver l'Originale.", None)}),
 dict(key='compendium', name='polish/compendium (Journal)', sha='3dedefd7', resume="Historique et Compendium deviennent un seul bouton et écran « Journal » (menu et pause) : quatre onglets, découvertes, historique enrichi.", media=[
   ('menus_menu_principal.jpg', "Menu principal : le bouton Journal"),
   ('compendium_journal_0.jpg', "Historique : bilan, meilleure partie épinglée, partie abandonnée, Rejouer cette graine"),
   ('compendium_journal_1.jpg', "Bestiaire : pastilles « Nouveau », inconnu en ???, attaques détaillées"),
   ('compendium_bestiaire_drareg.jpg', "Bestiaire : Drareg et ses deux phases"),
   ('compendium_journal_2.jpg', "Artefacts : compte par rareté, haïku sous le nom"),
   ('compendium_journal_3.jpg', "Statistiques")], issues={
  312: ("Un bouton « Journal » regroupe historique, bestiaire, artefacts et statistiques.", 'compendium_journal_0.jpg'),
  303: ("Le Journal s'ouvre aussi depuis la pause.", 'menus_pause.jpg'),
  306: ("F2 vers la Classique ferme le journal (menu et pause).", None),
  289: ("Compendium navigable au clavier et à la manette (les entrées prennent le focus).", None),
  290: ("Le bouton focalisé défile pour rester à l'écran.", None),
  291: ("Entrée active le bouton focalisé au lieu de copier la graine.", None),
  292: ("Les touches de page sont écrites et cliquables de chaque côté des onglets.", 'compendium_journal_1.jpg'),
  293: ("Fondu court et son de survol au changement de page.", None),
  294: ("L'onglet et la position de lecture sont gardés.", None),
  295: ("Pastille « Nouveau » sur le bouton, l'onglet et l'entrée.", 'compendium_journal_1.jpg'),
  296: ("Une carte en jeu annonce une nouvelle découverte (Anniversaire seulement).", None),
  297: ("Un artefact inconnu montre la silhouette de sa pièce.", 'compendium_journal_2.jpg'),
  298: ("Compte par rareté dans l'onglet Artefacts (« Commun · 6 / 9 »).", 'compendium_journal_2.jpg'),
  299: ("Le haïku sous le nom de l'artefact.", 'compendium_journal_2.jpg'),
  300: ("« Armure : 3 » au lieu de « +3 armure ».", None),
  218: ("Portée minimale, ligne, corps à corps et forme affichées.", 'compendium_journal_1.jpg'),
  219: ("Effets secondaires listés (poussée, attraction, armure, soin, statuts et leurs tours).", 'compendium_bestiaire_drareg.jpg'),
  243: ("Drareg : attaques par phase (phase 2 dès 150 PV, 2 PM).", 'compendium_bestiaire_drareg.jpg'),
  328: ("Un artefact vu dans un coffre mais laissé montre sa pièce et son nom.", None),
  385: ("Le menu ne charge plus aucun prefab d'ennemi (CompendiumData cuit).", None),
  386: ("Les pièces hors du cadre de défilement ne s'animent plus.", None),
  387: ("Pages reconstruites seulement quand la langue, l'édition ou les découvertes changent.", None),
  384: ("Une partie jouée dans les deux éditions est notée « Mixte ».", None),
  313: ("Le focus revient au bouton qui a ouvert l'écran.", None),
  308: ("Plus de ligne d'historique qui commence par « · ».", 'compendium_journal_0.jpg'),
  307: ("Rejouer une graine dans l'édition de la partie.", None),
  346: ("Le nom du personnage dans l'historique.", None),
  345: ("La version du jeu dans chaque partie archivée.", None),
  344: ("« Rejouer » dit qu'il est hors classement.", 'compendium_journal_0.jpg'),
  343: ("La meilleure partie et la première victoire épinglées, gardées au-delà des 20.", 'compendium_journal_0.jpg'),
  342: ("Dates relatives (complètes au survol) et bilan en tête.", 'compendium_journal_0.jpg'),
  338: ("Les parties abandonnées apparaissent dans l'historique.", 'compendium_journal_0.jpg'),
  333: ("La durée n'est plus remise à zéro après « Continuer ».", None),
  341: ("Les nouvelles découvertes listées dans les résultats.", None),
  340: ("Bouton « Rejouer cette graine » dans les résultats (masqué en Classique).", 'menus_resultats.jpg'),
  347: ("Les découvertes rattrapées une fois depuis l'historique.", None),
  325: ("Classes USS partagées renommées.", None)}),
 dict(key='menus', name='polish/menus', sha='fab13039', resume="Menus et HUD : touches affichées telles qu'assignées, Continuer qui dit ce qu'il reprend, outils de progression, 10e touche d'artefact.", media=[
   ('menus_menu_principal.jpg', "Menu principal"), ('menus_pause.jpg', "Pause : « La partie reprendra à l'entrée de cette salle »"),
   ('menus_options_0.jpg', "Options > Jeu : rapport de bug, astuces, effacer la progression"),
   ('menus_options_4.jpg', "Options > Contrôles : Artefact 1 à 10"), ('menus_resultats.jpg', "Résultats")], issues={
  235: ("Les popups de dégâts suivent la taille du texte.", None),
  211: ("La touche du bouton d'action est lisible en 720p.", 'menus_pause.jpg'),
  213: ("Les lignes de la fiche du personnage sont lisibles en 720p.", None),
  309: ("Jouer / Nouvelle partie / Rejouer demandent « Abandonner la partie ? ».", None),
  310: ("Le champ graine plafonne à int.MaxValue.", None),
  311: ("Entrée dans le champ graine lance la partie.", 'menus_menu_principal.jpg'),
  314: ("Le raccourci d'édition suit la touche réassignée.", 'menus_options_0.jpg'),
  315: ("La ligne d'aide de l'inventaire suit les touches réassignées.", None),
  321: ("La page Contrôles liste les touches de page et Retour.", 'menus_options_4.jpg'),
  322: ("Bouton « Réafficher » les astuces (Anniversaire).", 'menus_options_0.jpg'),
  323: ("Un clic ou Retour termine le décompte du score.", None),
  324: ("La bannière du boss ajoute le titre de Drareg.", None),
  327: ("La carte de zone reste 2,5 s + 0,03 s par caractère.", None),
  329: ("Une 10e touche d'artefact (touche 0).", 'menus_options_4.jpg'),
  330: ("Maj tourne la pièce en main dans l'autre sens (Anniversaire).", None),
  332: ("Un double-clic refusé dit « Pas de place dans le sac / coffre ».", None),
  334: ("Continuer affiche la partie reprise (salles, santé, quand).", None),
  335: ("Continuer reste désactivé en disant que la sauvegarde est illisible.", None),
  337: ("La pause dit que la partie reprendra à l'entrée de la salle.", 'menus_pause.jpg'),
  348: ("Les Grands Kameiko comptés parmi les Kameiko dans les résultats.", None),
  350: ("Astuces après la première victoire : sorties et touche du sac.", None),
  351: ("Effacer historique, journal et meilleur score en deux clics.", 'menus_options_0.jpg'),
  353: ("Copier les infos du rapport de bug en un clic.", 'menus_options_0.jpg'),
  212: ("La minimap estompe les salles coupées par son bord (3 variantes à choisir).", None)}),
 dict(key='combat', name='polish/combat', sha='630bb777', resume="Lisibilité du combat : télégraphe tenu jusqu'au coup, seuil de Drareg affiché, statuts prévisualisés, sort mortel pour soi confirmé.", media=[
   ('ennemis_tour_golem.mp4', "Tour du Golem : les cases rouges tiennent jusqu'à l'impact"),
   ('combat_apercu_statut.jpg', "Aperçu des statuts : « 10-20 · Attaque − · 2 » sur la cible"),
   ('combat_apercu_poussee.jpg', "Aperçu de poussée : anneau d'arrivée en pointillés"),
   ('ennemis_bd1.jpg', "Drareg : cran de mue sur la barre de boss")], issues={
  220: ("Le pool des salles double de nouveau Sacrifice explosif, comme l'original.", None),
  222: ("Les cases rouges d'un ennemi restent jusqu'à son coup.", 'ennemis_tour_golem.mp4'),
  223: ("Un cran sur la barre du boss à son seuil de phase.", 'ennemis_bd1.jpg'),
  224: ("Les aperçus plafonnés au seuil, « Mue » sur le coup qui l'atteint.", None),
  225: ("Un sort qui tue sûrement le joueur demande un second clic.", None),
  226: ("Les statuts qu'un sort poserait s'affichent avec leurs tours au-dessus des cibles.", 'combat_apercu_statut.jpg'),
  231: ("« Armure dissipée » au début du tour quand l'armure tombe.", None),
  233: ("Les popups de statut ajoutent leurs tours.", 'combat_auras_statuts.mp4'),
  236: ("Les indicateurs du compte à rebours de l'ultime créés une seule fois.", None),
  237: ("Le suivi des pivots ne garde plus une entrée par lanceur toute la partie.", None),
  259: ("Le coup plafonné : popup, poids et hit stop prennent la vraie perte.", None),
  260: ("Les sorts en file remboursés quand Drareg change de phase.", None)}),
 dict(key='ennemis', name='polish/ennemis', sha='e3e29e23', resume="Ennemis : morts complètes, réactions aux coups selon leur poids, Foot IK du Golem, télégraphes de Ruée et de poussée, zone sûre du Cataclysme.", media=[
   ('ennemis_coups.mp4', "Coups sur le Golem : réaction selon le poids, hauteur d'impact"),
   ('ennemis_tour_golem.mp4', "Tour du Golem : pas avec Foot IK et légère secousse"),
   ('ennemis_mort_golem.mp4', "Mort du Golem jouée en entier"),
   ('ennemis_rush.jpg', "Télégraphe de la ligne de la Ruée"), ('ennemis_onde.jpg', "Case d'arrivée d'une poussée"),
   ('attaques_cataclysme.mp4', "Compte à rebours du Cataclysme dès la phase 2, cases refuges"),
   ('ennemis_bd_sheet.jpg', "Mort de Drareg : ralenti, zoom, puis résultats")], issues={
  238: ("Les cases hors de portée du Cataclysme sont marquées refuges au dernier tour.", 'attaques_cataclysme.mp4'),
  239: ("Le compte à rebours du premier Cataclysme s'affiche dès le changement de phase.", 'attaques_cataclysme_indicateur.jpg'),
  240: ("Description de Drareg selon sa phase (panneau et journal).", 'compendium_bestiaire_drareg.jpg'),
  241: ("Le télégraphe montre où une poussée ou une attraction fait atterrir.", 'ennemis_onde.jpg'),
  242: ("Le télégraphe montre la ligne de la Ruée.", 'ennemis_rush.jpg'),
  245: ("Drareg meurt en entier (ralenti, zoom) avant les résultats.", 'ennemis_bd_sheet.jpg'),
  246: ("La mort du Golem n'est plus coupée (5,3 s).", 'ennemis_mort_golem.mp4'),
  247: ("La réaction aux coups suit leur poids.", 'ennemis_coups.mp4'),
  248: ("Loups et ours alternent sursaut gauche et droit.", None),
  249: ("Les Kameiko varient leur Entaille.", None),
  251: ("Foot IK pour le Golem.", 'ennemis_tour_golem.mp4'),
  255: ("Hauteur de l'impact selon la taille du corps.", 'ennemis_coups.mp4'),
  256: ("Recul, étincelles et sang orientés depuis l'impact.", 'ennemis_coups.mp4'),
  262: ("IA : une case objectif inaccessible est ignorée.", None),
  263: ("IA : plus d'exception si l'objectif est isolé.", None),
  264: ("Légère secousse de caméra aux pas du Golem.", 'ennemis_tour_golem.mp4')}),
 dict(key='audio', name='polish/audio', sha='131526aa', resume="Audio : limiteur sur le master, cris limités, cris des Grandes formes et du joueur, pause étouffée, ralenti entendu, réverbération par lieu, coffre selon la rareté. Les vidéos ont le son du jeu.", media=[
   ('audio_pause_etouffee.mp4', "Pause : musique et ambiance étouffées derrière le menu"),
   ('audio_coffre_rarete.mp4', "Coffre commun : révélation"), ('audio_coffre_legendaire.mp4', "Coffre légendaire : plus aigu, avec un scintillement"),
   ('ennemis_mort_golem.mp4', "Coup final : le ralenti s'entend"), ('combat_auras_statuts.mp4', "Statuts posés puis qui expirent (son d'expiration)"),
   ('menus_options_3.jpg', "Options > Audio : son en arrière-plan, son mono")], issues={
  257: ("Grand Kameiko et Grand Nanuko crient plus grave et plus sombre.", None),
  361: ("Option « Son en arrière-plan » : garder, baisser, couper.", 'menus_options_3.jpg'),
  366: ("La pause étouffe musique et ambiance.", 'audio_pause_etouffee.mp4'),
  367: ("Le ralenti du coup final baisse et assourdit les effets.", 'ennemis_mort_golem.mp4'),
  368: ("Le joueur crie quand il est blessé et quand il meurt (sons provisoires).", 'attaques_golem.mp4'),
  371: ("Réverbération par lieu : grotte, falaise, rêve.", None),
  372: ("Limiteur sur le bus master (-1 dBFS).", None),
  373: ("Au plus 2 cris de créatures à la fois, la mort passe avant la blessure.", None),
  374: ("La révélation du coffre monte avec la rareté, scintillement à partir d'épique.", 'audio_coffre_legendaire.mp4'),
  375: ("Option audio mono.", 'menus_options_3.jpg'),
  376: ("L'ambiance du menu fond sur le balayage du chargement.", None),
  377: ("Un son quand un statut expire.", 'combat_auras_statuts.mp4'),
  378: ("Les sons de balayage de transition muets en Classique.", None)}),
 dict(key='monde', name='polish/monde', sha='272d059e', resume="Monde : décors flottants décalés, mouvement réduit respecté, vent par lieu, neige qui s'apaise vers le jardin, pas d'entrée, lumière de CombatRoom06.", media=[
   ('monde_pas_entree.mp4', "Pas d'entrée : le personnage marche depuis la sortie"),
   ('monde_room06_avant.jpg', "CombatRoom06 avant : toute la salle teintée de bleu"), ('monde_room06_apres.jpg', "CombatRoom06 après"),
   ('monde_cmp15.jpg', "Décors flottants à des hauteurs différentes")], issues={
  269: ("Le cristal de CombatRoom06 : 6 m au lieu de 100 m (la salle n'est plus toute bleue).", 'monde_room06_apres.jpg'),
  274: ("En entrant dans une salle sans ennemi, le personnage marche depuis la sortie.", 'monde_pas_entree.mp4'),
  275: ("La neige est déjà en train de tomber quand elle reprend.", None),
  276: ("Les décors flottants ont chacun leur phase.", 'monde_cmp15.jpg'),
  277: ("Un vent par lieu : grotte 0,8, falaise 1,35 avec rafales, jardin 0,35.", None),
  278: ("La neige s'amincit sur les 3 salles avant l'antichambre, le pollen arrive.", None),
  281: ("Le mouvement réduit fige aussi les décors, la caméra et les rafales.", None),
  282: ("Groupes vides retirés de CombatRoom06, 14 et 15.", None),
  288: ("Collisions de neige plus légères.", None)}),
 dict(key='build', name='polish/build', sha='bb81cfa8', resume="Build et plateformes : sauvegardes sûres, réglages d'affichage locaux, reliques gardées, plantage détecté, build identifié, Steam, changement d'édition progressif et préchauffé. Surtout technique.", media=[
   ('build_switch.jpg', "Changement d'édition : pourcentage à côté du losange"), ('build_edition_classic.jpg', "En Originale après F2"),
   ('build_menu.jpg', "Menu : version du build"), ('build_menu_classic.jpg', "Menu en Originale")], issues={
  283: ("Un pourcentage à côté du losange pendant le changement d'édition.", 'build_switch.jpg'),
  284: ("Le volet reste sur la première salle (Mac).", None),
  285: ("La Classique préchargée seulement pour qui l'a déjà utilisée.", None),
  286: ("F2 ignoré pendant un tour ennemi ou un changement de salle.", None),
  287: ("Salles voisines préchargées avec InstantiateAsync.", None),
  336: ("Les reliques laissées dans les salles visitées reviennent avec Continuer.", None),
  352: ("« Ouvrir le dossier des journaux » marche sur Mac.", None),
  354: ("Après un plantage, le menu le dit et un clic ouvre les journaux.", None),
  355: ("Le build est identifié (2.0.0+run.sha) : journal, badge, rapport, Discord.", 'build_menu.jpg'),
  356: ("SafeFile écrit avec File.Replace et reprend un .tmp laissé.", None),
  357: ("Un fichier illisible est gardé en .corrupt, l'historique d'une autre version en .bak.", None),
  358: ("Les réglages de la machine dans display.json, hors Steam Cloud.", None),
  359: ("Relance par Steam si le jeu est lancé hors Steam.", None),
  362: ("Une seule instance du jeu.", None),
  363: ("La présence Steam nomme l'édition.", None),
  364: ("Nom de l'exécutable aligné entre Steam et le build.", None),
  365: ("Statistiques matérielles Unity désactivées.", None),
  379: ("Préchargement de la Classique avec délai maximal et erreurs journalisées.", None),
  380: ("Le menu préchauffe les shaders de l'autre édition.", None),
  381: ("Chauffe des shaders à budget de temps.", None),
  382: ("Un démarrage en Classique précharge pendant l'écran de lancement.", None),
  383: ("Les VFX rechauffés sur plusieurs images.", None),
  388: ("Les ennemis et Drareg trouvés une fois par entrée de salle.", None),
  389: ("Découvertes sauvées en quittant la salle, pas pendant le ralenti.", None),
  360: ("En partie : le classement garde graine et édition. Pas fait : la vue entre amis.", None)}),
 dict(key='combat-2', name='polish/combat-2', sha='68e5c69f', resume="Combat (suite) : statuts et armure visibles sur les corps, déplacement mis en file pendant un sort, anneau d'arrivée et refus neutre, déploiement côté entrée, pas deux fois la même salle.", media=[
   ('combat_auras_statuts.mp4', "Auras : Attaque + (braises), Défense + puis Défense −, armure en éclats de verre"),
   ('combat_auras.jpg', "Auras en gros plan"), ('combat_deplacement_en_file.mp4', "Déplacement cliqué pendant Barrière : marqué, joué après"),
   ('combat_apercu_poussee.jpg', "Anneau d'arrivée de la poussée"), ('combat_marks.jpg', "Anneau d'arrivée en gros plan")], issues={
  227: ("Chaque statut a son aura sur le modèle (Anniversaire).", 'combat_auras_statuts.mp4'),
  232: ("Éclats de verre cyan autour du corps tant que l'armure tient.", 'combat_auras_statuts.mp4'),
  261: ("Un déplacement cliqué pendant les sorts est mis en file et joué après.", 'combat_deplacement_en_file.mp4'),
  266: ("Les salles de combat pas encore vues sont tirées d'abord.", None),
  273: ("La case de déploiement par défaut est la plus proche de l'entrée.", None),
  279: ("Anneau en pointillés là où une poussée ou une ruée laisse l'entité.", 'combat_apercu_poussee.jpg'),
  280: ("Un clic refusé clignote en gris neutre, plus en rouge menace.", None),
  265: ("Mesuré : la menace de tous les ennemis coûte moins d'1 ms pour 6 ennemis, rien à faire.", None)}),
 dict(key='attaques', name='polish/attaques', sha='390a0156', resume="Attaques ennemies avec les VFX Anniversaire et leurs marques au sol, bannière de la seconde forme de Drareg, chemin du jardin en violet, garde-fou Wwise, matériau perdu de l'indicateur du Cataclysme.", media=[
   ('attaques_golem.mp4', "Golem : Chute de rochers puis Onde de choc (VFX Anniversaire)"),
   ('attaques_drareg_phase2.mp4', "Drareg : passage en phase 2, bannière « Forme libérée », plus de rose"),
   ('attaques_cataclysme.mp4', "Cataclysme annoncé : indicateur et refuges, sans magenta"),
   ('attaques_film_GolemRockFallPattern.jpg', "Planche : Chute de rochers du Golem"), ('attaques_film_GolemShockWavePattern.jpg', "Planche : Onde de choc du Golem"),
   ('attaques_film_DraregHauntingPattern.jpg', "Planche : Hantise de Drareg"), ('attaques_film_DraregPrecisionShotPattern.jpg', "Planche : Tir de précision de Drareg"),
   ('attaques_film_DraregUltimateSuccessPattern.jpg', "Planche : Cataclysme (fissure rose)"), ('attaques_film_DraregBasicDamagePattern.jpg', "Planche : attaque de base de Drareg (ancien VFX gardé, #404)"),
   ('attaques_jardin.jpg', "Sorties vers le jardin en violet"), ('attaques_jardin_survol.jpg', "Minimap : salle du jardin en violet au survol")], issues={
  214: ("Le timing d'EchoBomb est relu de nouveau (recovery remis dans le bloc).", None),
  228: ("Les attaques ennemies laissent leurs marques au sol.", 'attaques_golem.mp4'),
  229: ("Hantise, Tir de précision, Onde de choc et Chute de rochers ennemis avec les VFX Anniversaire ; l'attaque de base de Drareg garde l'ancien (#404).", 'attaques_film_DraregHauntingPattern.jpg'),
  234: ("La Hantise inflige ses dégâts, puis baisse l'attaque.", 'ennemis_coups.mp4'),
  258: ("Bannière « Drareg / Forme libérée » à la fin de l'orbe.", 'attaques_banniere_phase2.jpg'),
  272: ("Les sorties de l'antichambre et de Drareg brillent en violet, la minimap aussi.", 'attaques_jardin.jpg'),
  392: ("Un hook bloque un commit qui change un .wwu sans banques régénérées. Pas fait : la moitié CI (#401).", None)}),
]

def media_tag(f, cap, big=True):
    src = 'media/' + f
    if f.endswith('.mp4'):
        return f'<figure><video src="{src}" controls preload="metadata" playsinline></video><figcaption>{html.escape(cap)}</figcaption></figure>'
    return f'<figure><a href="{src}" target="_blank"><img src="{src}" loading="lazy" alt=""></a><figcaption>{html.escape(cap)}</figcaption></figure>'

def thumb(f):
    if not f: return '<span class="tech">technique, vérifié par test</span>'
    src = 'media/' + f
    kind = '▶ vidéo' if f.endswith('.mp4') else 'capture'
    inner = f'<video src="{src}" muted preload="metadata"></video>' if f.endswith('.mp4') else f'<img src="{src}" loading="lazy" alt="">'
    return f'<a class="thumb" href="{src}" target="_blank" title="{kind}">{inner}<span>{kind}</span></a>'

out = []
total = 0
for b in BRANCHES:
    for f, _ in b['media']: assert os.path.exists(os.path.join(HERE, 'media', f)), f
    rows = []
    for n, (done, m) in b['issues'].items():
        total += 1
        if m: assert os.path.exists(os.path.join(HERE, 'media', m)), m
        t = html.escape(TITLES.get(n, '?'))
        rows.append(f'''<tr data-issue="{n}"><td class="num"><a href="https://github.com/TTUGames/TowardstheUnknown/issues/{n}" target="_blank">#{n}</a></td>
<td><div class="t">{t}</div><div class="d">{html.escape(done)}</div></td><td class="m">{thumb(m)}</td>
<td class="v"><button class="ok" data-v="ok">OK</button><button class="ko" data-v="ko">À revoir</button><input class="note" placeholder="note"></td></tr>''')
    gal = ''.join(media_tag(f, c) for f, c in b['media']) or '<p class="none">Rien à voir en jeu : changements de code et de docs.</p>'
    out.append(f'''<section id="{b['key']}" data-branch="{b['name']}">
<header><h2>{html.escape(b['name'])} <code>{b['sha']}</code> <small>{len(b['issues'])} issues</small></h2>
<div class="verdict"><button data-b="merge">Merger</button><button data-b="wait">Pas encore</button><span class="prog"></span></div></header>
<p class="resume">{html.escape(b['resume'])}</p>
<div class="gallery">{gal}</div>
<div class="bulk"><button class="allok">Tout OK pour cette branche</button></div>
<table>{''.join(rows)}</table></section>''')

nav = ''.join(f'<a href="#{b["key"]}">{b["name"].replace("polish/", "")}<span data-nav="{b["key"]}"></span></a>' for b in BRANCHES)

page = f'''<!DOCTYPE html><html lang="fr"><head><meta charset="utf-8"><title>Revue du polish : quoi merger</title>
<meta name="viewport" content="width=device-width,initial-scale=1"><style>
:root{{--bg:#0f1117;--panel:#171a23;--line:#262b38;--text:#e6e8ef;--mute:#8b91a3;--ok:#3ecf8e;--ko:#ff6b6b;--accent:#8c7bff}}
*{{box-sizing:border-box}} body{{margin:0;background:var(--bg);color:var(--text);font:15px/1.5 -apple-system,system-ui,sans-serif}}
nav{{position:sticky;top:0;z-index:5;background:#0f1117ee;backdrop-filter:blur(6px);border-bottom:1px solid var(--line);padding:10px 24px;display:flex;gap:6px;flex-wrap:wrap;align-items:center}}
nav a{{color:var(--text);text-decoration:none;padding:4px 10px;border:1px solid var(--line);border-radius:999px;font-size:13px}}
nav a span{{margin-left:6px;font-size:11px;color:var(--mute)}} nav a span.m{{color:var(--ok)}} nav a span.w{{color:var(--ko)}}
#copy{{margin-left:auto;background:var(--accent);color:#fff;border:0;border-radius:8px;padding:8px 14px;font-weight:600;cursor:pointer}}
main{{max-width:1240px;margin:0 auto;padding:24px}} .intro{{color:var(--mute);max-width:880px}}
section{{background:var(--panel);border:1px solid var(--line);border-radius:14px;padding:20px 22px;margin:22px 0;scroll-margin-top:70px}}
section header{{display:flex;align-items:center;gap:14px;flex-wrap:wrap}} h2{{margin:0;font-size:20px}} h2 code{{font-size:13px;color:var(--mute)}} h2 small{{font-size:13px;color:var(--mute);font-weight:400}}
.verdict{{margin-left:auto;display:flex;gap:6px;align-items:center}} .prog{{color:var(--mute);font-size:13px;margin-left:8px}}
button{{font:inherit;cursor:pointer;border:1px solid var(--line);background:#1f2330;color:var(--text);border-radius:8px;padding:5px 11px}}
.verdict button[data-b=merge].on{{background:var(--ok);color:#06210f;border-color:var(--ok)}} .verdict button[data-b=wait].on{{background:var(--ko);color:#2a0606;border-color:var(--ko)}}
.resume{{color:#c9ccd6}} .gallery{{display:grid;grid-template-columns:repeat(auto-fill,minmax(360px,1fr));gap:14px;margin:14px 0}}
figure{{margin:0;background:#0c0e14;border:1px solid var(--line);border-radius:10px;overflow:hidden}} figure img,figure video{{display:block;width:100%;aspect-ratio:16/9;object-fit:contain;background:#000}}
figcaption{{padding:8px 10px;font-size:13px;color:#c9ccd6}} .none{{color:var(--mute);font-style:italic}}
table{{width:100%;border-collapse:collapse;margin-top:6px}} td{{border-top:1px solid var(--line);padding:9px 8px;vertical-align:middle}}
td.num a{{color:var(--accent);font-weight:600;text-decoration:none}} .t{{font-weight:600}} .d{{color:#aeb3c2;font-size:14px}}
td.m{{width:150px}} .thumb{{position:relative;display:block;width:140px;border-radius:6px;overflow:hidden;border:1px solid var(--line)}} .thumb img,.thumb video{{display:block;width:100%;aspect-ratio:16/9;object-fit:cover}}
.thumb span{{position:absolute;left:4px;bottom:4px;background:#000a;font-size:11px;padding:1px 5px;border-radius:4px}} .tech{{color:var(--mute);font-size:12px;font-style:italic}}
td.v{{width:300px;white-space:nowrap}} td.v .note{{width:120px;margin-left:6px;background:#0c0e14;border:1px solid var(--line);color:var(--text);border-radius:6px;padding:5px 7px}}
tr.ok td.v .ok{{background:var(--ok);color:#06210f;border-color:var(--ok)}} tr.ko td.v .ko{{background:var(--ko);color:#2a0606;border-color:var(--ko)}}
tr.ok{{background:#3ecf8e0d}} tr.ko{{background:#ff6b6b12}} .bulk{{text-align:right}} .bulk button{{font-size:13px}}
#toast{{position:fixed;bottom:20px;left:50%;transform:translateX(-50%);background:var(--ok);color:#06210f;padding:10px 16px;border-radius:8px;font-weight:600;display:none}}
</style></head><body>
<nav>{nav}<button id="copy">Copier mes décisions</button></nav>
<main>
<h1>Revue du polish : quoi merger</h1>
<p class="intro">Les 11 branches empilées, de la base (<code>anniversary-edition</code>) à <code>polish/attaques</code>, avec leurs {total} issues.
Toutes les captures sont faites sur <code>polish/attaques</code>, qui contient toute la pile, dans l'éditeur en Anniversaire (graine 626262). Les vidéos ont le son du jeu (volume général à 80).
Une issue marquée « technique, vérifié par test » n'a rien à montrer à l'écran : elle a été vérifiée en Play mode ou par le bot, comme le dit le commit.
Pour chaque branche, marque <b>Merger</b> ou <b>Pas encore</b>. Tu peux aussi mettre OK, À revoir et une note sur chaque issue. Tes choix restent enregistrés dans ce navigateur.
Ensuite, <b>Copier mes décisions</b> et colle le texte dans Claude. Comme les branches sont empilées, merger une branche merge aussi toutes celles d'avant.</p>
{''.join(out)}
</main><div id="toast">Copié</div>
<script>
const KEY='ttu-review-v1'; const st=JSON.parse(localStorage.getItem(KEY)||'{{"i":{{}},"b":{{}},"n":{{}}}}');
const save=()=>localStorage.setItem(KEY,JSON.stringify(st));
function paint(){{
 document.querySelectorAll('tr[data-issue]').forEach(tr=>{{const n=tr.dataset.issue;tr.classList.toggle('ok',st.i[n]==='ok');tr.classList.toggle('ko',st.i[n]==='ko');const inp=tr.querySelector('.note');if(document.activeElement!==inp)inp.value=st.n[n]||''}});
 document.querySelectorAll('section').forEach(s=>{{const b=s.id,v=st.b[b];s.querySelectorAll('.verdict button').forEach(x=>x.classList.toggle('on',x.dataset.b===v));
  const rows=[...s.querySelectorAll('tr[data-issue]')],ok=rows.filter(r=>st.i[r.dataset.issue]==='ok').length,ko=rows.filter(r=>st.i[r.dataset.issue]==='ko').length;
  s.querySelector('.prog').textContent=ok+' OK · '+ko+' à revoir · '+rows.length;
  const nv=document.querySelector('[data-nav="'+b+'"]');nv.textContent=v==='merge'?'merger':v==='wait'?'pas encore':(ok+ko? (ok+ko)+'/'+rows.length:'');nv.className=v==='merge'?'m':v==='wait'?'w':''}});
}}
document.addEventListener('click',e=>{{const t=e.target;
 if(t.dataset.v){{const n=t.closest('tr').dataset.issue;st.i[n]=st.i[n]===t.dataset.v?undefined:t.dataset.v;save();paint()}}
 if(t.dataset.b){{const b=t.closest('section').id;st.b[b]=st.b[b]===t.dataset.b?undefined:t.dataset.b;save();paint()}}
 if(t.classList.contains('allok')){{t.closest('section').querySelectorAll('tr[data-issue]').forEach(r=>{{if(st.i[r.dataset.issue]!=='ko')st.i[r.dataset.issue]='ok'}});save();paint()}}
}});
document.addEventListener('input',e=>{{if(e.target.classList.contains('note')){{st.n[e.target.closest('tr').dataset.issue]=e.target.value;save();paint()}}}});
document.querySelectorAll('.thumb video').forEach(v=>{{v.closest('a').addEventListener('mouseenter',()=>v.play());v.closest('a').addEventListener('mouseleave',()=>v.pause())}});
document.getElementById('copy').onclick=()=>{{
 const L=['Revue du polish : mes décisions',''];
 document.querySelectorAll('section').forEach(s=>{{const v=st.b[s.id];
  const rows=[...s.querySelectorAll('tr[data-issue]')];
  const ok=rows.filter(r=>st.i[r.dataset.issue]==='ok').map(r=>'#'+r.dataset.issue);
  const ko=rows.filter(r=>st.i[r.dataset.issue]==='ko').map(r=>'#'+r.dataset.issue+(st.n[r.dataset.issue]?' ('+st.n[r.dataset.issue]+')':''));
  const notes=rows.filter(r=>st.i[r.dataset.issue]!=='ko'&&st.n[r.dataset.issue]).map(r=>'#'+r.dataset.issue+' : '+st.n[r.dataset.issue]);
  L.push(s.dataset.branch+' : '+(v==='merge'?'MERGER':v==='wait'?'PAS ENCORE':'non décidé')+' ('+ok.length+'/'+rows.length+' OK)');
  if(ko.length)L.push('  à revoir : '+ko.join(', '));
  if(notes.length)L.push('  notes : '+notes.join(' ; '));
  const rest=rows.length-ok.length-ko.length; if(rest&&v)L.push('  non revues : '+rest);
 }});
 const txt=L.join('\\n');navigator.clipboard.writeText(txt).then(()=>{{const t=document.getElementById('toast');t.style.display='block';setTimeout(()=>t.style.display='none',1500)}},()=>prompt('Copie ce texte :',txt));
}};
paint();
</script></body></html>'''
open(os.path.join(HERE, 'TTU_Review.html'), 'w').write(page)
print('issues', total)
