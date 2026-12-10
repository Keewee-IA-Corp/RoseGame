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

## Étape 2 (10 décembre 2026) : la sorcière bleue de Rose

Personnage jouable créé à partir de `References/RosePerso.png` (vue de face), sans service payant. Meshy écarté (téléchargement réservé au compte pro), Hunyuan3D écarté (sa licence exclut l'Union européenne).

Chaîne de fabrication (outils hors projet, dans `C:\Claude\Unity\_Outils`) :
1. **TripoSR** (VAST-AI, licence MIT) dans un venv Python 3.13 + PyTorch CUDA (RTX 4060 Ti 8 Go). `torchmcubes` ne compile pas sans MSVC/CUDA : remplacé par `shim/torchmcubes.py` (scikit-image). Correctif local dans `tsr/bake_texture.py` (tenseur laissé sur le CPU).
2. **Blender 5.3** en ligne de commande, scripts dans `_Outils/scripts`, fichiers dans `_Outils/Sorciere` :
   - `s01_import.py` : import brut et rendus → `01_brut.blend`
   - `s02_clean.py` : orientation (face vers -Y, pieds à z = 0, 1,45 m), morceaux détachés supprimés, 14 000 triangles, UV, texture 1024 px cuite depuis la version haute ; l'image de face est **projetée** sur les surfaces tournées vers l'avant (yeux, broche, ceinture nets) → `02_nettoye.blend`
   - `s03_rig.py` : squelette aux noms Unity (Hips, Spine, Chest, Neck, Head, Left/Right Shoulder, UpperArm, LowerArm, Hand, UpperLeg, LowerLeg, Foot, Toes) placé d'après des repères de l'image, poids automatiques nettoyés (les bras ne tirent que les manches, le chapeau suit la tête), passage en T-pose → `03_rig_Apose.blend`, `04_rig_Tpose.blend`, `Sorciere.fbx`
3. **Unity** : `AgentScripts/ImportSorciere.cs` (script eval) règle l'import Humanoid (avatar valide, 20 os) et crée `Sorciere.mat` (URP Lit, double face). Les animations Starter Assets passent par l'avatar Humanoid.
4. `BuildLac.SetupCharacter` prend la sorcière si elle existe, sinon le robot. `BuildLac.SwapCharacter` remplace seulement le personnage dans la scène ouverte. CharacterController : hauteur 1,3 m, rayon 0,24 ; caméra visée à 1,15 m.

Limites connues de la v1 : dos bleu uni (TripoSR ne voit que la face), couleurs ternes, visage plat, manches et cape collées au corps.

### Version 2 (retouches demandées par Keewee)

Tout est refait par un seul script, `_Outils/scripts/s10_v2.py`, à partir de `02_nettoye.blend` :
- **Texture** recuite en 2048 px avec saturation ×1,28 et contraste +0,14.
- **Tête en volume** : le visage plat de TripoSR est supprimé et remplacé par un ellipsoïde sculpté (menton, joues, nez) plus un cou ; texture = recadrage de l'image de face projeté (`Sorciere_visage.png`, matériau `Sorciere_visage`). → `05_tete_texture.blend`
- **Vêtements décollés** : le maillage est découpé (fentes ouvertes, matériau double face) entre les manches et la robe (la manche reste attachée à l'épaule) et entre les bottes et la cape. Chaque morceau suit son os sans étirer les autres.
- **Robe et cape** : 6 chaînes de 3 os `Jupe_{F,FL,BL,B,BR,FR}_{1,2,3}` sous Hips, poids calculés selon l'angle autour du bassin et la hauteur. Dans Unity, `SkirtDynamics` (Scripts) les écarte quand une cuisse avance, les fait traîner pendant la course et les soulève en tombant (sans physique, compatible WebGL).
- Squelette → `06_rig_Apose.blend`, `07_rig_Tpose.blend`, export `Sorciere.fbx`.
- `ImportSorciere.cs` impose la correspondance humanoïde os par os (l'auto-détection échouait avec les os de jupe).
- Tests de pose dans Blender : `_Outils/scripts/pose_test.py` (bras levés, pas) et `pose_test2.py` (jambes seules, vue de côté).

Difficultés : les poids automatiques collaient la moitié basse des manches à la robe (corrigé : la règle « robe » ne s'applique pas aux sommets du bras) ; le lissage des morceaux déchiquetait les bottes (corrigé : bottes classées par distance aux os, poids recalculés après la découpe) ; l'éditeur était resté en Play mode, ce qui bloquait la compilation (arrêter le Play mode avant de recompiler).

| Outil | Licence |
|---|---|
| TripoSR (code et poids `stabilityai/TripoSR`) | MIT |
| Blender | GPL (outil seulement, les fichiers produits sont libres) |

## Commandes utiles

```bash
unity command script run --file AgentScripts/BuildLac.cs --entry BuildLac.All --timeout 300
unity command capture game_view --source camera --output-path Screenshots/lac.png
unity command editor.playmode start   # puis : unity command script eval --file AgentScripts/ProbeJump.cs
unity command console status
unity command script eval --file AgentScripts/ImportSorciere.cs
unity command script run --file AgentScripts/BuildLac.cs --entry BuildLac.SwapCharacter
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
