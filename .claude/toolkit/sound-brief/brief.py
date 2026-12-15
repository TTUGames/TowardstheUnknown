"""The data of the sound brief: every placeholder sound to replace, and the clips that show them"""

# Each placeholder: Wwise event, French name, the file(s) to overwrite (Originals/SFX/...), target length, intention, bus,
# voices = the Wwise sound names that play it (to find it in the clips)
SOUNDS = []
CLIPS = []

# Completed in December 2026. Preserve the design brief as a reference for future batches.
DELIVERED_SOUNDS = [
    # ---- Orbe
    dict(key='Relic_Hover', group='Orbe de coffre', name="Survol d'une orbe", files=['Loot/Relic_Hover.wav'], length='~0,3 à 0,6 s', bus='SFX',
         when="La souris arrive sur une orbe posée au sol (ou sur sa case) : elle cesse de glitcher et s'illumine, ses failles s'allument, une onde fine part autour d'elle et elle lâche quelques fragments. Le même son pour toutes les raretés. Pas filmé.",
         intent="Une attirance : l'orbe « remarque » le joueur. Cristallin et surnaturel, de la même matière que les PickOrb mais plus léger, sans éclat : une promesse, pas encore la récompense. Supporte d'être rejoué souvent (va-et-vient de la souris)."),
    # ---- Ambiances
    dict(key='Ambience_Cave', group='Ambiances', name='Ambiance grotte', files=['Ambience/Ambience_Cave.wav'], length='boucle 60 s et plus', bus='SFX', loop=True,
         when="En continu dans les salles de type grotte (le spawn, les salles au trésor, la plupart des salles de combat). Fondu enchaîné de 2 s en changeant de lieu, derrière le volet de transition.",
         intent="Fond de faille enneigée : air froid, réverbération de roche, vent lointain et étouffé. Les salles sont au fond d'une faille, sous la neige qui tombe. Boucle sans couture, sans événement reconnaissable qui reviendrait à chaque tour. La musique joue par-dessus en permanence : laisser de la place. (Le placeholder actuel est l'ancienne ambiance unique du jeu.)"),
    dict(key='Ambience_Cliff', group='Ambiances', name='Ambiance falaise', files=['Ambience/Ambience_Cliff.wav'], length='boucle 60 s et plus', bus='SFX', loop=True,
         when="En continu dans les salles en falaise : Combat Room 02, 08, 09, 11, 16 et 18.",
         intent="Lieu ouvert et exposé : vent plus présent, rafales, sensation de vide en contrebas. Mêmes contraintes de boucle et de place pour la musique."),
    dict(key='Ambience_Dream', group='Ambiances', name='Ambiance onirique (jardin de Drareg)', files=['Ambience/Ambience_Dream.wav'], length='boucle 60 s et plus', bus='SFX', loop=True,
         when="En continu dans l'antichambre et la salle du boss.",
         intent="Le jardin de Drareg : pas de neige ni de vent froid ici. Calme, irréel, suspendu, une eau verte qui luit."),
    dict(key='Ambience_Water', group='Ambiances', name="Couche d'eau", files=['Ambience/Ambience_Water.wav'], length='boucle 30 s et plus', bus='SFX', loop=True,
         when="Par-dessus l'ambiance du lieu, dans toute salle qui a un bassin (grotte, falaise ou onirique). Jouée à -6 dB.",
         intent="Eau calme de bassin souterrain : clapotis léger, pas de cascade ni de rivière. Doit se poser sur les trois ambiances sans les brouiller. Les gouttes des stalactites ont leur propre son (Water_Drip) : ne pas les mettre dans la boucle."),
    dict(key='Water_Drip', group='Ambiances', name='Goutte de stalactite', files=['Map/Water_Drip_1.wav', 'Map/Water_Drip_2.wav', 'Map/Water_Drip_3.wav'], length='~0,3 à 0,5 s', bus='SFX',
         when="Ponctuel : une goutte tombe d'une stalactite et touche l'eau d'un bassin, toutes les quelques secondes, de plusieurs stalactites (salle du boss).",
         intent="Une goutte qui tombe dans une eau calme et profonde, avec un peu d'écho de grotte. Trois variations jouées au hasard : on les entend souvent, elles ne doivent pas lasser."),
    # ---- Bannières
    dict(key='Banner_Victory', group='Bannières de combat', name='Bannière « Victoire »', files=['UI/Banner/Banner_Victory.wav'], length='~1 à 1,5 s', bus='SFX',
         when="Fin du combat, juste après le finisher. La bannière reste 1,5 s.",
         intent="La résolution du combat, gratifiante, sans couvrir la queue du finisher."),
    # ---- Transitions et portails
    dict(key='Transition_In', group='Transitions et sorties', name='Volet de transition : couverture', files=['UI/Transition/Transition_In.wav'], length='~0,4 s', bus='SFX',
         when="Changement de salle (et chargement de scène, menu vers jeu) : des bandes obliques balayent l'écran pour le couvrir en 0,4 s.",
         intent="Un « whoosh » qui monte ou se referme. Deux sons séparés plutôt qu'un seul : le chargement entre les deux varie."),
    dict(key='Transition_Out', group='Transitions et sorties', name='Volet de transition : révélation', files=['UI/Transition/Transition_Out.wav'], length='~0,4 s', bus='SFX',
         when="La salle suivante est chargée, les bandes se retirent en 0,4 s.", intent="Le même geste, en sens inverse."),
    dict(key='Portal_Hover', group='Transitions et sorties', name="Survol d'une sortie", files=['Map/Portal_Hover.wav'], length='~0,2 à 0,4 s', bus='SFX',
         when="La souris arrive sur une sortie ouverte : son portail s'illumine, des ondes vont vers son centre et la salle visée bat sur la minimap.",
         intent="Une invitation légère, magique, de la même matière que les portails."),
    dict(key='Portal_Click', group='Transitions et sorties', name="Clic sur une sortie", files=['Map/Portal_Click.wav'], length='~0,3 à 0,5 s', bus='SFX',
         when="Clic sur une sortie : le joueur part vers elle, le volet de transition suit à son arrivée.",
         intent="Une validation, le portail qui « accepte » le joueur."),
    dict(key='Portal_Open', group='Transitions et sorties', name='Ouverture des sorties', files=['Map/Portal_Open.wav'], length='~1 à 1,5 s', bus='SFX',
         when="Une fois pour toutes les sorties d'une salle, quand elles s'ouvrent : à la victoire d'un combat, et en entrant dans une salle sans combat. Le bord du portail jaillit avec un éclair et une onde de choc, une bande de lumière monte, en vague depuis le joueur (1,1 s).",
         intent="L'ouverture d'un passage, énergique mais pas triomphale (la bannière de victoire joue en même temps)."),
    dict(key='Portal_Close', group='Transitions et sorties', name='Fermeture des sorties', files=['Map/Portal_Close.wav'], length='~0,3 à 0,4 s', bus='SFX',
         when="Une fois pour toutes les sorties qui se referment (0,35 s, l'ouverture jouée à l'envers). Rare en jeu : seulement si un combat commence alors que des sorties étaient ouvertes. Pas filmé.",
         intent="L'ouverture à l'envers, plus courte."),
    # ---- Retours de combat (pas filmés)
    dict(key='ArmorBreak', group='Retours de combat', name="Bris d'armure", files=['Combat/ArmorBreak.wav'], length='~0,5 s', bus='Impacts',
         when="Un coup emporte le reste de l'armure d'une entité (le joueur ou un ennemi) : des éclats de verre bleu jaillissent de son corps. Pas filmé.",
         intent="Verre qui se brise, net et bref, un peu cristallin (la couleur du bouclier). Plus fort qu'un coup ordinaire, sans couvrir le son de l'attaque qui l'a causé."),
    dict(key='Heal', group='Retours de combat', name='Soin', files=['Combat/Heal.wav'], length='~0,7 s', bus='Impacts',
         when="Une entité récupère de la vie : des particules vertes montent de son corps. Pas filmé.",
         intent="Doux et ascendant, apaisant : la contrepartie chaude d'un coup. Discret, il peut tomber plusieurs fois par combat."),
    dict(key='ArmorGain', group='Retours de combat', name="Gain d'armure", files=['Combat/ArmorGain.wav'], length='~0,5 s', bus='Impacts',
         when="Une entité gagne de l'armure : des particules bleues montent de son corps. Pas filmé.",
         intent="Une pose de matière, un léger tintement métallique ou cristallin qui s'installe : le contraire du bris d'armure."),
    dict(key='Status_Buff', group='Retours de combat', name='Bonus de statut', files=['UI/HUD/Status_Buff.wav'], length='~0,5 s', bus='UI',
         when="Un statut favorable est appliqué à une entité (attaque, défense...), en combat. Peut se répéter plusieurs fois dans un tour. Pas filmé.",
         intent="Une note claire qui monte, courte et légère. Même famille que le malus, en opposé."),
    dict(key='Status_Debuff', group='Retours de combat', name='Malus de statut', files=['UI/HUD/Status_Debuff.wav'], length='~0,5 s', bus='UI',
         when="Un statut défavorable est appliqué à une entité. Pas filmé.",
         intent="Une note qui descend, un peu sourde, courte. Le miroir du bonus."),
    dict(key='MoveConfirm', group='Retours de combat', name="Validation d'un déplacement", files=['UI/HUD/MoveConfirm.wav'], length='~0,1 s', bus='UI',
         when="Le joueur clique sur une case pour s'y déplacer (ou rediriger son déplacement en cours). Se répète à chaque clic. Pas filmé.",
         intent="Un tic très court et discret, proche d'un clic d'interface. Il doit supporter d'être entendu des dizaines de fois par combat."),
    dict(key='EnergySpent', group='Retours de combat', name='Énergie épuisée', files=['UI/HUD/EnergySpent.wav'], length='~0,6 s', bus='UI',
         when="Pendant son tour, le joueur n'a plus d'énergie : le bouton « Fin du tour » se met à battre. Joué une fois, au moment où l'énergie tombe à zéro. Pas filmé.",
         intent="Une note douce qui se vide, une suggestion plus qu'une alerte : « il n'y a plus rien à faire, passe ton tour »."),
    dict(key='BlockedPush', group='Retours de combat', name='Poussée bloquée', files=['Combat/BlockedPush.wav'], length='~0,3 s', bus='Impacts',
         when="Une poussée s'arrête net contre un mur ou une autre entité : un nuage de poussière, une légère secousse de la caméra. Pas filmé.",
         intent="Un choc sourd et grave, une masse qui bute : lourd mais court. Dans la famille des impacts, sans mordant."),
    dict(key='ArmorBlock', group='Retours de combat', name="Coup paré par l'armure", files=['Combat/ArmorBlock.wav'], length='~0,4 s', bus='Impacts',
         when="Un coup est absorbé en entier par l'armure d'une entité, qui en garde : aucun dégât, un léger recul. Pas filmé.",
         intent="Un tintement métallique net, une parade : le coup ricoche. Plus léger que le bris d'armure, de la même famille."),
    dict(key='Status_Expire', group='Retours de combat', name="Fin d'un statut", files=['UI/HUD/Status_Expire.wav'], length='~0,4 s', bus='UI',
         when="Un statut (bonus ou malus) prend fin sur une entité, ses tours écoulés. Plusieurs à la fois ne jouent qu'un son. Pas filmé.",
         intent="Une dissipation : une note douce qui glisse vers le bas et s'efface, plus légère que l'application du statut."),
    # ---- Voix des créatures (pas filmées)
    dict(key='Player_Voice', group='Voix des créatures', name='Le héros : douleur et mort',
         files=['Player/Player_Hurt_1.wav', 'Player/Player_Hurt_2.wav', 'Player/Player_Death.wav'], length='~0,3 s / ~1,3 s', bus='SFX',
         when="Le héros perd de la vie sans mourir (deux variations), puis meurt. Pas filmé.",
         intent="Un souffle coupé, un grognement bref et retenu, pas un cri ; à la mort, une expiration qui s'éteint, sous le battement de cœur qui s'arrête."),
    dict(key='Kameiko_Voice', group='Voix des créatures', name='Kameiko : douleur et mort',
         files=['Enemies/Kameiko/Kameiko_Hurt_1.wav', 'Enemies/Kameiko/Kameiko_Hurt_2.wav', 'Enemies/Kameiko/Kameiko_Death.wav'], length='~0,3 s / ~1,3 s', bus='SFX',
         when="Un loup (Kameiko ; le Great Kameiko joue les mêmes fichiers, plus graves et plus sombres) perd de la vie sans mourir (deux variations), puis meurt. Pas filmé.",
         intent="Un jappement bref de loup blessé ; à la mort, une plainte qui s'éteint. Même voix que ses cris d'attaque."),
    dict(key='Nanuko_Voice', group='Voix des créatures', name='Nanuko : douleur et mort',
         files=['Enemies/Nanuko/Nanuko_Hurt_1.wav', 'Enemies/Nanuko/Nanuko_Hurt_2.wav', 'Enemies/Nanuko/Nanuko_Death.wav'], length='~0,4 s / ~2 s', bus='SFX',
         when="Un ours (Nanuko ; le Great Nanuko joue les mêmes fichiers, plus graves et plus sombres) perd de la vie sans mourir (deux variations), puis meurt. Pas filmé.",
         intent="Un grognement sourd et court ; à la mort, un long râle grave."),
    dict(key='Golem_Voice', group='Voix des créatures', name='Golem : douleur, mort et cri',
         files=['Enemies/Golem/Golem_Hurt_1.wav', 'Enemies/Golem/Golem_Hurt_2.wav', 'Enemies/Golem/Golem_Death.wav', 'Enemies/Golem/Golem_Shout_1.wav', 'Enemies/Golem/Golem_Shout_2.wav'],
         length='~0,5 s / ~2,5 s / ~1 s', bus='SFX',
         when="Le Golem de cristal perd de la vie (deux variations), meurt, et pousse un cri à chacune de ses attaques (deux variations, comme les loups et les ours). Pas filmé.",
         intent="De la pierre et du cristal qui craquent ; à la mort, un effondrement en éboulis ; son cri, un grondement minéral qui racle."),
    dict(key='Drareg_Voice', group='Voix des créatures', name='Drareg : douleur, mort et cri',
         files=['Enemies/Drareg/Drareg_Hurt_1.wav', 'Enemies/Drareg/Drareg_Hurt_2.wav', 'Enemies/Drareg/Drareg_Death.wav', 'Enemies/Drareg/Drareg_Shout_1.wav', 'Enemies/Drareg/Drareg_Shout_2.wav'],
         length='~0,8 s / ~4 s / ~1,5 s', bus='SFX',
         when="Drareg, le boss, perd de la vie (deux variations), meurt (fin de la partie, victoire), et crie à chacune de ses attaques (deux variations). Pas filmé.",
         intent="Une voix spectrale, plusieurs voix superposées et un souffle ; sa mort, une longue plainte qui se dissout ; son cri, une menace."),
    # ---- Décor (pas filmé)
    dict(key='Fire_Loop', group='Décor', name='Torches et braseros', files=['Map/Fire_Loop.wav'], length='boucle', bus='Ambience',
         when="En continu près de chaque torche et brasero de la salle, placé dans l'espace, coupé au-delà d'une vingtaine de mètres. Pas filmé.",
         intent="Le crépitement d'un feu de torche, sans pic qui attire l'oreille : il doit tourner en boucle sans qu'on l'entende boucler."),
    dict(key='FireSmall_Loop', group='Décor', name='Bougies et lanternes', files=['Map/FireSmall_Loop.wav'], length='boucle', bus='Ambience',
         when="En continu près des bougies et des lanternes. Pas filmé.",
         intent="Une petite flamme, plus douce et plus calme que la torche."),
    dict(key='Crystal_Loop', group='Décor', name='Cristaux', files=['Map/Crystal_Loop.wav'], length='boucle', bus='Ambience',
         when="En continu près des cristaux lumineux (jusqu'à 8 par salle, 4 entendus à la fois). Pas filmé.",
         intent="Un bourdonnement cristallin, doux et un peu magique, qui se superpose bien à plusieurs."),
    # ---- Musique (pas filmée)
    dict(key='Stinger_CombatEnd', group='Musique', name='Fin de combat', files=['Music/Stinger_CombatEnd.wav'], length='~3 s', bus='Music',
         when="Le dernier ennemi d'un combat tombe : la musique passe du combat à l'exploration, en même temps que la bannière « Victoire ». Pas filmé.",
         intent="Une courte phrase musicale de résolution qui couvre la bascule, dans la tonalité de la musique du jeu."),
    dict(key='Jingle_Victory', group='Musique', name='Victoire de la partie', files=['Music/Jingle_Victory.wav'], length='~4 s', bus='Music',
         when="Drareg meurt : fin de la partie, avant l'écran de résultats et la musique calme. Pas filmé.",
         intent="Un jingle triomphal mais mélancolique, qui conclut."),
    dict(key='Jingle_Defeat', group='Musique', name='Défaite', files=['Music/Jingle_Defeat.wav'], length='~5 s', bus='Music',
         when="Le joueur meurt : fin de la partie, avant l'écran de résultats et la musique calme. Pas filmé.",
         intent="Une phrase descendante et grave, une chute, sans être pesante."),
]

# The clips, in order: file name, title, what it shows
DELIVERED_CLIPS = [
    ('03_finisher_victoire', 'Finisher et victoire', "Le dernier ennemi meurt : arrêt sur image, ralenti et zoom, puis la bannière « Victoire »."),
    ('13_ambiance_grotte', 'Ambiance grotte', "La salle de départ, une grotte au fond de la faille."),
    ('14_sortie_et_transition', 'Sortie et transition vers le jardin de Drareg', "Survol et clic d'une sortie, le joueur y marche, volet de transition, arrivée dans l'antichambre : fondu vers l'ambiance onirique et sa couche d'eau, ouverture des sorties."),
    ('15_ambiance_onirique', 'Ambiance onirique', "L'antichambre de Drareg, avec ses bassins d'eau verte."),
    ('16_eau_et_gouttes', "Couche d'eau et gouttes", "La salle du boss, avec ses bassins : la couche d'eau sur l'ambiance onirique et les gouttes des stalactites."),
    ('17_vers_la_falaise', 'Transition vers une falaise', "De la grotte à bassins vers une salle en falaise (Combat Room 11) : fondu de l'ambiance grotte et de l'eau vers l'ambiance falaise."),
    ('18_entree_en_combat', 'Entrée dans une salle de combat', "Dans une partie normale : sortie, transition, phase de déploiement, « Déployer »."),
    ('19_victoire_et_portails', 'Victoire et ouverture des sorties', "Dans une partie normale : le dernier ennemi tombe, finisher, victoire et ouverture des sorties, puis survol d'une sortie."),
]

VOICE_TO_KEY = {}
for s in SOUNDS:
    for v in s.get('voices', []) or []:
        VOICE_TO_KEY[v] = s['key']


def key_of(voice):
    if voice in VOICE_TO_KEY:
        return VOICE_TO_KEY[voice]
    for s in SOUNDS:
        if voice == s['key'] or (len(s['files']) > 1 and voice.startswith(s['key'] + '_')):
            return s['key']
    return None


BY_KEY = {s['key']: s for s in SOUNDS}
