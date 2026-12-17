using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Measures how much room a unit needs from the shapes of its solid colliders.
    /// Works on spawned units and on prefab assets alike, because it reads shapes instead of physics bounds.
    /// </summary>
    public static class UnitFootprint
    {
        private static readonly List<Vector2> _points = new List<Vector2>(32);

        /// <summary>
        /// Half size of the square around the unit's pivot that holds every solid collider in its default facing.
        /// </summary>
        public static float MeasureRadius(GameObject unit, float fallback = 0.5f)
        {
            Transform root = unit.transform;
            Vector2 pivot = root.position;
            float radius = 0f;

            foreach (Collider2D collider in unit.GetComponentsInChildren<Collider2D>(true))
            {
                if (collider.isTrigger)
                    continue;

                CollectLocalPoints(collider);

                foreach (Vector2 point in _points)
                {
                    Vector2 offset = (Vector2)collider.transform.TransformPoint(point) - pivot;
                    radius = Mathf.Max(radius, Mathf.Abs(offset.x), Mathf.Abs(offset.y));
                }
            }

            _points.Clear();
            return radius > 0f ? radius : fallback;
        }

        private static void CollectLocalPoints(Collider2D collider)
        {
            _points.Clear();
            Vector2 offset = collider.offset;

            switch (collider)
            {
                case BoxCollider2D box:
                    AddRectangle(offset, box.size * 0.5f);
                    break;
                case CapsuleCollider2D capsule:
                    AddRectangle(offset, capsule.size * 0.5f);
                    break;
                case CircleCollider2D circle:
                    AddRectangle(offset, Vector2.one * circle.radius);
                    break;
                case PolygonCollider2D polygon:
                    foreach (Vector2 point in polygon.points)
                        _points.Add(point + offset);
                    break;
                case EdgeCollider2D edge:
                    foreach (Vector2 point in edge.points)
                        _points.Add(point + offset);
                    break;
                default:
                    AddRectangle(offset, Vector2.one * 0.5f);
                    break;
            }
        }

        private static void AddRectangle(Vector2 center, Vector2 halfSize)
        {
            _points.Add(center + new Vector2(halfSize.x, halfSize.y));
            _points.Add(center + new Vector2(-halfSize.x, halfSize.y));
            _points.Add(center + new Vector2(halfSize.x, -halfSize.y));
            _points.Add(center + new Vector2(-halfSize.x, -halfSize.y));
        }
    }
}
