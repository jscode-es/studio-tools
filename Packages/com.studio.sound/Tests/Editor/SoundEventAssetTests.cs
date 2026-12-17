using NUnit.Framework;
using Studio.Runtime.Sound;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.SoundEvents.Tests
{
    public sealed class SoundEventAssetTests
    {
        private SoundEvent _event;
        private readonly System.Collections.Generic.List<AudioClip> _clips = new System.Collections.Generic.List<AudioClip>();

        [SetUp]
        public void SetUp()
        {
            _event = ScriptableObject.CreateInstance<SoundEvent>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_event);
            foreach (var clip in _clips)
            {
                Object.DestroyImmediate(clip);
            }

            _clips.Clear();
        }

        private AudioClip NewClip(string name)
        {
            var clip = AudioClip.Create(name, 100, 1, 8000, false);
            _clips.Add(clip);
            return clip;
        }

        private void SetClips(params AudioClip[] clips)
        {
            var serialized = new SerializedObject(_event);
            var list = serialized.FindProperty("_clips");
            list.arraySize = clips.Length;
            for (var i = 0; i < clips.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void NewEvent_HasSensibleDefaults()
        {
            Assert.IsFalse(_event.HasClips);
            Assert.AreEqual(SoundBus.Sfx, _event.Bus);
            Assert.AreEqual(1f, _event.Volume.Min);
            Assert.AreEqual(1f, _event.Pitch.Max);
            Assert.IsTrue(_event.AvoidRepeat);
            Assert.IsFalse(_event.Loop);
        }

        [Test]
        public void PickClip_WithoutClips_ReturnsNull()
        {
            var last = -1;

            Assert.IsNull(_event.PickClip(ref last, 0.5f));
            Assert.AreEqual(-1, last);
        }

        [Test]
        public void PickClip_SkipsEmptySlots()
        {
            var a = NewClip("a");
            var b = NewClip("b");
            SetClips(null, a, null, b);
            var last = -1;

            for (var step = 0; step < 50; step++)
            {
                var clip = _event.PickClip(ref last, step / 50f);
                Assert.IsNotNull(clip);
                Assert.That(clip == a || clip == b);
            }

            Assert.IsTrue(_event.HasClips);
        }

        [Test]
        public void PickClip_AvoidsTheClipThatPlayedLast()
        {
            var a = NewClip("a");
            var b = NewClip("b");
            var c = NewClip("c");
            SetClips(a, b, c);
            var last = -1;
            var previous = _event.PickClip(ref last, 0.1f);

            for (var step = 0; step < 50; step++)
            {
                var next = _event.PickClip(ref last, step / 50f);
                Assert.AreNotEqual(previous, next);
                previous = next;
            }
        }

        [Test]
        public void OnValidate_KeepsValuesInRange()
        {
            var serialized = new SerializedObject(_event);
            serialized.FindProperty("_volume.Min").floatValue = -1f;
            serialized.FindProperty("_volume.Max").floatValue = 5f;
            serialized.FindProperty("_pitch.Min").floatValue = 0f;
            serialized.FindProperty("_pitch.Max").floatValue = 10f;
            serialized.FindProperty("_minDistance").floatValue = 30f;
            serialized.FindProperty("_maxDistance").floatValue = 5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(0f, _event.Volume.Min);
            Assert.AreEqual(1f, _event.Volume.Max);
            Assert.AreEqual(0.1f, _event.Pitch.Min, 0.0001f);
            Assert.AreEqual(3f, _event.Pitch.Max, 0.0001f);
            Assert.GreaterOrEqual(_event.MaxDistance, _event.MinDistance);
        }

        [Test]
        public void PickVolumeAndPitch_StayInsideTheirRange()
        {
            var serialized = new SerializedObject(_event);
            serialized.FindProperty("_volume.Min").floatValue = 0.4f;
            serialized.FindProperty("_volume.Max").floatValue = 0.8f;
            serialized.FindProperty("_pitch.Min").floatValue = 0.9f;
            serialized.FindProperty("_pitch.Max").floatValue = 1.1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            for (var step = 0; step <= 10; step++)
            {
                Assert.That(_event.PickVolume(step / 10f), Is.InRange(0.4f, 0.8f));
                Assert.That(_event.PickPitch(step / 10f), Is.InRange(0.9f, 1.1f));
            }
        }
    }

    public sealed class StudioAudioFacadeTests
    {
        private float _master;
        private float _music;

        [SetUp]
        public void SetUp()
        {
            _master = StudioAudio.GetMasterVolume();
            _music = StudioAudio.GetBusVolume(SoundBus.Music);
        }

        [TearDown]
        public void TearDown()
        {
            StudioAudio.SetMasterVolume(_master);
            StudioAudio.SetBusVolume(SoundBus.Music, _music);
            StudioAudio.SetBusMuted(SoundBus.Music, false);
            StudioAudio.SetMasterMuted(false);
        }

        [Test]
        public void Play_OutsidePlayMode_ReturnsAnInvalidHandle()
        {
            var soundEvent = ScriptableObject.CreateInstance<SoundEvent>();
            try
            {
                var handle = StudioAudio.Play(soundEvent);

                Assert.IsFalse(handle.IsValid);
                Assert.IsFalse(handle.IsPlaying);
                Assert.DoesNotThrow(() => handle.Stop(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(soundEvent);
            }
        }

        [Test]
        public void Play_NullEvent_ReturnsAnInvalidHandle()
        {
            Assert.IsFalse(StudioAudio.Play(null, 1f).IsValid);
            Assert.IsFalse(StudioAudio.Play(null, Vector3.zero).IsValid);
        }

        [Test]
        public void BusVolumes_CanBeChangedWithoutPlaying()
        {
            StudioAudio.SetBusVolume(SoundBus.Music, 0.3f);
            StudioAudio.SetMasterVolume(0.5f);
            StudioAudio.SetBusMuted(SoundBus.Music, true);

            Assert.AreEqual(0.3f, StudioAudio.GetBusVolume(SoundBus.Music), 0.0001f);
            Assert.AreEqual(0.5f, StudioAudio.GetMasterVolume(), 0.0001f);
            Assert.IsTrue(StudioAudio.IsBusMuted(SoundBus.Music));
        }

        [Test]
        public void StopMethods_WithoutPlaying_DoNotThrow()
        {
            Assert.DoesNotThrow(() => StudioAudio.StopAll(true));
            Assert.DoesNotThrow(() => StudioAudio.StopMusic());
            Assert.AreEqual(0, StudioAudio.ActiveVoices);
            Assert.IsNull(StudioAudio.CurrentMusic);
        }
    }
}
