using System.Collections.Generic;
using PrismConflict.Legions;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// Shows a floating number for every hit the local player deals or takes, in the color of the legion that was hit.
    /// Numbers stay in spawn order, so the oldest is first. Hits and frames are allocation free once the pool is warm and
    /// cost O(n), n being the visible numbers, capped by the pool size.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DamageNumberSpawner : MonoBehaviour
    {
        [Header("Source")]
        [Tooltip("Spawner that reports the local player.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Numbers")]
        [Tooltip("Floating number copied into the pool.")]
        [SerializeField] private DamageNumber _numberPrefab;

        [Tooltip("Most numbers on screen at once. When full, the oldest one is reused.")]
        [SerializeField, Min(1)] private int _poolSize = 32;

        [Tooltip("World units above the top of the unit's collider where a number appears.")]
        [SerializeField] private float _spawnHeight = 0.2f;

        [Tooltip("Largest random sideways shift, in world units, so quick hits do not stack on one spot.")]
        [SerializeField, Min(0f)] private float _spread = 0.35f;

        [Tooltip("Color used when the unit that was hit has no legion.")]
        [SerializeField] private Color _neutralColor = Color.white;

        [Tooltip("Hits on the same unit closer together than this many seconds add up into one number, such as the pellets of one shotgun blast.")]
        [SerializeField, Min(0f)] private float _mergeWindow = 0.04f;

        private readonly List<DamageNumber> _active = new List<DamageNumber>(32);
        private readonly Stack<DamageNumber> _idle = new Stack<DamageNumber>(32);
        private Transform _root;
        private GameObject _player;

        private void OnEnable()
        {
            if (_numberPrefab == null)
            {
                Debug.LogWarning($"{name} has no damage number prefab, so no damage numbers show.", this);
                return;
            }

            LocalPlayerBinding.Subscribe(_gameStarter, Bind, this, "no damage numbers show");
            Health.AnyDamaged += HandleAnyDamaged;
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, Bind);
            Health.AnyDamaged -= HandleAnyDamaged;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i].Tick(deltaTime))
                    continue;

                Release(i);
            }
        }

        private void Bind(BasePlayer player) => _player = player.gameObject;

        private void HandleAnyDamaged(Health victim, DamageInfo damage, float amount)
        {
            if (_player == null || amount <= 0f || (victim.gameObject != _player && damage.Source != _player))
                return;

            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i].TryAdd(victim, amount, _mergeWindow))
                    return;

            Color color = victim.TryGetComponent(out ILegionMember member) && member.Legion != null ? member.Legion.ThemeColor : _neutralColor;
            Vector3 position = TopOf(victim) + new Vector3(Random.Range(-_spread, _spread), _spawnHeight, 0f);
            DamageNumber number = Acquire();
            number.Play(victim, position, amount, color, Random.Range(-_spread, _spread));
            _active.Add(number);
        }

        private static Vector3 TopOf(Health victim)
        {
            Vector3 position = victim.transform.position;

            if (victim.TryGetComponent(out Collider2D body) && body.enabled)
                position.y = body.bounds.max.y;

            return position;
        }

        private DamageNumber Acquire()
        {
            if (_idle.Count > 0)
                return _idle.Pop();

            if (_active.Count >= _poolSize)
            {
                DamageNumber oldest = _active[0];
                _active.RemoveAt(0);
                return oldest;
            }

            if (_root == null)
                _root = new GameObject("Damage Numbers").transform;

            DamageNumber created = Instantiate(_numberPrefab, _root);
            created.gameObject.SetActive(false);
            return created;
        }

        private void Release(int index)
        {
            DamageNumber number = _active[index];
            _active.RemoveAt(index);
            number.gameObject.SetActive(false);
            _idle.Push(number);
        }
    }
}
