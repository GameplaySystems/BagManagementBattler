using System;
using DG.Tweening;
using UnityEngine;

namespace BagManagementBattler.Flow
{
    /// <summary>
    /// Moves the main camera between the preparation view (low and close: bag, preparation UI, container) and the
    /// battle view (bottom edge just below the bag), tweening position and orthographic size together.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraDirector : MonoBehaviour
    {
        [SerializeField] private Vector2 preparationPosition = new Vector2(0f, -2.3f);
        [SerializeField, Min(0.1f)] private float preparationSize = 3.4f;
        [SerializeField] private Vector2 battlePosition = new Vector2(0f, 1.25f);
        [SerializeField, Min(0.1f)] private float battleSize = 5f;
        [SerializeField, Min(0f)] private float moveDuration = 0.6f;

        private Camera viewCamera;
        private Sequence move;

        public bool IsMoving => move != null;
        public Vector2 PreparationPosition => preparationPosition;
        public float PreparationSize => preparationSize;
        public Vector2 BattlePosition => battlePosition;
        public float BattleSize => battleSize;

        // Lazy: the bootstrap can snap the camera before this component's Awake has run.
        private Camera ViewCamera => viewCamera != null ? viewCamera : viewCamera = GetComponent<Camera>();

        private void OnDestroy()
        {
            move?.Kill();
        }

        /// <summary>Jumps to the preparation view at once (scene start).</summary>
        public void SnapToPreparation()
        {
            Stop();
            transform.position = new Vector3(preparationPosition.x, preparationPosition.y, transform.position.z);
            ViewCamera.orthographicSize = preparationSize;
        }

        public void MoveToPreparation(Action onArrived) => MoveTo(preparationPosition, preparationSize, onArrived);

        public void MoveToBattle(Action onArrived) => MoveTo(battlePosition, battleSize, onArrived);

        // A new move replaces the old one; the replaced move's callback never runs.
        private void MoveTo(Vector2 position, float size, Action onArrived)
        {
            Stop();
            if ((Vector2)transform.position == position && Mathf.Approximately(ViewCamera.orthographicSize, size))
            {
                onArrived?.Invoke();
                return;
            }

            move = DOTween.Sequence()
                .Join(transform.DOMove(new Vector3(position.x, position.y, transform.position.z), moveDuration).SetEase(Ease.InOutSine))
                .Join(ViewCamera.DOOrthoSize(size, moveDuration).SetEase(Ease.InOutSine))
                .OnComplete(() =>
                {
                    move = null;
                    onArrived?.Invoke();
                });
        }

        private void Stop()
        {
            move?.Kill();
            move = null;
        }
    }
}
