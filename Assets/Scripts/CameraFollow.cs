
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("추적 대상")]
    [SerializeField] private Transform target;

    [Header("카메라 추적 설정")]
    [SerializeField] private float smoothTime = 0.1f;

    [Header("모드별 맵 경계")]
    [SerializeField] private SpriteRenderer pvpBotMapBounds;

    private Camera cam;
    private Vector3 velocity = Vector3.zero;
    private bool wasPlaying = false;
    private SpriteRenderer previousMap;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        GameFlowManager manager = GameFlowManager.Instance;

        if (manager == null) return;

        // 전투 중에만 플레이어 추적
        if (manager.currentState != GameFlowManager.FlowState.Playing)
        {
            velocity = Vector3.zero;
            wasPlaying = false;
            return;
        }

        // 현재 모드에 맞는 맵 선택
        SpriteRenderer currentMap =
            manager.selectedMode == GameFlowManager.GameMode.Field
            ? manager.FieldMapSurface
            : pvpBotMapBounds;

        Vector3 targetPosition = new Vector3(
            target.position.x,
            target.position.y,
            transform.position.z
        );

        // 카메라 목표 위치를 맵 내부로 제한
        targetPosition = ClampToMap(targetPosition, currentMap);

        // 전투 시작 시 카메라 즉시 이동
        if (!wasPlaying || currentMap != previousMap)
        {
            previousMap = currentMap;
            transform.position = targetPosition;
            velocity = Vector3.zero;
            wasPlaying = true;
            return;
        }

        // 부드러운 카메라 추적
        Vector3 nextPosition = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref velocity,
            smoothTime
        );

        transform.position = ClampToMap(nextPosition, currentMap);
    }

    // 카메라가 맵 바깥을 비추지 않도록 제한
    private Vector3 ClampToMap(
        Vector3 position,
        SpriteRenderer map
    )
    {
        if (map == null || map.sprite == null)
            return position;

        Bounds bounds = map.bounds;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minX = bounds.min.x + halfWidth;
        float maxX = bounds.max.x - halfWidth;

        float minY = bounds.min.y + halfHeight;
        float maxY = bounds.max.y - halfHeight;

        position.x = minX <= maxX
            ? Mathf.Clamp(position.x, minX, maxX)
            : bounds.center.x;

        position.y = minY <= maxY
            ? Mathf.Clamp(position.y, minY, maxY)
            : bounds.center.y;

        return position;
    }
}
