using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game031
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(TilemapCollider2D), typeof(CompositeCollider2D))]
    public sealed class TilemapGround : MonoBehaviour
    {
        private void Awake()
        {
            // A newly merged tilemap may not have cached composite paths yet.
            var tiles = GetComponent<TilemapCollider2D>();
            if (tiles.hasTilemapChanges)
                tiles.ProcessTilemapChanges();

            var ground = GetComponent<CompositeCollider2D>();
            if (ground.pathCount == 0)
                ground.GenerateGeometry();
        }
    }
}
