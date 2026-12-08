// 새 판을 시작할 때 처음 상태(체력·타이머·위치)로 되돌릴 수 있는 대상.
// GameFlowManager.StartGame()이 활성화된 모든 IResettable의 ResetState()를 호출한다.
public interface IResettable
{
    void ResetState();
}
