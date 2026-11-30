using Unity.Entities;
using UnityEngine;

// 경험치 보석 프리팹 베이킹
public class ExpGemAuthoring : MonoBehaviour
{
    public int Value = 1;

    class Baker : Baker<ExpGemAuthoring>
    {
        public override void Bake(ExpGemAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new ExpGem { Value = authoring.Value });
        }
    }
}

public struct ExpGem : IComponentData
{
    public int Value;
    public bool Attracted;  // 자석에 끌려오는 중인지
    public float Speed;
}

// 적 처치 시 떨어뜨릴 보석 프리팹 (싱글톤)
public struct ExpDropConfig : IComponentData
{
    public Entity GemPrefab;
}
