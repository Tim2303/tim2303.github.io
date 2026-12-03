using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Manager cycle = 0.07 ms/frame
// Cubic call = ms/frame

public class CubicManager : MonoBehaviour
{
    public int count = 50;

    public float gap = 2f;
    
    private float _speed = 50f;
    
    public GameObject prefab;

    private List<(GameObject, int)> _entities = new();
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        for (int i = -count / 2; i <= count / 2; i++)
        {
            for (int j = -count / 2; j <= count / 2; j++)
            {
                var p = Vector3.forward * gap * i + Vector3.right * gap * j;
                var instance = Instantiate(prefab);
                instance.transform.position = p + new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
                instance.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
                
                _entities.Add((instance, instance.GetInstanceID()));
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        // foreach (var entity in _entities)
        // {
        //     var pos = entity.Item1.transform.position;
        //     entity.Item1.transform.rotation = Quaternion.AngleAxis(entity.Item2 + _speed * Time.time, Vector3.up);
        //     
        //     entity.Item1.transform.position = new Vector3(
        //         pos.x,
        //         (float)Math.Sin(pos.x * 1.2 + pos.z * 3 + Time.timeAsDouble / 1.3f),
        //         pos.z);
        // }
    }
}
