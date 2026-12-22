using System.Collections;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public class RoadMotorPlayTests
    {
        WharfNightStage _stage;
        ParkedVehicle _car;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_stage != null) yield return _stage.TearDown();
        }

        IEnumerator Sit(string name, Vector2 at)
        {
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/" + name + ".asset");
            var go = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,
                GameObject.Find("WharfLoanPickup").scene);
            go.transform.position = at;
            _car = go.AddComponent<ParkedVehicle>();
            _car.Configure(def, true, true);
            _car.Door.TakeControls();
            yield return null;
            yield return null;
        }

        static AudioSource Playing(string name)
        {
            foreach (var src in Object.FindObjectsByType<AudioSource>())
                if (src.isPlaying && src.clip != null && src.clip.name == name) return src;
            return null;
        }

        IEnumerator WaitFor(string clip, bool expected)
        {
            for (int i = 0; i < 3000; i++)
            {
                if ((Playing(clip) != null) == expected) yield break;
                yield return null;
            }
            Assert.Fail(clip + " playing should be " + expected);
        }

        // For listening only. Trial voices use a transient copy of the vehicle data.
        sealed class Tap : MonoBehaviour
        {
            public float[] Samples;
            public volatile int Count;
            void OnAudioFilterRead(float[] data, int channels)
            {
                var samples = Samples;
                if (samples == null) return;
                int n = Count;
                for (int i = 0; i < data.Length && n < samples.Length; i += channels)
                    samples[n++] = data[i];
                Count = n;
            }
        }

        IEnumerator Audition(string folder, string model, Vector2 road)
        {
            var truck = new GameObject(model);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(truck, GameObject.Find("WharfLoanPickup").scene);
            truck.transform.position = road;
            var def = Object.Instantiate(AssetDatabase.LoadAssetAtPath<VehicleDef>(
                "Assets/_Project/Data/Vehicles/" + model + ".asset"));
            def.EngineSound = RoadMotor.Petrol;
            var trial = truck.AddComponent<ParkedVehicle>();
            trial.Configure(def, true, true);
            trial.Door.TakeControls();
            trial.Door.SetDriveInput(1, 0, false);
            trial.Controller.StepPhysics(1);
            var ear = Object.FindAnyObjectByType<AudioListener>();
            if (ear == null) ear = _stage.Camera.gameObject.AddComponent<AudioListener>();
            var tap = ear.gameObject.AddComponent<Tap>();
            var samples = new float[AudioSettings.outputSampleRate * 7];
            tap.Samples = samples;
            for (int i = 0; i < 4000 && tap.Count < samples.Length; i++) yield return null;
            var bytes = new byte[tap.Count * sizeof(float)];
            System.Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, model + "-" + AudioSettings.outputSampleRate + ".raw"), bytes);
            Object.Destroy(tap);
            Object.Destroy(truck);
            Object.Destroy(def);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StartDriveAndSwitchOff()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _stage = new WharfNightStage("NineMileCreek", "MotorCheck");
            yield return _stage.Load();
            yield return _stage.SetNight(10);
            var road = new Vector2(-177.45f, 92);
            yield return _stage.FrameOn(road);

            var audition = System.Environment.GetEnvironmentVariable("HH_MOTOR_TRIAL");
            if (!string.IsNullOrEmpty(audition))
            {
                yield return Audition(audition, "UtilityQuad", road);
                yield return Audition(audition, "CompactTractor", road);
            }
            yield return Sit("creek_panel", road);
            Assert.NotNull(Playing("van-start"));
            yield return WaitFor("van-idle-loop", true);
            yield return WaitFor("van-start", false);
            Assert.True(Playing("van-idle-loop").loop);
            _car.Door.ReleaseControls();
            yield return WaitFor("van-stop", true);
            yield return WaitFor("van-idle-loop", false);
            yield return WaitFor("van-stop", false);
            Object.Destroy(_car.gameObject);
            yield return null;

            yield return Sit("banks_pickup_crew_short", road);
            Assert.NotNull(Playing("truck_idle"));
            _car.Door.ReleaseControls();
            yield return WaitFor("truck-shutoff", true);
            Assert.NotNull(Playing("truck_idle"), "Overlap with lighter Ford opening");
            yield return WaitFor("truck_idle", false);
            yield return WaitFor("truck-shutoff", false);
            Object.Destroy(_car.gameObject);
            yield return null;

            yield return Sit("Sedan4Door", road);
            Assert.True(PavedRoads.Contains(_car.gameObject));
            Assert.IsNull(Playing("petrol-pull-away"));
            _car.Door.SetDriveInput(1, 0, false);
            _car.Controller.StepPhysics(0.1f);
            yield return WaitFor("petrol-pull-away", true);
            yield return WaitFor("petrol-road-loop", true);
            yield return WaitFor("petrol-pull-away", false);
            Assert.True(Playing("petrol-road-loop").loop);
            _car.transform.position = GameObject.Find("WharfLoanPickup").transform.position;
            Assert.False(PavedRoads.Contains(_car.gameObject));
            yield return WaitFor("petrol-road-loop", false);
            _car.transform.position = road;
            yield return WaitFor("petrol-road-loop", true);
            Assert.IsNull(Playing("petrol-pull-away"));
            _car.Door.SetDriveInput(0, 0, true);
            _car.Controller.StepPhysics(1);
            yield return WaitFor("petrol-road-loop", false);
            _car.Door.ReleaseControls();
            Object.Destroy(_car.gameObject);
        }
    }
}