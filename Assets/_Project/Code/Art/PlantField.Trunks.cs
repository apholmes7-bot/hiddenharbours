using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    // Wood blocks: every tree in this field's scene has a solid foot, as wide as it is drawn there. The colliders are
    // made at run time from PlantGiveDef.Trunks, so the scene carries none.
    public sealed partial class PlantField
    {
        GameObject _trunkRoot;
        static PhysicsMaterial2D s_smooth; // no grip: a walker who touches wood a little aside slides round it
        readonly List<CapsuleCollider2D> _trunks = new List<CapsuleCollider2D>();

        /// <summary>The solid tree feet made here; a tree the scene already gave one keeps its own.</summary>
        public IReadOnlyList<CapsuleCollider2D> Trunks => _trunks;

        void PlantTrunks()
        {
            ClearTrunks();
            if (Give == null || !Application.isPlaying) return;
            if (s_smooth == null) s_smooth = new PhysicsMaterial2D("Smooth wood") { friction = 0f, bounciness = 0f, hideFlags = HideFlags.DontSave };
            foreach (var tree in FindObjectsByType<TreeTrunkAnchor>(FindObjectsSortMode.None))
            {
                if (tree.gameObject.scene != gameObject.scene || !tree.TryGetComponent(out SpriteRenderer sprite) || sprite.sprite == null) continue;
                if (tree.TryGetComponent(out Collider2D own) && !own.isTrigger)
                {
                    if (own.sharedMaterial == null) own.sharedMaterial = s_smooth;
                    if (!tree.TryGetComponent(out GentleStop _)) tree.gameObject.AddComponent<GentleStop>();
                    continue; // built with a foot of its own
                }
                float half = Give.TrunkHalfWidth(sprite.sprite.name) * Mathf.Abs(tree.transform.lossyScale.x);
                if (half <= 0f) continue;
                if (_trunkRoot == null) _trunkRoot = Child("Trunks", transform);
                var go = Child("Trunk", _trunkRoot.transform);
                go.transform.position = (Vector2)tree.transform.position;
                var foot = go.AddComponent<CapsuleCollider2D>();
                foot.direction = CapsuleDirection2D.Horizontal;
                foot.size = new Vector2(2f * half, 2f * half * IsoGround.GroundDepthScale);
                foot.sharedMaterial = s_smooth;
                go.AddComponent<GentleStop>();
                _trunks.Add(foot);
            }
        }

        // The player's own collider hangs lower than his drawn feet: on foot the trunks move by as much, so he stops
        // where he is seen to touch one. A machine's outline is on her drawn wheels: then they stand where they are.
        void ShiftTrunks(PlantMover player)
        {
            if (_trunkRoot == null || player == null) return;
            Vector3 shift = player.SolidShift;
            if (_trunkRoot.transform.position != shift) _trunkRoot.transform.position = shift;
        }

        void ClearTrunks() { _trunks.Clear(); Scrap(_trunkRoot); _trunkRoot = null; }
    }
}
