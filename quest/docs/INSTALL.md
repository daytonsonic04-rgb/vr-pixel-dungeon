# How to install VR Pixel Dungeon

An unofficial VR version of Shattered Pixel Dungeon for Meta Quest 3 and 3S.

Never installed a game from outside the Meta store? Follow the steps in order. You only do Parts 1 to 3 once.

## What you need

* A **Quest 3 or Quest 3S**. It won't work on a Quest 2 or Quest Pro.
* A Windows PC or a Mac.
* A phone with the **Meta Horizon** app, already paired with your headset.
* A USB cable that carries **data**. Many cheap cables only charge, and that is a very common reason this fails.
* To be 18 or older. That's Meta's rule for developer accounts.

## Part 1: Make a free Meta developer account

Meta only lets you install outside games if your account is a "developer" account. You don't have to make anything. It's free, but Meta will ask you to confirm a phone number or add a payment card to prove you're real.

1. On your computer, go to https://developers.meta.com/vr/manage/organizations/create/
2. Log in with **the same Meta account you use on your headset**. This matters.
3. Type any name for your "organization". Your username plus a number is fine.
4. Press **Submit**, read the agreement, and accept it if you're OK with it.
5. Go to https://developers.meta.com/vr/manage/verify/
6. Confirm your phone number by text message, **or** add a payment method. You only need one of them. PayPal doesn't count.

## Part 2: Turn on Developer Mode

1. Turn your headset on and keep it near your phone.
2. Open the **Meta Horizon** app on your phone.
3. Tap the **headset icon** in the toolbar.
4. Tap your headset at the top of the screen.
5. Tap **Headset Settings**.
6. Tap **Developer Mode** and switch it **on**.
7. Restart the headset: hold the power button, then choose Restart.

No Developer Mode there? See "Something went wrong" below.

## Part 3: Install SideQuest on your computer

SideQuest is a free program that copies games onto your headset.

1. On your computer, go to https://sidequestvr.com/download
2. Scroll to **SideQuest desktop app**. You want that one, **not** the "VR app" at the top of the page.
3. Download the right version:
   * **Windows:** the Windows download. If you don't see it, press **More download options**.
   * **Mac:** click the Apple logo in the top left of your screen, then **About This Mac**. If it says M1, M2, M3 or any other M chip, get **Apple silicon**. If it says Intel, get **Intel**.
4. Open the file you downloaded.
   * **Windows:** follow the installer. If Windows shows a blue warning box, first make sure you got the file from sidequestvr.com, then press **More info** and **Run anyway**.
   * **Mac:** drag SideQuest into **Applications**, then open it from there.
5. Open SideQuest and leave it open.

## Part 4: Connect your headset

1. Turn the headset on and plug it into your computer with the USB cable.
2. **Put the headset on.** The next step happens inside it, so you'll miss it if you only look at the computer.
3. A box asks about **USB debugging**. Tick **Always allow from this computer**, then press **Allow** or **OK**.
4. If another box asks about file access, you can ignore it. It isn't the one that matters.
5. Take the headset off and look at the **dot in the top left of SideQuest**. **Green means you're connected.** Red or orange means you're not: see "Something went wrong" below.

## Part 5: Install VR Pixel Dungeon

1. On your computer, go to https://github.com/daytonsonic04-rgb/vr-pixel-dungeon/releases/latest
2. Under **Assets**, click **VR-Pixel-Dungeon.apk**. That's the only file you need. Skip "Source code" and the zip.
3. If your browser asks about this type of file, choose **Keep**.
4. Don't try to open the file on your computer. **Drag it onto the SideQuest window** and let go.
   * Dragging doesn't work? Click the **install APK** button at the top of SideQuest (a box with a down arrow) and pick the file.
5. Wait until SideQuest says it worked. Don't unplug before that.
6. Unplug the cable.

## Part 6: Play

1. Put the headset on and open your **Library** (all your apps).
2. Open the filter menu at the top right. It usually says **All**.
3. Choose **Unknown Sources**.
4. Click **VR Pixel Dungeon**. Have fun dying.

**Controls to get you started (right-handed):**

* **Right trigger:** walk where you point, attack, open, pick up. Point at your own feet to pick up what lies there.
* **Swing your weapon:** attack whatever is in front of you
* **Left stick:** take steps
* **Right stick:** turn, in menus too
* **Press the right stick in once:** your 6 quickslots open as a wheel. Tilt the stick towards one and let the stick go to use it. Press again to close the wheel. Then point and pull the trigger if it is something you throw or aim. To change what is in a slot, point at it on the bar and hold the trigger.
* **Squeeze the right grip:** examine. Point at something and pull the trigger. Squeeze again to cancel.
* **Mini map:** the original game seen from above, in the upper left of your view. The arrow is you. The settings can switch it off.
* **Click the left stick:** switch to the tabletop map and back. On the map, right stick up and down zooms, and holding the right grip moves it.
* **X:** show or hide the inventory, right above your quickslots. The bag button beside them does the same.
* **Squeeze the left grip:** long wait, to rest and heal.
* **A:** wait one turn.
* **Y:** inspect. Point at something and pull the trigger. Hold Y to search around you.
* **Menu button:** settings, save and leave

## Something went wrong

**I can't find Developer Mode in the phone app**

* Check that you finished **both** halves of Part 1: the organization **and** the verification.
* Check that the phone app, the headset and the developer website all use the **same Meta account**.
* Close the phone app completely and open it again, then restart the headset.
* Look in the headset under **Settings > System > Developer**. Some people report that if you have that page, developer mode is already on.

**The dot in SideQuest stays red or orange, or says "unauthorized"**

Try these in order:

1. Unplug the cable, plug it back in, put the headset on and look for the USB debugging box.
2. Try a different USB port. Plug straight into the computer, not through a hub.
3. Try a different cable. If it can't copy files from a phone, it won't work here.
4. Restart the headset **and** the computer.
5. Turn Developer Mode off and on again in the phone app.

**The USB debugging box never shows up**

* Make sure the headset is awake and on your head when you plug it in.
* In the headset, go to **Settings > Developer**, turn on **MTP Notification**, then plug the cable in again.

**Windows doesn't see the headset at all**

* Install Meta's USB driver: https://developers.meta.com/vr/downloads/package/oculus-adb-drivers/
* Unzip it, right-click the file ending in **.inf**, choose **Install**, then plug the headset in again.

**The install failed**

* **INSUFFICIENT_STORAGE:** your headset is full. Delete a game or some videos.
* **UPDATE_INCOMPATIBLE:** there's already a copy that clashes. Uninstalling it fixes this, but **also deletes its saved games**.
* Anything else: download the file again in case it got cut off, then retry.

**I installed it but can't find it**

* It's under **Unknown Sources**, not with your store games. That filter only shows up once something is installed this way.
* Restart the headset and look again.
* If several people use the headset, switch to the main account, the one that set it up.

## Good to know

* **Only download it from this GitHub page.** If someone sends you a copy from anywhere else, don't install it.
* **Updating:** download the new file and drag it into SideQuest the same way. Don't uninstall first, because that deletes your saved games.
* **If you have version 1.0 or 1.1:** newer versions count as a separate app and start without your old save.
* **Saving:** the game saves after every turn, so you can stop at any time.
* **Developer Mode:** Meta says it's meant for making and testing apps. You can turn it off again in the phone app.

**Still stuck?** Ask on https://github.com/daytonsonic04-rgb/vr-pixel-dungeon/issues with your headset, Windows or Mac, which part and step you are on, and the exact error message.

## Credits

Shattered Pixel Dungeon by Evan Debenham, based on Pixel Dungeon by Watabou (Oleg Dolya).
All other credits are in the game under About. This version is not made or endorsed by them.
It was made with the help of AI.

## License

Copyright 2012-2015 Oleg Dolya, 2014-2026 Evan Debenham, 2026 the VR Pixel Dungeon contributors.
Modified from Shattered Pixel Dungeon 4.0.4 in December 2026.
Free software under the GNU General Public License, version 3 or later (see the license file). You may share and change
it under that license. It comes without any warranty. The source code is on the same GitHub page as the app.
The app also contains the Unity engine and parts by Meta, which are not under that license (see the third-party notices).
