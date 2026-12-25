# Card Wars Kingdom
A community port of the mobile game *Adventure Time: Card Wars Kingdom* for PC and Android, made with Unity.

Build a team of creatures, fill their decks with cards, pick a hero and battle through the Land of Ooo.

## Features
- **Battles:** play creatures, spells and landscapes in turn-based card battles, and use your hero's own Floop cards.
- **26 heroes:** Finn, Jake, Princess Bubblegum, Marceline, Ice King, BMO and more, including 15 from the original *Card Wars*. Many have extra outfits.
- **Over 100 creatures:** collect, level up, fuse and awaken creatures from the Corn, Plains, Sand, Swamp and Nicelands.
- **Adventures:** a long line of quests, plus dungeons with special rewards.
- **Multiplayer:** ranked matches against other players, or Friend Matches against people you know.
- **In-game manual:** open **Settings > Manual** to learn the rules at your own pace.

## Download
Get the latest version from the [Releases page](https://github.com/ThugRod/Card-Wars-Kingdom/releases). What changed in each version is listed there too.

- **PC (Windows):** extract the zip and run **Card Wars Kingdom.exe**.
- **Android 6.0 or newer:** install the APK. Your phone may ask you to allow installs from your browser or file manager.

The game needs an internet connection.

### Keeping your profile
Your progress is tied to your User ID. Copy it from **Settings > Account** and keep it somewhere safe, especially before updating, reinstalling or changing devices. On a new install, choose **I Have an ID** and paste it.

## Building from source
1. Install [Unity 2022.3.62f3](https://unity.com/releases/editor/archive) with Windows Build Support, and Android Build Support if you want the Android version.
2. Clone this repository and open the folder in Unity. The first import can take a while.
3. Open `Assets/Scene/Scenes/Init.unity` and press Play, or build from **File > Build Settings**.

## Running your own server
The server is a separate project: [adventcardwars](https://github.com/ThugRod/adventcardwars). Use this one, because other Card Wars Kingdom servers may not work with this version of the game. To connect the game to yours, change `server_url` in `Assets/StreamingAssets/server_settings.json`.

## Issues
Report bugs or suggest improvements on the [Issues page](https://github.com/ThugRod/Card-Wars-Kingdom/issues). For bugs, include your game version, your device, and what you were doing when it happened.

## Disclaimer
This is an unofficial fan project originally reverse engineered by shishkabob27. All *Adventure Time* and *Card Wars* belong to their respective owners.
