# Parts made by others

## The game
| Part | By | License |
|---|---|---|
| Shattered Pixel Dungeon: code, art, music, sounds, texts | Evan Debenham and the people named under *About* in the game | GPL, version 3 or later |
| Pixel Dungeon | Watabou (Oleg Dolya) | GPL, version 3 or later |
| Sounds: "SFX ATTACK SWORD 001.wav" by JoelAudio, "Slingshots and Longbows" by saturdaysoundguy, "Cracking/Crunching, A.wav" by InspectorJ, "Extracting a sword.mp3" by Taira Komori, "Uni Sound Library" by timmy h123, all from freesound.org | as named | Creative Commons Attribution |
| Other sounds from freesound.org, listed under *About* | as named there | Creative Commons Zero |
| Pixel font (`pixel_font.ttf`, `spdvr_pixel_font.ttf`): bitmaps by Watabou, conversion by Evan Debenham, with characters from Roboto by Google | as named | Apache License 2.0 |
| Droid Sans Fallback (`arabic_plus_english.ttf`, `droid_sans.ttf`) | Google Corporation, 2006; Ascender Corporation | Apache License 2.0 |

## Libraries
| Part | License |
|---|---|
| libGDX, gdx-freetype, gdx-controllers, jnigen loader | Apache License 2.0 |
| FreeType, inside gdx-freetype. Portions of this software are copyright © The FreeType Project (www.freetype.org). All rights reserved. | FreeType License |
| OpenXR loader (`libopenxr_loader.so`), copyright The Khronos Group Inc. | Apache License 2.0 |
| org.json 20170516. Only downloaded by Gradle for the version that runs on a computer; **not** in the Quest app, which uses Android's own | JSON License |

The Apache License 2.0 is at https://www.apache.org/licenses/LICENSE-2.0

## In the finished app, but not free software
The APK also contains the following. They are **not** under the GPL, their source code is not included here, and they stay under their owners' terms:
- the Unity engine and Unity packages (`libunity.so`, `libmain.so`, `libUnityOpenXR.so`, `libUnityARFoundationMeta.so`, and the parts of `libil2cpp.so` and `lib_burst_generated.so` that come from Unity): Unity's terms of service, the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) and the [Unity Package Distribution License](https://unity.com/legal/licenses/unity-package-distribution-license);
- parts by Meta inside those packages: the Oculus SDK License Agreement.

None of them is in the source code download. It only names them in `quest/unity/Packages`, and Unity fetches them on your computer.

VR Pixel Dungeon is not affiliated with Unity Technologies, Meta or Shattered Pixel. Their names are only used to say what this software works with or is based on.
