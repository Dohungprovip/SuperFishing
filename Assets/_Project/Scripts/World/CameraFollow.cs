using UnityEngine;

namespace FishingGame.World
{
    /// <summary>
    /// Camera bám theo người chơi, không đi ra ngoài mép map.
    /// Bật sắp xếp theo trục Y để người chơi đi sau/trước cây đúng thứ tự.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private MapManager map;
        [SerializeField] private float smooth = 12f;

        private Camera _cam;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.transparencySortMode = TransparencySortMode.CustomAxis;
            _cam.transparencySortAxis = new Vector3(0f, 1f, 0f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 goal = target.position;

            if (map != null && map.Current != null)
            {
                float halfH = _cam.orthographicSize, halfW = halfH * _cam.aspect;
                Vector3 o = map.transform.position;
                goal.x = ClampAxis(goal.x, o.x, map.Current.width, halfW);
                goal.y = ClampAxis(goal.y, o.y, map.Current.height, halfH);
            }

            goal.z = transform.position.z;
            float dist = (goal - transform.position).sqrMagnitude;
            transform.position = dist > 25f ? goal : Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
        }

        private static float ClampAxis(float v, float origin, float size, float half) =>
            size <= half * 2f ? origin + size * 0.5f : Mathf.Clamp(v, origin + half, origin + size - half);
    }
}
