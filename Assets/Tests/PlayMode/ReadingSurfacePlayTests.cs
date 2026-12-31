using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HiddenHarbours.Tests.PlayMode
{
    public class ReadingSurfacePlayTests
    {
        readonly List<GameObject> _created = new();

        T Make<T>() where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            _created.Add(go);
            return go.AddComponent<T>();
        }

        [SetUp]
        public void SetUp()
        {
            TasksNoteFold.ConfigureStore(new MemoryTasksNoteFoldStore());
            InteractionGate.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created) Object.Destroy(go);
            _created.Clear();
            TasksNoteFold.Reset();
            QuestNoteFootprint.Reset();
            InteractionGate.Reset();
        }

        [Test]
        public void RealCanvasesStayAboveEvenTheLastWorldOrder()
        {
            var sprite = Make<SpriteRenderer>();
            var mesh = Make<MeshRenderer>();
            var group = mesh.gameObject.AddComponent<SortingGroup>();
            sprite.sortingOrder = mesh.sortingOrder = group.sortingOrder = short.MaxValue;
            var note = Make<QuestPanelPresenter>();
            note.Show("Read the tide table.");
            var ambient = AmbientSpeechPresenter.Instance;
            var popup = InteractPopup.Instance;
            var chooser = InteractChooserView.Instance;
            var cam = Make<Camera>();
            cam.enabled = false;

            int last = int.MinValue;
            Check(Make<HiddenHarbours.Boats.ShipHold>(), "FreshnessTag");
            Check(Make<ChatterDirector>(), "Chatter");
            Check(note, "QuestNoteCanvas");
            Check(Make<DevToast>(), "DevToast_Canvas");
            Check(Make<HudController>(), "HUD_Canvas");
            Check(ambient != null ? ambient : Make<AmbientSpeechPresenter>(), "AmbientSpeech_Canvas");
            Check(Make<DialoguePresenter>(), "Dialogue_Canvas");
            Check(popup != null ? popup : Make<InteractPopup>(), "InteractPopup_Canvas");
            Check(chooser != null ? chooser : Make<InteractChooserView>(), "InteractChooser_Canvas");

            void Check(Component owner, string name, RenderMode mode = RenderMode.ScreenSpaceOverlay)
            {
                Canvas c = owner.GetComponentsInChildren<Canvas>(true).Single(x => x.name == name);
                Assert.IsTrue(c.isRootCanvas, name);
                Assert.AreEqual(mode, c.renderMode, name);
                Assert.Greater(c.sortingOrder, last, name);
                last = c.sortingOrder;
                Assert.IsNotNull(c.GetComponent<ReadingSurface>(), name);
                // Exercise the same mode switch the game-camera proof uses, without rendering.
                var original = c.worldCamera;
                bool active = c.gameObject.activeSelf;
                try
                {
                    if (mode == RenderMode.ScreenSpaceOverlay)
                    {
                        c.renderMode = RenderMode.ScreenSpaceCamera;
                        c.worldCamera = cam;
                    }
                    c.gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    Assert.AreEqual(ReadingSurface.Layer, c.sortingLayerName, name);
                    int layer = SortingLayer.GetLayerValueFromID(c.sortingLayerID);
                    foreach (int id in new[] { sprite.sortingLayerID, mesh.sortingLayerID, group.sortingLayerID })
                        Assert.Greater(layer, SortingLayer.GetLayerValueFromID(id), name);
                    Assert.AreEqual(last, c.sortingOrder, name);
                }
                finally
                {
                    c.gameObject.SetActive(active);
                    c.worldCamera = original;
                    c.renderMode = mode;
                }
            }
        }

        [UnityTest]
        public IEnumerator OnlyAFreshCatchIsCalledCaught()
        {
            var cod = new CatchItem("fish.atlantic_cod", "Atlantic Cod", FishCategory.InshoreGroundfish, 3.4f, 48, 0.1f);
            var labels = Make<DevToast>().GetComponentsInChildren<Text>(true);
            EventBus.Publish(new FishCaught(cod, fresh: false));
            yield return null;
            Assert.IsFalse(labels.Any(t => t.enabled), "from his hand into a hold is no catch");
            EventBus.Publish(new FishCaught(cod));
            yield return null;
            Assert.AreEqual("Caught: Atlantic Cod!", labels.Single(t => t.enabled).text);
        }

        [UnityTest]
        public IEnumerator NoticesWaitForDialogueThenShowOneAtATimeInOrder()
        {
            if (Object.FindAnyObjectByType<AudioListener>() == null) Make<AudioListener>();
            var toast = Make<DevToast>();
            var labels = toast.GetComponentsInChildren<Text>(true);
            InteractionGate.IsBlocked = true;
            toast.Show("First");
            toast.Show("Second");
            toast.Show("Third");
            yield return null;
            Assert.IsFalse(labels.Any(t => t.enabled));
            InteractionGate.Reset();
            yield return null;
            foreach (string expected in new[] { "First", "Second", "Third" })
            {
                Assert.AreEqual(expected, labels.Single(t => t.enabled).text);
                float end = Time.realtimeSinceStartup + 10f;
                while (labels.Any(t => t.enabled && t.text == expected) && Time.realtimeSinceStartup < end)
                    yield return null;
            }
            Assert.IsFalse(labels.Any(t => t.enabled));
        }
    }
}
