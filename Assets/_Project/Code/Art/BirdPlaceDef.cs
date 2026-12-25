using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Birds/BirdPlaceDef")]
    public sealed class BirdPlaceDef : ScriptableObject
    {
        public string Id;
        public string RegionId;
        public BirdSpeciesDef Species;
        public BirdSite Site;
        public Vector2 Centre;
        public Vector2 DryRefuge;
        public float MaxStandingDepth;

        public BirdPoint Footing(BirdPoint point, float tide, ITidalTerrain ground, IStillWater still)
        {
            var pose = new BirdPose { X = point.x, Y = point.y };
            return ResolveFooting(ref pose,tide,ground,still) ? pose.Point : DryRefugePoint;
        }

        BirdPoint DryRefugePoint => new(DryRefuge.x,DryRefuge.y);

        // The lower end of a shell bed floods first. Keep the kit's chosen step if possible,
        // otherwise find dry footing along the segment toward the upper end of this bed.
        public bool ResolveFooting(ref BirdPose pose, float tide, ITidalTerrain ground, IStillWater still)
        {
            if (MaxStandingDepth <= 0 || pose.Surface == "air" || pose.Wing) return true;
            if (ground == null) return false;
            Vector2 p = new((float)pose.X,(float)pose.Y);
            if (Safe(p,tide,ground,still)) return true;
            Vector2 dry = DryRefuge;
            if (!Safe(dry,tide,ground,still)) return false;
            for (int i = 0; i < 8; i++)
            {
                Vector2 mid = (p + dry)*.5f;
                if (Safe(mid,tide,ground,still)) dry = mid;
                else p = mid;
            }
            pose.X = dry.x;
            pose.Y = dry.y;
            return true;
        }

        bool Safe(Vector2 p, float tide, ITidalTerrain ground, IStillWater still) =>
            Mathf.Max(tide,still.StillLevelAt(p)) - ground.ElevationAt(p) <= MaxStandingDepth;
    }
}
