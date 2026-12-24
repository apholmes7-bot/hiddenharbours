using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.App.Editor
{
    public static partial class RicePointLayer
    {
        public const string Settings = "Assets/_Project/Data/KeyScenes/RicePointExterior.json";

        static void Fit(GameObject go, Piece piece, Json settings)
        {
            if (piece.Glass)
            {
                var glass = Child(go.transform, "Glass", Vector2.zero);
                var sr = Ensure<SpriteRenderer>(glass);
                sr.sprite = piece.Glass;
                sr.sortingOrder = SceneLight.MaxSortingOrder;
                Ensure<NightGlass>(glass).Bind(sr);
            }
            var lamps = piece.Info.Get("light")?.Get("lights")?.Items;
            if (lamps == null) return;
            int index = 0;
            foreach (var lamp in lamps)
            {
                Vector2 foot = At(lamp);
                float height = Number(lamp.Get("at").Items[2]);
                Light(Child(go.transform, "Lamp_" + index++, foot), height, Number(lamp.Get("reachM")),
                    Number(lamp.Get("intensity")), Number(settings.Get("buildingFittingWidth")));
            }
        }

        static void Post(Transform parent, string id, Vector2 at, Json settings)
        {
            var go = Child(parent, id, at);
            var pole = AssetDatabase.LoadAssetAtPath<SetPieceDef>("Assets/_Project/Data/SetPieces/SetPiece_lampPole.asset");
            var sr = Ensure<SpriteRenderer>(go);
            sr.sprite = pole.SpriteFor(0);
            Sort(go, 0);
            Ensure<SpriteShadow>(go);
            Light(go, Number(settings.Get("postHeight")), Number(settings.Get("postReach")),
                Number(settings.Get("postIntensity")), 0);
        }

        static void Light(GameObject go, float height, float reach, float intensity, float width)
        {
            var source = Ensure<SceneLight>(go);
            var preset = Ensure<PreconfiguredLight>(go);
            preset.Preset = LightPresets.Kind.Lightpost;
            preset.LampType = LampType.Incandescent;
            preset.ReachOverrideMetres = reach;
            preset.FittingWidthMetres = width;
            var data = new SerializedObject(preset);
            data.FindProperty("_intensityScale").floatValue = intensity / LightPresets.For(preset.Preset).Intensity;
            data.ApplyModifiedPropertiesWithoutUndo();
            source.LampHeightMeters = height;
            source.BloomLiftMetres = height * HiddenHarbours.Core.IsoGround.HeightScale;
            source.CastsShadows = true;
        }
    }
}
