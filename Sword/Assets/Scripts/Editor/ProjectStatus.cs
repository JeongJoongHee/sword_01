using UnityEditor;

namespace Sword.EditorTools
{
    /// <summary>
    /// 테이블과 리소스를 한 번에 본다. 며칠 만에 돌아왔을 때 어디까지 됐는지 확인하는 용도.
    /// 저장소 루트의 <c>점검.ps1</c> 이 이 메서드를 부른다.
    /// </summary>
    public static class ProjectStatus
    {
        [MenuItem("검 키우기/전체 점검")]
        public static void Report()
        {
            TableTools.Validate();
            ResourceCheck.Check();
        }
    }
}
