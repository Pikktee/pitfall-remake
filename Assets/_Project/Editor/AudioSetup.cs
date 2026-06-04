using Pitfall.Audio;
using Pitfall.Core;
using Pitfall.Player;
using UnityEditor;
using UnityEngine;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Wiederverwendbarer Helfer: legt einen <see cref="AudioManager"/> mit Musik-
    /// und SFX-AudioSource an und verdrahtet ihn (Clip-Asset-Referenzen per direkter
    /// Feldzuweisung über <c>EditorSetup</c>, damit sie das SaveScene überleben).
    /// </summary>
    internal static class AudioSetup
    {
        private const string MusicLevel = "Assets/_Project/Audio/Music/pitfall-level.mp3";
        private const string SfxDir = "Assets/_Project/Audio/SFX/";

        internal static void CreateAudioManager(GameObject player, GameManager gm)
        {
            // Sicherstellen, dass die frisch erzeugten Audio-Assets importiert sind.
            AssetDatabase.ImportAsset(MusicLevel, ImportAssetOptions.ForceSynchronousImport);

            var go = new GameObject("AudioManager");
            var musicSrc = go.AddComponent<AudioSource>();
            musicSrc.playOnAwake = false;
            var sfxSrc = go.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;

            var am = go.AddComponent<AudioManager>();
            am.EditorSetup(musicSrc, sfxSrc,
                player.GetComponent<PlayerController>(), gm,
                Clip(MusicLevel),
                Clip(SfxDir + "jump.wav"),
                Clip(SfxDir + "collect.wav"),
                Clip(SfxDir + "death.wav"),
                Clip(SfxDir + "swing.wav"),
                Clip(SfxDir + "win.wav"),
                Clip(SfxDir + "gameover.wav"),
                Clip(SfxDir + "powerup.wav"),
                Clip(SfxDir + "land.wav"));
        }

        private static AudioClip Clip(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
