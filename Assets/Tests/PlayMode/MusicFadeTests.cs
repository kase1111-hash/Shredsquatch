using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The music's crossfades, read from the music sources' volumes: a change of the time of day
    /// takes MusicChoice.DayFadeSeconds (4 s), any other change the usual 1.5 s, and asking every
    /// frame for the track already asked for (as GameAudioDirector does) never hurries a fade.
    /// The volumes are what is checked, not whether a source plays: a test run may have no sound
    /// device.
    /// </summary>
    [TestFixture]
    public class MusicFadeTests
    {
        private GameObject _audioObj;
        private AudioManager _audio;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // One AudioManager at a time: one left over from another test would win
            if (AudioManager.Instance != null)
            {
                Object.Destroy(AudioManager.Instance.gameObject);
                yield return null;
            }

            _audioObj = new GameObject("AudioManager");
            _audio = _audioObj.AddComponent<AudioManager>();

            // Every sound is synthesized a few milliseconds a frame: wait for all of it
            float waited = 0f;
            while (!_audio.IsFullyGenerated && waited < 120f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_audioObj != null) Object.Destroy(_audioObj);
            yield return null;
        }

        private AudioSource Source(MusicTrack track)
        {
            Transform child = _audioObj.transform.Find("Music " + track);
            Assert.IsNotNull(child, "AudioManager should have a source for " + track);
            return child.GetComponent<AudioSource>();
        }

        // Asks for a track every frame for a while, as GameAudioDirector does
        private IEnumerator Hold(MusicTrack track, float fadeSeconds, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                _audio.PlayMusic(track, fadeSeconds);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ATimeOfDayChange_FadesOverFourSeconds_AndTheChaseOverOneAndAHalf()
        {
            Assume.That(GameSettings.MusicVolume, Is.GreaterThan(0f), "music is muted in this player's settings");
            Assert.IsTrue(_audio.IsFullyGenerated, "every track should be synthesized within two minutes");

            yield return Hold(MusicTrack.Morning, MusicChoice.FadeSeconds, 2f);
            float full = Source(MusicTrack.Morning).volume;
            Assert.Greater(full, 0f, "the dawn's track should be playing");

            // Halfway through the dawn's fade into midday both are about half up. The second
            // ask, at the usual pace, must not hurry the fade already under way
            _audio.PlayMusic(MusicTrack.Ride, MusicChoice.DayFadeSeconds);
            yield return Hold(MusicTrack.Ride, MusicChoice.FadeSeconds, 2f);
            Assert.That(Source(MusicTrack.Ride).volume / full, Is.InRange(0.3f, 0.75f), "the riding track coming in");
            Assert.That(Source(MusicTrack.Morning).volume / full, Is.InRange(0.25f, 0.7f), "the dawn's track going out");

            yield return Hold(MusicTrack.Ride, MusicChoice.FadeSeconds, 2.5f);
            Assert.AreEqual(full, Source(MusicTrack.Ride).volume, full * 0.02f, "the riding track, all the way up");
            Assert.Less(Source(MusicTrack.Morning).volume, full * 0.02f, "the dawn's track, gone");

            // The Sasquatch's track cuts in at the usual pace
            yield return Hold(MusicTrack.Chase, MusicChoice.FadeSeconds, 2f);
            Assert.AreEqual(full, Source(MusicTrack.Chase).volume, full * 0.02f, "the chase, all the way up");
            Assert.Less(Source(MusicTrack.Ride).volume, full * 0.02f, "the riding track, gone");
        }

        [UnityTest]
        public IEnumerator TheMenuTheme_SitsUnderTheRest()
        {
            Assume.That(GameSettings.MusicVolume, Is.GreaterThan(0f), "music is muted in this player's settings");
            Assert.IsTrue(_audio.IsFullyGenerated, "every track should be synthesized within two minutes");

            yield return Hold(MusicTrack.Night, MusicChoice.FadeSeconds, 2f);
            float full = Source(MusicTrack.Night).volume;
            Assert.Greater(full, 0f, "the night's track should be playing");

            yield return Hold(MusicTrack.Menu, MusicChoice.FadeSeconds, 2f);
            Assert.AreEqual(full * MusicChoice.Gain(MusicTrack.Menu), Source(MusicTrack.Menu).volume, full * 0.02f);
            Assert.Less(MusicChoice.Gain(MusicTrack.Menu), 1f);
        }

        [UnityTest]
        public IEnumerator TheCarol_IsMadeOnlyWhenItIsAskedFor_AndTheMusicGoesOnUntilThen()
        {
            Assume.That(GameSettings.MusicVolume, Is.GreaterThan(0f), "music is muted in this player's settings");
            Assert.IsTrue(_audio.IsFullyGenerated, "all that is made at the start, and the carol is not of it");

            yield return Hold(MusicTrack.Night, MusicChoice.FadeSeconds, 2f);
            float full = Source(MusicTrack.Night).volume;
            yield return Hold(MusicTrack.Carol, MusicChoice.FadeSeconds, 1f);
            Assert.IsTrue(Source(MusicTrack.Carol).clip == null, "nobody has come near the light show yet");
            Assert.AreEqual(full, Source(MusicTrack.Night).volume, full * 0.02f, "the night's track goes on");

            _audio.PrepareCarol();
            _audio.PrepareCarol();
            for (float waited = 0f; Source(MusicTrack.Carol).clip == null && waited < 60f; waited += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(Source(MusicTrack.Carol).clip != null, "made within a minute");
            yield return Hold(MusicTrack.Carol, MusicChoice.FadeSeconds, 2f);
            Assert.AreEqual(full, Source(MusicTrack.Carol).volume, full * 0.02f, "and faded in");
            Assert.Less(Source(MusicTrack.Night).volume, full * 0.02f);
        }
    }
}
