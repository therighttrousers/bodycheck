# Acknowledgements

We are indebted to the following parties for their free (as in beer) support.

## Tools

- [Git](https://git-scm.com/) and [Git LFS](https://git-lfs.com/), for version control.
- [Godot](https://godotengine.org/), the game engine, by Juan Linietsky, Ariel Manzur and the Godot contributors. It includes [Jolt Physics](https://github.com/jrouwe/JoltPhysics), by Jorrit Rouwe, which the game's physics runs on.
- Microsoft, for [.NET](https://dotnet.microsoft.com/), [Visual Studio Code](https://code.visualstudio.com/) and its [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit), and [GitHub](https://github.com/), where the project lives, with the [GitHub CLI](https://cli.github.com/) and GitHub Actions, which runs CI.
- Other VS Code extensions: [godot-tools](https://marketplace.visualstudio.com/items?itemName=geequlim.godot-tools), by Geequlim; [C# Tools for Godot](https://marketplace.visualstudio.com/items?itemName=neikeq.godot-csharp-vscode), by Ignacio Roldán Etcheverry; and [XML](https://marketplace.visualstudio.com/items?itemName=redhat.vscode-xml), by Red Hat.
- [LDtk](https://ldtk.io/), the level editor, by Sébastien Bénard and Deepnight Games.
- [Blender](https://www.blender.org/), for models, by the Blender Foundation and its contributors.
- [LMMS](https://lmms.io/), for music, by the LMMS developers.
- Jean Pierre Cimalando for [ADLplug](https://github.com/jpcima/ADLplug), which provides the Yamaha OPL3 chip emulator for chiptunes.
- [Audacity](https://www.audacityteam.org/), for sounds, by the Audacity Team.

## Libraries

- [Dialogue Manager](https://github.com/nathanhoad/godot_dialogue_manager), by Nathan Hoad and the Dialogue Manager contributors, under the MIT License. It runs the game's dialogue.
- [Phantom Camera](https://github.com/ramokz/phantom-camera), by Marcus Skov, under the MIT License.
- [G.U.I.D.E](https://github.com/godotneers/G.U.I.D.E), the Godot Unified Input Detection Engine, by Jan Thomä, under the MIT License. All of the game's input passes through it. It bundles the input prompts of [Xelu's Free Controller & Key Prompts](https://thoseawesomeguys.com/prompts/), by Nicolae Berbece, in the public domain under [CC0](https://creativecommons.org/publicdomain/zero/1.0/), and the font [Lato](https://www.latofonts.com/), by Łukasz Dziedzic, under the [SIL Open Font License 1.1](https://openfontlicense.org/).
- [Cosmo Tree Gen](https://github.com/FrogCosmonaut/cosmo_tree_gen), by CosmonautFrog, under the MIT License. It generates the trees outside. Its shader for distant trees is based on [godot-imposter](https://github.com/zhangjt93/godot-imposter), by Zhang Juntao, which is a port of [Godot-Octahedral-Impostors](https://github.com/wojtekpil/Godot-Octahedral-Impostors), by wojtekpil and iFire, under the MIT License. It bundles leaves from [60 CC0 Vegetation Textures](https://opengameart.org/content/60-cc0-vegetation-textures), by rubberduck, and the bark [Bark014](https://ambientcg.com/view?id=Bark014), from ambientCG, all in the public domain under [CC0](https://creativecommons.org/publicdomain/zero/1.0/).
- [gdUnit4](https://github.com/MikeSchulze/gdUnit4Net), by Mike Schulze, under the MIT License. It runs the tests that run inside Godot.
- [Husky.Net](https://github.com/alirezanet/Husky.Net), by Alireza Sabouri, under the MIT License. It runs the pre-commit hook.

## Assets

The game's placeholder models are used under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), which requires that their authors be credited:

- The player and the robots are based on ["Bob The Robot"](https://sketchfab.com/3d-models/bob-the-robot-94261177811745deb1c5a11694b5faf3), by [manoeldarochadeoliveira](https://sketchfab.com/manoeldarochadeoliveira). It is scaled to fit, and its body's textured material is replaced with a plain colour, which differs between the player and the robots.
- The blocks are based on ["Portal Cube"](https://sketchfab.com/3d-models/portal-cube-b67becc862054d9fab781b3e4030a1af), by [bobbyrazo](https://sketchfab.com/bobbyrazo). It is scaled to fit, and the player's own block is made translucent.

The font of the dialogue and the menus is [Fusion Pixel](https://github.com/TakWolf/fusion-pixel-font), by TakWolf, under the [SIL Open Font License 1.1](https://openfontlicense.org/). It includes glyphs from [Ark Pixel](https://github.com/TakWolf/ark-pixel-font), by TakWolf, [BoutiqueBitmap9x9](https://github.com/scott0107000/BoutiqueBitmap9x9), by fancy type foundry, and [Galmuri](https://github.com/quiple/galmuri), by Lee Minseo, under the same licence. The licences are beside the font, in `game/assets/fonts/fusion_pixel/`.

The icons of keys and buttons are [Input Prompts Pixel 16×](https://kenney.nl/assets/input-prompts-pixel-16) and [Input Prompts Pixel 1-Bit](https://kenney.nl/assets/input-prompts-pixel-1-bit), by [Kenney](https://kenney.nl/), in the public domain under [CC0](https://creativecommons.org/publicdomain/zero/1.0/). From each pack, we keep only the packed tilemap and the licence, in `game/assets/prompts/`. `tilemap_alternates_packed.png`, beside the first pack's tilemap, contains icons that we changed: an Enter key made from the Backspace key. `playstation_face_buttons.png`, in the same directory, is made from tiles of the first pack, by drawing the two halves of each symbol together.

The fire on the title screen, `game/assets/title/fire.gdshader`, is based on [Fire Shader for Godot Engine 4](https://godotshaders.com/shader/fire-shader-for-godot-engine-4/), by Yui Kinomoto (arlez80), under the MIT License. We changed it from a `spatial` shader to a `canvas_item` shader.

The grass outside, `game/assets/tiles/grass/grass_blade.gdshader`, is based on the idea of [Procedural Wind Grass](https://godotshaders.com/shader/procedural-wind-grass-vertex-sway-gust-waves/), by longnightpress, under the MIT License. We wrote our own shader, with the same mix of swaying blades and travelling gusts.

The placeholder title's font is [Bold Type](https://www.dafont.com/bold-type.font), by rayhan, under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).

These placeholder sounds, from [Freesound](https://freesound.org/), are in the public domain under [CC0](https://creativecommons.org/publicdomain/zero/1.0/), which doesn't ask for credit, but we thank their authors anyway:

- The jump: ["jumping"](https://freesound.org/s/146726/), by Leszek_Szary.
- Aiming a phase: ["teleport"](https://freesound.org/s/172207/), by Leszek_Szary.
- Throwing a phase: ["teleport"](https://freesound.org/s/172206/), by Leszek_Szary.
- Cancelling a phase or a spawn: ["Critical Error"](https://freesound.org/s/844890/), by DAN2008.
- The robots' laser: ["Electrical Shock (Zap).wav"](https://freesound.org/s/160421/), by BigKahuna360, cut to 2 seconds.

These placeholder backdrops are from [OpenGameArt](https://opengameart.org/):

- The outside's mountains and clouds, in `game/assets/environments/clouds_and_mountains/`: [clouds and mountains parallax](https://opengameart.org/content/background-clouds-and-mountains-parallax), by FabinhoSC, in the public domain under [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

The door's opening and closing sounds are one of the many explosion sounds by [Iwan "qubodup" Gabovitch](https://freesound.org/people/qubodup/), heavily bitcrushed. We have lost track of which one.

The music outside, and of the call with the Voice, is an arrangement of Johann Sebastian Bach's Invention No. 13 in A minor, BWV 784.

The placeholder music of the title screen is ["idm drum loop"](https://freesound.org/s/760595/), by namegirl, from Freesound, in the public domain under [CC0](https://creativecommons.org/publicdomain/zero/1.0/), in `game/assets/music/placeholders/`.
