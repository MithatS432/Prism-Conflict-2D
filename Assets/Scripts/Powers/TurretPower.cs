using PrismConflict.Combat;
using PrismConflict.Navigation;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// Deploys an automatic gun for a while. As a drone it hovers next to the user; as a turret it is placed at the aimed spot.
    /// The chosen stat (Drone Efficiency or Turret Performance) makes it fire faster and last longer.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Super Powers/Turret", fileName = "Turret")]
    public sealed class TurretPower : SuperPowerDefinition
    {
        [Header("Placement")]
        [Tooltip("Hovers next to the user and follows it. Otherwise it is placed at the aimed spot.")]
        [SerializeField] private bool _followsUser = true;

        [Tooltip("Offset from the user while following.")]
        [SerializeField] private Vector2 _followOffset = new Vector2(1.1f, 0.9f);

        [Tooltip("Furthest distance from the user a turret can be placed.")]
        [SerializeField, Min(0f)] private float _maxPlaceDistance = 6f;

        [Header("Gun")]
        [Tooltip("Weapon the drone or turret fires. Its projectiles are picked for the user's legion.")]
        [SerializeField] private WeaponDefinition _weapon;

        [Tooltip("How far it looks for enemies.")]
        [SerializeField, Min(1f)] private float _range = 10f;

        [Tooltip("Seconds it stays before stat modifiers.")]
        [SerializeField, Min(1f)] private float _lifetime = 15f;

        [Tooltip("Stat that scales its fire rate and lifetime.")]
        [SerializeField] private StatType _scalingStat = StatType.DroneEfficiency;

        [Tooltip("Layers that block its sight.")]
        [SerializeField] private LayerMask _sightBlockers = 1;

        [Header("Visual")]
        [Tooltip("Object shown for the drone or turret. When empty a sprite is created instead.")]
        [SerializeField] private GameObject _visualPrefab;

        [Tooltip("Sprite used when no visual prefab is assigned.")]
        [SerializeField] private Sprite _fallbackSprite;

        [Tooltip("Size of the fallback sprite in world units.")]
        [SerializeField, Min(0.1f)] private float _fallbackSize = 0.7f;

        protected override void Execute(in SuperPowerContext context)
        {
            float scale = Mathf.Max(0.1f, context.Stats.Resolve(_scalingStat, 1f));
            Vector2 position = _followsUser ? context.Origin + _followOffset : PlacementPoint(context);
            GameObject instance = CreateVisual(position, context);
            AutoTurret turret = instance.AddComponent<AutoTurret>();
            Transform follow = _followsUser ? context.User.transform : null;
            turret.Initialize(context.Shooter, _weapon, _range, _lifetime * scale, scale, _sightBlockers, follow, _followsUser ? _followOffset : Vector2.zero);
        }

        private Vector2 PlacementPoint(in SuperPowerContext context)
        {
            Vector2 point = context.ClampedAim(_maxPlaceDistance);
            NavigationGrid grid = NavigationGrid.Active;

            if (grid != null && grid.TryFindNearestWalkable(point, 1, 8, out Vector2Int cell))
                return grid.CellToWorld(cell);

            return point;
        }

        private GameObject CreateVisual(Vector2 position, in SuperPowerContext context)
        {
            Vector3 spawn = new Vector3(position.x, position.y, 0f);

            if (_visualPrefab != null)
                return Instantiate(_visualPrefab, spawn, Quaternion.identity);

            GameObject instance = new GameObject(DisplayName);
            instance.transform.position = spawn;

            if (_fallbackSprite == null)
                return instance;

            SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
            renderer.sprite = _fallbackSprite;
            renderer.color = context.Legion != null ? context.Legion.ThemeColor : Color.white;
            renderer.sortingLayerName = "Players";
            renderer.sortingOrder = 200;
            float spriteSize = Mathf.Max(0.01f, Mathf.Max(_fallbackSprite.bounds.size.x, _fallbackSprite.bounds.size.y));
            instance.transform.localScale = Vector3.one * (_fallbackSize / spriteSize);
            return instance;
        }
    }
}
