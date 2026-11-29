using System;
using System.Collections.Generic;
using UnityEngine;

namespace SDKDemo
{
    public class StackGame : MonoBehaviour
    {
        private const float BlockHeight = 0.35f;
        private const float BaseHeight = 2f;
        private const float StartSize = 2.85f;
        private const float MoveRange = 3.6f;
        private const float PerfectTolerance = 0.17f;
        private const float MissTolerance = 0.03f;
        private const float ReviveMinSize = 1.4f;

        [SerializeField] private Renderer _blockPrefab;
        [SerializeField] private Color[] _palette;
        [SerializeField] private Corgi _corgi;
        [SerializeField] private Transform _cameraRig;
        [SerializeField] private float _cameraSmooth = 7f;
        [SerializeField] private float _speedPerBlock = 0.1f;
        [SerializeField] private float _maxBonusSpeed = 4f;
        [SerializeField] private float _pieceLifetime = 3f;

        public event Action Placed;
        public event Action Missed;

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int Coins { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; set; }

        private readonly List<GameObject> _blocks = new();
        private Material[] _materials;
        private Transform _moving;
        private Vector2 _topCenter;
        private Vector2 _topSize;
        private bool _moveOnX;
        private float _offset;
        private int _direction;
        private float _baseSpeed;

        private float TopY => Score * BlockHeight;

        private void Awake()
        {
            _materials = new Material[_palette.Length];
            for (var i = 0; i < _palette.Length; i++)
                _materials[i] = new Material(_blockPrefab.sharedMaterial) { color = _palette[i] };

            ResetTower();
        }

        private void Update()
        {
            var targetY = Mathf.Max(0f, TopY - BlockHeight * 4f);
            var rigPosition = _cameraRig.position;
            rigPosition.y = Mathf.Lerp(rigPosition.y, targetY, Time.deltaTime * _cameraSmooth);
            _cameraRig.position = rigPosition;

            if (!IsPlaying || IsPaused) return;

            var speed = _baseSpeed + Mathf.Min(Score * _speedPerBlock, _maxBonusSpeed);
            _offset += _direction * speed * Time.deltaTime;
            if (Mathf.Abs(_offset) > MoveRange)
            {
                _offset = Mathf.Sign(_offset) * MoveRange;
                _direction = -_direction;
            }

            _moving.localPosition = GetBlockPosition(Score + 1, _offset);
        }

        public void ResetTower()
        {
            foreach (var block in _blocks)
                Destroy(block);
            _blocks.Clear();

            if (_moving != null)
                Destroy(_moving.gameObject);

            Score = 0;
            Combo = 0;
            Coins = 0;
            IsPlaying = false;
            IsPaused = false;
            _topCenter = Vector2.zero;
            _topSize = new Vector2(StartSize, StartSize);

            // Tall base so the tower looks grounded, its top face lines up with a normal block at index 0
            var baseBlock = CreateBlock(new Vector3(StartSize, BaseHeight, StartSize), 0);
            baseBlock.transform.localPosition = new Vector3(0f, (BlockHeight - BaseHeight) / 2f, 0f);
            _blocks.Add(baseBlock);

            PlaceCorgi(false);
        }

        public void StartRun(float baseSpeed)
        {
            ResetTower();
            _baseSpeed = baseSpeed;
            IsPlaying = true;
            SpawnMoving();
        }

        // Drops the moving block, trims the overhang and spawns the next one
        public void Place()
        {
            if (!IsPlaying || IsPaused) return;

            var size = _moveOnX ? _topSize.x : _topSize.y;
            var delta = _offset;
            var overlap = size - Mathf.Abs(delta);
            var perfect = Mathf.Abs(delta) < PerfectTolerance;

            if (!perfect && overlap <= MissTolerance)
            {
                AddPhysics(_moving.gameObject);
                _moving = null;
                IsPlaying = false;
                Missed?.Invoke();
                return;
            }

            if (perfect)
            {
                delta = 0f;
                overlap = size;
                Combo++;
                Coins += Combo >= 3 ? 6 : 3;
            }
            else
            {
                Combo = 0;
                Coins += 2;
                SpawnFallingPiece(delta, overlap);
            }

            if (_moveOnX)
            {
                _topCenter.x += delta / 2f;
                _topSize.x = overlap;
            }
            else
            {
                _topCenter.y += delta / 2f;
                _topSize.y = overlap;
            }

            Score++;
            _moving.localScale = new Vector3(_topSize.x, BlockHeight, _topSize.y);
            _moving.localPosition = GetBlockPosition(Score, 0f);
            _blocks.Add(_moving.gameObject);

            PlaceCorgi(true);
            Placed?.Invoke();
            SpawnMoving();
        }

        // Second chance after a miss, widens a thin top block so the run stays playable
        public void Revive()
        {
            _topSize = Vector2.Max(_topSize, Vector2.one * ReviveMinSize);
            _blocks[^1].transform.localScale = new Vector3(_topSize.x, _blocks[^1].transform.localScale.y, _topSize.y);
            Combo = 0;
            IsPlaying = true;
            SpawnMoving();
        }

        private void SpawnMoving()
        {
            _moveOnX = Score % 2 == 0;
            _direction = Score % 4 < 2 ? 1 : -1;
            _offset = -_direction * MoveRange;

            _moving = CreateBlock(new Vector3(_topSize.x, BlockHeight, _topSize.y), Score + 1).transform;
            _moving.localPosition = GetBlockPosition(Score + 1, _offset);
        }

        private void SpawnFallingPiece(float delta, float overlap)
        {
            var pieceSize = Mathf.Abs(delta);
            var shift = _moveOnX ? Vector3.right : Vector3.forward;
            var placedCenter = GetBlockPosition(Score + 1, 0f) + shift * (delta / 2f);

            var scale = _moveOnX
                ? new Vector3(pieceSize, BlockHeight, _topSize.y)
                : new Vector3(_topSize.x, BlockHeight, pieceSize);

            var piece = CreateBlock(scale, Score + 1);
            piece.transform.localPosition = placedCenter + shift * (Mathf.Sign(delta) * (overlap + pieceSize) / 2f);
            AddPhysics(piece);
        }

        private Vector3 GetBlockPosition(int index, float offset)
        {
            var position = new Vector3(_topCenter.x, index * BlockHeight, _topCenter.y);
            if (_moveOnX)
                position.x += offset;
            else
                position.z += offset;
            return position;
        }

        private GameObject CreateBlock(Vector3 scale, int colorIndex)
        {
            var block = Instantiate(_blockPrefab, transform);
            block.transform.localScale = scale;
            block.sharedMaterial = _materials[colorIndex % _materials.Length];
            return block.gameObject;
        }

        private void AddPhysics(GameObject piece)
        {
            piece.AddComponent<Rigidbody>();
            Destroy(piece, _pieceLifetime);
        }

        private void PlaceCorgi(bool hop)
        {
            _corgi.transform.localPosition = new Vector3(_topCenter.x, TopY + BlockHeight / 2f, _topCenter.y);
            if (hop)
                _corgi.Hop();
        }
    }
}
