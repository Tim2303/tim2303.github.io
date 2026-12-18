using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Jobs;
using Random = UnityEngine.Random;

// Cubic call = 0.8-0.9 ms/frame
// Manager cycle = 0.07 ms/frame
// Job system = < 0.01 ms/frame

public class CubicManager : MonoBehaviour
{
    private const int Count = 50;
    private const float Speed = 130f;
    private const float Gap = 2f;
    
    public GameObject prefab;
    private TransformAccessArray _transformAccessArray;
    private NativeArray<int> _instanceIds;
    private JobHandle _jobHandle;
    
    [BurstCompile]
    private struct CubicJob : IJobParallelForTransform
    {
        [ReadOnly] public NativeArray<int> InstanceIds;
        public double ElapsedTime;

        public void Execute(int index, TransformAccess transform)
        {
            var pos = transform.position;
            var angle = InstanceIds[index] * 10 + Speed * (float)ElapsedTime;
            
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.up);
            
            var y = (float)Math.Abs(Math.Sin(pos.x * 1.2 + pos.z * 3 + ElapsedTime / 0.4f));
            transform.position = new Vector3(pos.x, y, pos.z);
        }
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        int totalCount = (Count + 1) * (Count + 1);
        var transforms = new Transform[totalCount];
        _instanceIds = new NativeArray<int>(totalCount, Allocator.Persistent);

        int index = 0;
        for (int i = -Count / 2; i <= Count / 2; i++)
        {
            for (int j = -Count / 2; j <= Count / 2; j++)
            {
                var p = Vector3.forward * Gap * i + Vector3.right * Gap * j;
                var instance = Instantiate(prefab);
                instance.transform.position = p + new Vector3(
                    Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
                instance.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);

                transforms[index] = instance.transform;
                _instanceIds[index] = instance.GetInstanceID();
                index++;
            }
        }
        
        _transformAccessArray = new TransformAccessArray(transforms);
    }

    void Update()
    {
        var job = new CubicJob
        {
            InstanceIds = _instanceIds,
            ElapsedTime = Time.timeAsDouble
        };
        
        _jobHandle = job.Schedule(_transformAccessArray);
    }

    void LateUpdate()
    {
        _jobHandle.Complete();
    }

    void OnDestroy()
    {
        _jobHandle.Complete();
        if (_transformAccessArray.isCreated)
            _transformAccessArray.Dispose();
        if (_instanceIds.IsCreated)
            _instanceIds.Dispose();
    }
}
