# Building VR Pixel Dungeon

You need [Unity](https://unity.com/download) **6000.3.31f1** (free for personal use), installed with **Android Build Support**, including its SDK, NDK and OpenJDK.

## The short way: any computer with Unity
The source download already holds the game library (`quest/unity/Assets/Plugins/Android/spdvr/spdvr.aar`), built from the Java code in this folder.

1. In Unity Hub choose **Add project from disk** and pick the folder `quest/unity`. The first start takes several minutes.
2. Open **File > Build Profiles**, choose **Android**, and press **Switch Platform**.
3. Connect the headset and press **Build And Run**, or press **Build** to get an APK file.

Your APK is signed with your own key. Android does not install it over one from somebody else: that one has to be uninstalled first, **which deletes its saved games**.

## After changing the Java code of the game
You also need a JDK 21, and `ANDROID_HOME` set to an Android SDK (the one inside Unity will do). This checks the library and builds it anew:

    ./gradlew :quest:android-host:exportToUnity

If the library is missing, for instance because you cloned a repository without it, run this first as well.

## Everything at once, on a Mac
    SPDVR_QUEST_COPY=/some/empty/folder quest/tools/quest-build.sh

builds the library and the APK (`quest/unity/Builds/SPDVR.apk`) and checks them. On a Mac the game also runs in the Unity editor: open the scene `Assets/SPDVR/Scenes/Boot.unity` and press Play.

How it is made: [quest/docs/DESIGN.md](quest/docs/DESIGN.md). Tests: `quest/tools/unity-test.sh`, `quest/tools/test-bridge.sh`, `./gradlew :quest:android-host:testDebugUnitTest`.
