# RoseGame — notes de travail

Jeu 3D fait avec Rose (les idées viennent d'elle). Unity 6000.6.11f1, URP 17.6, Input System seul, Cinemachine 3.1.8 (installé, pas utilisé), `com.unity.pipeline` 1.0.1. Cible finale : WebGL (ordinateur et mobile).

## Étape 1 (9 décembre 2026) : scène du lac + personnage à la 3e personne

| Élément | Où |
|---|---|
| Scène | `Assets/Scenes/Lac.unity` (en tête des Build Settings) |
| Générateur de la scène (éditeur, hors jeu) | `AgentScripts/BuildLac.cs` : relance-le pour tout régénérer |
| Scripts du jeu | `Assets/_Project/Scripts/` : `ThirdPersonController`, `ThirdPersonCamera`, `TouchInput`, `CharacterAnimationEvents`, `CloudDrift`, `GodRay`, `WaterSurface` |
| Matériaux, textures, maillages générés | `Assets/_Project/Materials`, `Textures`, `Meshes`, `Terrain`, `Settings` (profil de post-traitement) |
| Sondes Play mode | `AgentScripts/ProbePlay.cs`, `ProbeJump.cs`, `ProbeWalkHold.cs` |

Contenu de la scène :
- **Terrain Unity** 200 m × 200 m, 4 couches peintes par code (herbe, herbe foncée, chemin, sable). Collines sur le pourtour.
- **Lac** (eau à y = 0) : URP/Lit transparent, carte de normales générée qui défile. Nénuphars (certains fleuris), roseaux et massettes.
- **Chemin** en boucle autour du lac (aplani dans le relief), **ponton** en bois avec rambardes.
- **Végétation** low-poly : ~240 arbres (feuillus, sapins, cerisiers roses), ~260 buissons dont des rosiers le long du chemin, ~70 rochers, ~7 000 fleurs en massifs colorés + lavande, ~13 000 touffes d'herbe.
  Tout partage une seule texture-palette et 2 matériaux, assemblés en blocs de 25 m : peu d'appels de rendu.
- **Ciel** : `Skybox/Procedural`, soleil chaud, 12 nuages low-poly qui dérivent, brouillard léger.
- **Rayons de soleil** : 16 faisceaux additifs factices orientés selon le soleil (`GodRay`), car les effets volumétriques ne marchent pas en WebGL.
- **Post-traitement léger** : tonemapping Neutral, bloom doux, saturation +14, vignette.
- **Collisions** : capsules sur les arbres et rosiers, sphères sur les gros rochers, murets invisibles sous l'eau (on peut patauger au bord, pas aller au fond), bords du monde.

Commandes du joueur :
- Clavier : ZQSD (AZERTY) ou WASD (QWERTY) ou flèches ; Maj = courir ; Espace = sauter. L'Input System lit les touches par position physique, donc WASD couvre ZQSD.
- Souris : glisser (clic gauche ou droit) pour tourner la caméra, molette pour zoomer.
- Manette : stick gauche / stick droit / bouton Sud.
- Tactile : moitié gauche = joystick, moitié droite = caméra, rond en bas à droite = saut.

## Assets externes

| Asset | Source | Licence | Usage |
|---|---|---|---|
| Starter Assets – First Person / Third Person Character Controllers (Unity Technologies) | Asset Store, téléchargé par l'utilisateur le 9/12/2026 | Unity Companion License | Modèle `Armature.fbx`, animations et `StarterAssetsThirdPerson.controller`, bruits de pas |

Nettoyage du paquet : supprimés `Sample`, `TutorialInfo`, `Editor`, `Runtime/FirstPersonController`, `Runtime/Settings`, `Runtime/SpaceRobotKyle`, `Runtime/Mobile`, matériaux Built-in. Les matériaux du personnage sont copiés dans `Assets/_Project/Materials/Personnage` (originaux intacts). Textures du personnage limitées à 1024 px pour WebGL.
Le contrôleur du paquet (`StarterAssets.ThirdPersonController`) n'est pas utilisé : notre `ThirdPersonController` pilote l'Animator (paramètres Speed, Grounded, Jump, FreeFall, MotionSpeed).

## Commandes utiles

```bash
unity command script run --file AgentScripts/BuildLac.cs --entry BuildLac.All --timeout 300
unity command capture game_view --source camera --output-path Screenshots/lac.png
unity command editor.playmode start   # puis : unity command script eval --file AgentScripts/ProbeJump.cs
unity command console status
```

## Vérifications faites

- 0 erreur, 0 avertissement dans la console après génération, import et Play mode.
- Play mode (sonde) : saut +1,09 m, marche ~2,4 m/s, course ~5,8 m/s, la caméra tourne au glisser souris, l'Animator reçoit Speed et Grounded.
- ~290 images/s dans l'éditeur (PC de développement) ; pas encore mesuré en WebGL.

## Difficultés et solutions

1. **Capture noire** avec `capture game_view` (source écran) : utiliser `--source camera`.
2. **Sol brillant par plaques** : le shader de terrain URP prend l'alpha de la texture comme lissé. Textures générées avec alpha 0,08.
3. **Avertissement « alpha map textures »** : créer l'asset `TerrainData` avant d'assigner les couches et les alphamaps.
4. **Trop de sommets** : les petites boules (roses des rosiers, petits rochers) utilisent un icosaèdre simple (20 faces).
5. **Import du paquet** : la classe `Readme` du paquet entre en conflit avec celle du modèle de projet ; le dossier `Assets/TutorialInfo` du modèle a été supprimé avant l'import.
6. **Événements d'animation** (OnFootstep, OnLand) : récepteur `CharacterAnimationEvents` sur le modèle, sinon erreurs « no receiver ».

## À faire ensuite

- Mesurer les performances en build WebGL, surtout sur mobile : la scène fait ~1 million de sommets (dont ~55 % d'herbe et de fleurs). Réduire la densité sur mobile si besoin.
- Personnaliser le personnage selon les idées de Rose (couleurs, tenue).

## Étape 2 (9 décembre 2026) : build WebGL pour GitHub Pages

- Script : `Assets/Editor/WebGLBuild.cs` (menu *Build > WebGL (GitHub Pages)*), lancé dans l'éditeur ouvert par
  `unity command script run --detach --file AgentScripts/RunWebGLBuild.cs --entry RunWebGLBuild.Go --timeout 3000` puis `unity job wait <id>`.
- Sortie : `docs/` (+ `docs/.nojekyll`), Gzip + Decompression Fallback (GitHub Pages n'envoie pas l'en-tête Content-Encoding).
- Taille : 27 Mo (`.data` 16,9 Mo, `.wasm` 10,4 Mo). Premier build ~4 min, bascule de plateforme comprise. 0 erreur.
- Testé en local (serveur HTTP sur `docs/`) : la scène se charge et s'affiche dans le navigateur, sans erreur console.
- GitHub Pages : dépôt public, puis *Settings > Pages > Deploy from a branch > main / docs*. URL attendue : https://keewee-ia-corp.github.io/RoseGame/
